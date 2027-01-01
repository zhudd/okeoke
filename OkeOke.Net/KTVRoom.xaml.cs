using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.ZMPlayer;
using OkeOke.Net.Cultures;
using OkeOke.Net.Properties;
using OkeOke.Net.Controls;
using OkeOke.Net.Converters;
using OkeOke.Net.Utilities;
using System.Globalization;
using OkeOke.Common;
using System.IO;
using System.Threading;
using WinInterop = System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Media.Animation;
using System.Diagnostics;
using System.ComponentModel;
using System.Data.SqlServerCe;
using System.Reflection;
using System.Windows.Threading;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for KTVRoom.xaml
   /// </summary>
   public partial class KTVRoom : Window
   {
      #region variables
      private WinFormMPlayer _mPlayer;
      private PlayListManager _playListManager;

      private System.ComponentModel.BackgroundWorker _bgwAutoUpdate;

      private bool _firstTimeUser = false;

      //obsoleted, replaced by Configuration.RandomPlayEnabled
      //private bool _randomPlayStopped = false;

      private bool _noWarningRandomPlay = false;

      private Slider volumeControlSoundEffectsSlider;
      private Slider volumeControlSlider;
      private Slider orgVolumeControlSlider;

      private bool _restartPending = false;

      public BusyModel BusyModel
      { get { return _busyModel; } }
      private BusyModel _busyModel = new BusyModel();

      private Storyboard _sbNotification = new Storyboard();

      Storyboard _sbShowHide;
      Storyboard _sbHide;
      Storyboard _sbShow;

      Thread threadMPlayer2;

      /// <summary>
      /// Timer used to update the slider position
      /// </summary>
      DispatcherTimer _currentPositionTimer;

      /// <summary>
      /// Timer used to update the clock
      /// </summary>
      DispatcherTimer _systemTimeTimer;
      #endregion variables

      #region controls
      //private PlayListPanel playListPanel;
      #endregion

      public KTVRoom()
      {
         Stopwatch watch = new Stopwatch();
         watch.Start();
         try
         {
            Execute.InitializeWithDispatcher();

            //init the wmi call
            Thread thread = new Thread(() => { Guid systemID = StaticAccessor.SystemID; });
            thread.Start();
                        
            ReadConfigs();

            CultureResources.ChangeCulture(CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo));

            //check player 
            if (!StaticAccessor.Configuration.IsAirRemoteClient &&
               !StaticAccessor.Configuration.UseStreamPlayServer &&
               !File.Exists(StaticAccessor.Configuration.SelectedPlayerPath) &&
               !File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer.exe")))//not unzip yet
            {
               //workaround for .net issue related to splashscreen+messagebox
               Window window = new Window();
               window.Visibility = System.Windows.Visibility.Hidden;
               window.Show();

               MessageBox.Show(string.Format(Properties.Resources.P_PlayerNotFound, StaticAccessor.Configuration.SelectedPlayerPath),
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               window.Close();
               this.Close();
            }            

#if DEBUG
            if (!File.Exists(StaticAccessor.Configuration.SelectedPlayer))
               LocalLog.WriteMessage(System.IO.Path.GetFullPath(StaticAccessor.Configuration.SelectedPlayer));
#endif

            //warning about path too long
            if (StaticAccessor.Configuration.MasterDatabasePath != null &&
               StaticAccessor.Configuration.MasterDatabasePath.Length > 260)
            {
               //workaround for .net issue related to splashscreen+messagebox
               Window window = new Window();
               window.Visibility = System.Windows.Visibility.Hidden;
               window.Show();

               MessageBox.Show(string.Format(Properties.Resources.P_PathTooLongError,StaticAccessor.Configuration.MyDatabasePath), 
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               window.Close();
               this.Close();
            }

            try
            {
               const int minUpgradeTry = 7;
               if (StaticAccessor.Configuration.DBUpgradeTried < minUpgradeTry &&
                  !StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  UpgradeDatabase();
                  StaticAccessor.Configuration.DBUpgradeTried = minUpgradeTry;
                  StaticAccessor.Configuration.Save();
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex, false);

               //check if related to SQL version
               while (ex.InnerException != null)
                  ex = ex.InnerException;
               if (ex.StackTrace.Contains("CheckVersionMismatch"))
               {
                  MessageBox.Show(Properties.Resources.N_SQLceError, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  Application.Current.Shutdown();
                  return;
               }
            }
            
            #region validate prerequisite
            if (!SystemValidator.CheckDotNet())
            {
               MessageBox.Show(Properties.Resources.E_DotNetNotInstalled, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               Application.Current.Shutdown();
               return;
            }

            if (!SystemValidator.CheckSQLce())
            {
               MessageBox.Show(Properties.Resources.E_SQLceNotInstalled, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               Application.Current.Shutdown();
               return;
            }
            #endregion

            _playListManager = new PlayListManager(this.Dispatcher);
            ConvertersHolder.PlayListManager = _playListManager;
            StaticAccessor.PlayListManager = _playListManager;

            StaticAccessor.SyncMPlayerSetting();

            //back up myokedb.sdf
            if (!StaticAccessor.Configuration.IsAirRemoteClient)
            {
               //Thread t = new Thread(() => OkeOke.Net.Utilities.BackupHelper.BackupMyOkeDB());
               //t.Start();
               OkeOke.Net.Utilities.BackupHelper.BackupMyOkeDB();
            }
            Debug.WriteLine(watch.ElapsedMilliseconds);
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               #region IsAirRemoteClient
               OkeDBAccessor accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);

               if (accessortemp.Database == null || !accessortemp.Database.DatabaseExists())
               {
                  if (!File.Exists(StaticAccessor.Configuration.MyDatabasePath))
                  {
                     OkeDBHelper.CreateNewDatabase(StaticAccessor.Configuration.MyDatabasePath);
                     //force to create indexes
                     UpgradeDatabase();
                  }
                  accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
               }
               StaticAccessor.OkeDBAccessor = accessortemp;
               try
               {
                  StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault();
               }
               catch (Exception ex)
               {
                  if (ex.Message.Contains("The specified table does not exist. [ SearchHistory "))
                  {
                     StaticAccessor.Configuration.DBUpgradeTried = 0;
                     StaticAccessor.Configuration.Save();

                     UpgradeDatabase();

                     try
                     {
                        StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault();
                     }
                     catch (Exception ex2)
                     {
                        ExceptionHandler.HandleException(ex2);
                     }
                  }
                  else
                  {
                     ExceptionHandler.HandleException(ex);
                  }
               }
               #endregion
            }
            else
            {
               #region Initialize OkeDBAccessor
               OkeDBAccessor accessortemp = null;
               try
               {
                  _firstTimeUser = !File.Exists(StaticAccessor.Configuration.MyDatabasePath);
                  accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
                  //(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), OkeOke.SDK.Properties.Resources.N_DBFile));
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
                  MessageBox.Show(Properties.Resources.E_FailedtoInitDB, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  Application.Current.Shutdown();
                  return;
               }

               if (accessortemp.Database == null || !accessortemp.Database.DatabaseExists())
               {
                  if (accessortemp.Database != null && !accessortemp.Database.DatabaseExists())
                  {
                     MessageBox.Show(Properties.Resources.EP_AccessDBFailedFormat(StaticAccessor.Configuration.MyDatabasePath),
                         Properties.Resources.E_DBNotFound,
                         MessageBoxButton.OK, MessageBoxImage.Error);
                  }

                  if (!File.Exists(StaticAccessor.Configuration.MyDatabasePath))
                  {
                     OkeDBHelper.CreateNewDatabase(StaticAccessor.Configuration.MyDatabasePath);
                     //force to create indexes
                     UpgradeDatabase();
                  }
                  accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
               }

               if (accessortemp.Database == null)
               {
                  MessageBox.Show(Properties.Resources.EP_AccessDBFailedFormat(StaticAccessor.Configuration.MyDatabasePath),
                                          Properties.Resources.E_DBNotFound,
                                          MessageBoxButton.OK, MessageBoxImage.Error);
                  Application.Current.Shutdown();
               }

               try
               {
                  //make sure myokedb is not readonly
                  FileAttributes attr = File.GetAttributes(StaticAccessor.Configuration.MyDatabasePath);
                  if ((attr & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                     File.SetAttributes(StaticAccessor.Configuration.MyDatabasePath, FileAttributes.Normal);
               }
               catch (Exception ex)
               {
#if DEBUG
                  ExceptionHandler.HandleException(ex);
#else
                  LocalLog.WriteMessage(ex);
#endif
               }

               try
               {                  
                  try
                  {
                     accessortemp.CurrentOker = accessortemp.Database.Oker.FirstOrDefault((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
                  }
                  catch (Exception ex)
                  {
                     if (ex.Message.Contains("The specified table does not exist. [ SearchHistory "))
                     {
                        StaticAccessor.Configuration.DBUpgradeTried = 0;
                        StaticAccessor.Configuration.Save();

                        UpgradeDatabase();

                        try
                        {
                           accessortemp.CurrentOker = accessortemp.Database.Oker.FirstOrDefault((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
                        }
                        catch (Exception ex2)
                        {
                           ExceptionHandler.HandleException(ex2);
                        }
                     }
                     else
                     {
                        throw (ex);
                     }
                  }

                  if (accessortemp.CurrentOker == null)
                  {
                     accessortemp.CurrentOker = accessortemp.Database.Oker.FirstOrDefault((o) => o.Active);
                  }

                  if (accessortemp.CurrentOker == null)
                  {
                     //no active oker, create a guest
                     Oker guest = new Oker()
                     {
                        Name = "$Guest",
                        Active = true,
                        DateCreated = DateTime.Now
                     };
                     accessortemp.Database.Oker.InsertOnSubmit(guest);

                     accessortemp.Database.SubmitChanges();
                     accessortemp.CurrentOker = guest;
                  }

                  if (accessortemp.CurrentOker != null)
                  {
                     StaticAccessor.Configuration.DefaultOkerID = accessortemp.CurrentOker.ID;
                     StaticAccessor.Configuration.Save();
                  }
               }
               catch (SqlCeException ex2)
               {
                  switch (ex2.NativeError)
                  {
                     case 25039:
                        MessageBoxResult result = MessageBox.Show(Properties.Resources.N_AccessDBErrorNeedAdminMode,
                                       Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Error);

                        LocalLog.WriteMessage(ex2);
                        if (result == MessageBoxResult.Yes)
                        {
                           ProcessStartInfo info = new ProcessStartInfo(Assembly.GetExecutingAssembly().GetName().CodeBase);
                           info.Verb = "runas";
                           try
                           {
                              Process.Start(info);
                           }
                           catch{}

                           Application.Current.Shutdown();
                           return;
                        }
                        break;
                     case 25011: //Not sqlce db file
                     case 25017: //db corrupted
                        MessageBox.Show(Properties.Resources.N_DBCorrupted,
                                       Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Error);
                        Application.Current.Shutdown();
                        return; 
                     default:
                        ExceptionHandler.HandleException(ex2);
                        break;
                  }
               }
               catch (Exception ex2)
               {
                  ExceptionHandler.HandleException(ex2);
               }

               StaticAccessor.OkeDBAccessor = accessortemp;

               if (StaticAccessor.OkeDBAccessor.Database == null || !StaticAccessor.OkeDBAccessor.Database.DatabaseExists())
               {
                  MessageBox.Show(Properties.Resources.EP_AccessDBFailedFormat(StaticAccessor.Configuration.MyDatabasePath),
                      Properties.Resources.E_DBNotFound,
                      MessageBoxButton.OK, MessageBoxImage.Error);
                  LocalLog.WriteMessage(Properties.Resources.EP_AccessDBFailedFormat(StaticAccessor.Configuration.MyDatabasePath));
                  Application.Current.Shutdown();
                  return;
               }

               StaticAccessor.OkeDBAccessor.DatabaseRebuilt += new EventHandler(OkeDBAccessor_DatabaseRebuilt);

               try
               {
                  if (StaticAccessor.Configuration.DefaultKTVSetting.Type != null &&
                     StaticAccessor.OkeDBAccessor.Database.KTVType.FirstOrDefault(t => t.ID == StaticAccessor.Configuration.DefaultKTVSetting.Type.Value) == null)
                  {
                     StaticAccessor.Configuration.DefaultKTVSetting.Type = null;
                     StaticAccessor.Configuration.Save();
                  }
               }
               catch
               {
                  StaticAccessor.Configuration.DefaultKTVSetting.Type = null;
                  StaticAccessor.Configuration.Save();
               }
               #endregion
            }
            Debug.WriteLine(watch.ElapsedMilliseconds);
            try
            {
               CultureInfo c = new CultureInfo(StaticAccessor.Configuration.CultureInfo);
               if (c != null)
                  OkeDBHelper.RebuildKTVLanguageMap(c, StaticAccessor.OkeDBAccessor.Database);
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

            //force to init the static values
            bool supported = StaticAccessor.HandwritingSupported;
            //var selectedSearchType = Search.Instance.SelectedSearchType;
            KeyValuePair<SearchType, string> searchTypePair = new KeyValuePair<SearchType, string>(StaticAccessor.Configuration.SearchType, null);
            Search.Instance.SelectedSearchType = searchTypePair;

            StaticAccessor.KTVRoom = this;

            //TODO: better place
            StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
            StaticAccessor.OkeDBAccessor.BuildMultiSingerMapping();

            InitializeComponent();

            #region sign up AddPlayItems events
            ktvSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            ktvNameSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            mediaClipSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            myperfSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            #endregion

            this.ContentRendered += new EventHandler(KTVRoom_ContentRendered);
            this.Closing += new System.ComponentModel.CancelEventHandler(KTVRoom_Closing);
            this.MouseLeave += new MouseEventHandler(KTVRoom_MouseLeave);
            this.SizeChanged += new SizeChangedEventHandler(KTVRoom_SizeChanged);

            StaticAccessor.Recorder = new MP3Recorder();
            StaticAccessor.Recorder.BitRate = StaticAccessor.Configuration.BitRate;

            StaticAccessor.VideoRecorder = new CaptureWindow();
            
            string[] cultures = new string[] { "en", "en-US", "zh-CN", "zh-HK", "zh-TW", "zh-Hans" };
            foreach (string c in cultures)
            {
               OkeDBHelper.KnownCultures.Add(c, (new CultureInfoMap(c)).FullName);
            }

            //force to call static ctor
            int count = ImporterAccessor.Importers.Count;

            //auto update
            _bgwAutoUpdate = new System.ComponentModel.BackgroundWorker();
            _bgwAutoUpdate.DoWork += new System.ComponentModel.DoWorkEventHandler(_bgwAutoUpdate_DoWork);
            _bgwAutoUpdate.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(_bgwAutoUpdate_RunWorkerCompleted);

            this.PreviewKeyDown += new KeyEventHandler(KTVRoom_PreviewKeyDown);            
            this.KeyUp += new KeyEventHandler(KTVRoom_KeyUp);

            this.PreviewMouseDown +=new MouseButtonEventHandler(KTVRoom_PreviewMouseDown);

            this.Activated += new EventHandler(KTVRoom_Activated);
            this.Deactivated += new EventHandler(KTVRoom_Deactivated);
            this.SourceInitialized += new EventHandler(MainWindow_SourceInitialized);

            playerProgressSlider.Tag = false;
            ToolTipService.SetBetweenShowDelay(playerProgressSlider, 0);
            ToolTipService.SetInitialShowDelay(playerProgressSlider, 0);

            if (StaticAccessor.Configuration.WindowLayout != null)
            {
               if (!StaticAccessor.Configuration.IsWindowMaximized && 
                  !AdminSetting.Instance.IsCommercialMode)
               {
                  this.Left = StaticAccessor.Configuration.WindowLayout.Location.X;
                  this.Top = StaticAccessor.Configuration.WindowLayout.Location.Y;
                  if (!double.IsNaN(StaticAccessor.Configuration.WindowLayout.Width))
                     this.Width = StaticAccessor.Configuration.WindowLayout.Width;
                  if (!double.IsNaN(StaticAccessor.Configuration.WindowLayout.Height))
                     this.Height = StaticAccessor.Configuration.WindowLayout.Height;
                  //if (StaticAccessor.Configuration.IsPlayListVisible)
                  //   mediaSelectionColumn.Width = new GridLength(StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth);
               }
               else
               {
                  this.StateChanged += new EventHandler(KTVRoom_StateChanged);
               }
            }

            _busyModel.IsBusy = false;
            busyIndicator.DataContext = _busyModel;

            playerVolumeSlider.Value = StaticAccessor.Configuration.SoundVolume;

            _sbShowHide = this.Resources["ShowHide"] as Storyboard;
            _sbShowHide.Completed += new EventHandler(_sbShowHide_Completed);

            _sbHide = this.Resources["Hide"] as Storyboard;

            _sbShow = this.Resources["Show"] as Storyboard;

            //handle AdminSetting
            UpdateUIBasedonAdminSetting();

            double textHeight = StaticAccessor.Configuration.ShowControlButtonText ? StaticAccessor.Configuration.ControlButtonTextSize + 10 : 0;

            gridControlBarPlaceHolder.Height = StaticAccessor.Configuration.BottomSliderHeight + 8 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight + StaticAccessor.Configuration.ControlBarExtraHeight;
            //gridControlBar.MinHeight = 2 * StaticAccessor.Configuration.BottomSliderHeight + 10 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight;
            gridControlBar.MinHeight = StaticAccessor.Configuration.BottomSliderHeight + 10 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight;
            double bottomMargin = StaticAccessor.Configuration.BottomSliderHeight + 10;
            pnlButtons.Margin = new Thickness(0, 0, 0, bottomMargin);

            StaticAccessor.Configuration.PropertyChanged += new PropertyChangedEventHandler(Configuration_PropertyChanged);

            AddHandWritingButtonInPlayerMessageWindow();

            SingerListBoxColConverter.ImageMaxColumns = StaticAccessor.Configuration.SingerListMaxColCount;
            SingerListBoxColConverter.ImageMinWidth = StaticAccessor.Configuration.SingerImageMinWidth;
            SingerListBoxRowConverter.ImageMaxRows = StaticAccessor.Configuration.SingerListMaxRowCount;
            SingerListBoxRowConverter.ImageMinHeight = StaticAccessor.Configuration.SingerImageMinHeight;

            if (!StaticAccessor.Configuration.ShowDetailAudioTracks)
            {
               btnSwitchAudio.PopupContent = null;
            }

            VirtualKeyboardPanel.CurrentKeyboard = virtualKeyBoardPanel;

            //restore column width
            if (!StaticAccessor.Configuration.AutoAdjustListColumnWidth)
            {
               SetListColumnWidths(StaticAccessor.Configuration.SavedListColumnWidths);
            }

            _currentPositionTimer = new DispatcherTimer();
            _currentPositionTimer.Interval = TimeSpan.FromMilliseconds(200);
            _currentPositionTimer.Tick += new EventHandler(_currentPositionTimer_Tick);

            //force all list view to load, avoid GridViewRowPresenter null reference exception
            ktvNameSearchControl.Visibility = System.Windows.Visibility.Visible;
            ktvSearchControl.Visibility = System.Windows.Visibility.Visible;
            singerSearchControl.Visibility = System.Windows.Visibility.Visible;
            mediaClipSearchControl.Visibility = System.Windows.Visibility.Visible;
            myperfSearchControl.Visibility = System.Windows.Visibility.Visible;
            
            //=========================================================
            //Test
            //=========================================================
            
            //List<string> images = new List<string>();
            //for (int i = 0; i <= 9; i++)
            //{
            //   images.Add(string.Format(@"photos\蒋志光.jpg"));
            //}

            //container.Images = images;

            //string error;
            //StaticAccessor.OkeDBAccessor.CompactDB(true, false, out error);

            //List<string> paths = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
            //                      select k.Path).ToList();
            //using (StreamWriter writer = new StreamWriter(File.OpenWrite("path.txt")))
            //{
            //   paths.ForEach(p => writer.WriteLine(p));
            //}

            //remove ktv with # in name
            //int pcount = (from k in StaticAccessor.OkeDBAccessor.MasterDatabase.KTV
            //              where System.Data.Linq.SqlClient.SqlMethods.Like(k.SongName, "%#%")
            //              select k).Count();

            //string sqlCmd = "delete from KTV where SongName like '%#%'";
            //StaticAccessor.OkeDBAccessor.MasterDatabase.ExecuteCommand(sqlCmd);

            //pcount = (from k in StaticAccessor.OkeDBAccessor.MasterDatabase.KTV
            //          where System.Data.Linq.SqlClient.SqlMethods.Like(k.SongName, "%#%")
            //          select k).Count();

            //string error;
            //StaticAccessor.OkeDBAccessor.CompactDB(true, false, out error);

            //string sqlCmd = "delete from KTV";
            //StaticAccessor.OkeDBAccessor.MasterDatabase.ExecuteCommand(sqlCmd);
            //StaticAccessor.OkeDBAccessor.MasterDatabase.SubmitChanges();
            //string error;
            //StaticAccessor.OkeDBAccessor.CompactDB(true, false, out error);

            #region test search with numbers in name
            //LuceneSearchHelper.RebuildIndex();
            //Thread.Sleep(40000);
            //Singer singer = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.Name == "T2");

            //List<Singer> singers = new List<Singer>();
            //singers.Add(singer);
            ////LuceneSearchSinger.Reload(singers);

            //List<string> filters = new List<string>();
            //filters.Add("T2");
            //var results = LuceneSearchSinger.Find(filters, null, null, 100);

            //List<KTV> ktvs = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.SingerID == new Guid("0d3b54ca-519f-478c-9d9e-5fdaf3a769e2")).ToList();
            //LuceneSearchKTV.Reload(ktvs);

            //Dictionary<Guid, List<int>> skd;
            //Dictionary< int, bool> d2;
            //var r2 = LuceneSearchKTV.Find(filters, null, null, null, null, null, 100, true, out skd, out d2);
            
            //////test
            //Search.Instance.Filters.Clear();
            //Search.Instance.Filters.Add("s=t2");

            //ktvSearchControl.RefreshList(true);
            #endregion
         }
         catch (Exception ex)
         {
            //http://social.msdn.microsoft.com/Forums/en-US/wpf/thread/116bcd83-93bf-42f3-9bfe-da9e7de37546
            Window window = new Window();
            window.Height = 1;
            window.Width = 1;
            window.Visibility = Visibility.Hidden;
            window.Show();

            if (ex is SqlCeException && (ex as SqlCeException).NativeError == 25039)
            {
               MessageBox.Show(string.Format(Properties.Resources.N_FailedToAccessDBFile, "", StaticAccessor.Configuration.MyDatabasePath),
                  OkeOke.Net.Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            } 
            else
               ExceptionHandler.HandleException(ex);

            window.Close();
            AirRemoteServiceHost.Stop();
            try
            {
               SmartRemoteServiceHost.Stop();
            }
            catch (Exception ex1)
            {
               LocalLog.WriteMessage(ex1);
            }
            App.Current.Shutdown();
         }
         long time = watch.ElapsedMilliseconds;
         Debug.WriteLine(time);
      }

      protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
      {
         base.OnPropertyChanged(e);
         Console.WriteLine(e.Property.Name);
      }

      protected override void OnStyleChanged(Style oldStyle, Style newStyle)
      {
         base.OnStyleChanged(oldStyle, newStyle);
      }


      #region main window event handler
      void KTVRoom_StateChanged(object sender, EventArgs e)
      {
         //if (StaticAccessor.Configuration.IsPlayListVisible)
         //   mediaSelectionColumn.Width = new GridLength(StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth);
         this.StateChanged -= new EventHandler(KTVRoom_StateChanged);
      }

      void KTVRoom_ContentRendered(object sender, EventArgs e)
      {
         //set play list databinding to the list
         playListPanel.PlayListManager = _playListManager;

         #region restore UI layout
         
         if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
         {
            if (StaticAccessor.Configuration.WindowLayout != null &&
               StaticAccessor.Configuration.WindowLayout.PlayerHeight > 0 &&
               StaticAccessor.Configuration.WindowLayout.PlayerHeight < gridPlayList.ActualHeight)
            {
               playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);
            }
         }

         if (StaticAccessor.Configuration.WindowLayout != null && 
            StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth > 0 &&
            StaticAccessor.Configuration.IsPlayListVisible)
         {
            double playListColWidth = this.ActualWidth - StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth - playListSplitter.ActualWidth - labelPlayList.ActualWidth - 4;
            if (playListColWidth > 0)
               colPlayList.Width = new GridLength(playListColWidth);
         }
         #endregion

         try
         {
            CultureInfo c = new CultureInfo(StaticAccessor.Configuration.CultureInfo);
            if (c != null)
               SetUILanguage(c, false);
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#endif
         }

         Configuration_IntegratedPlayerVisibilityChanged(this, null);
         Configuration_EnablePreviewPlayerChanged(this, null);

         StaticAccessor.AdjustAudioFilterControl = adjustAudioFilterControl;

         //force to set the attached property
         StaticAccessor.Configuration.OnVKeyboardVisibilityChanged();

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
            Search.Instance.RefreshOptions();

         //english is always the default start culture
         Properties.Resources.Culture = CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo);
         
         //populate playlist history
         try
         {
            _playListManager.LoadPlayListLoadHistory();
            LoadRecentPlayLists();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         StaticAccessor.OkeDBAccessor.KTVAddedRemoved += new EventHandler(OkeDBAccessor_KTVAddedRemoved);
         StaticAccessor.OkeDBAccessor.SingerAddedRemoved += new EventHandler(OkeDBAccessor_SingerAddedRemoved);
         StaticAccessor.OkeDBAccessor.MyPerformanceAddedRemoved += new EventHandler(OkeDBAccessor_MyPerformanceAddedRemoved);
         StaticAccessor.OkeDBAccessor.MediaClipAddedRemoved += new EventHandler(OkeDBAccessor_MediaClipAddedRemoved);
         StaticAccessor.PlayListManager.PlayListChanged += new EventHandler<PlayListChangedEventArgs>(PlayListManager_PlayListChanged);
         StaticAccessor.PlayListManager.CurrentPlayingChanged += new EventHandler(PlayListManager_CurrentPlayingChanged);
         if (StaticAccessor.Configuration.EnableHttpServer &&
            !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            StartHttpServer();
         }

         //enable random play if AutoRandomPlay is true
         StaticAccessor.Configuration.RandomPlayEnabled = StaticAccessor.Configuration.AutoRandomPlay && !AdminSetting.Instance.IsCommercialMode;

         if (StaticAccessor.Configuration.RandomPlayEnabled &&
            !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            _mPlayer_OnPlayerStopped(this, null);            
         }

         DBUpdateManager.Dispatcher = this.Dispatcher;

         //check for changes anyway
         if (StaticAccessor.Configuration.EnableShareDBUpdate)
         {
            DBUpdateManager.ChangeMade();
            DBUpdateManager.DownloadChanges();
         }

         #region VirtualKeyboard - disabled
         //Application.Current.Activated += new EventHandler(Current_Activated);
         //Application.Current.Deactivated += new EventHandler(Current_Deactivated);

         //if (VirtualKeyboard.CurrentKeyboard == null)
         //{
         //   VirtualKeyboard.CurrentKeyboard = new VirtualKeyboard();
         //}

         //VirtualKeyboard.CurrentKeyboard.Enter += new RoutedEventHandler(CurrentKeyboard_Enter);
         #endregion

         #region main ui state         
         if (StaticAccessor.Configuration.AutoMaxMainUI != DisplayOption.None &&
            !AdminSetting.Instance.IsCommercialMode)
         {
            this.WindowStartupLocation = System.Windows.WindowStartupLocation.Manual;
            System.Drawing.Point location = new System.Drawing.Point(0, 0);
            if (StaticAccessor.Configuration.AutoMaxMainUI == DisplayOption.Primary)
            {
               location = System.Windows.Forms.Screen.AllScreens.First(screen => screen.Primary).WorkingArea.Location;
            }
            else if (StaticAccessor.Configuration.AutoMaxMainUI == DisplayOption.Secondary)
            {
               try
               {
                  location = System.Windows.Forms.Screen.AllScreens.First(screen => !screen.Primary).WorkingArea.Location;
               }
               catch
               {
                  //no second display
                  location = new System.Drawing.Point(0, 0);
               }
            }
            this.Left = location.X;
            this.Top = location.Y;
            this.WindowState = System.Windows.WindowState.Maximized;
         }
         else
         {
            if (StaticAccessor.Configuration.IsWindowMaximized)
               this.WindowState = System.Windows.WindowState.Maximized;
         }
         #endregion

         //playListPanel.orgVolumeControl.Value = StaticAccessor.Configuration.OriginalAudioVolume;

         _UpdatePlayerControl();

         adjustAudioFilterControl.MacButton = btnEq;

         //if (StaticAccessor.Configuration.PlayMode == PlayMode.RandomReplay)
         //{
         //   playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Collapsed;
         //}
         //else 
         if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
         {
            if (!StaticAccessor.Configuration.DefaultUnlockPlayListInNoneKaraokeMode)
            {               
               _playListManager.IsPlayListLocked = true;
            }
            else
            {
               _playListManager.IsPlayListLocked = false;
            }
         }
         else
         {
            if (StaticAccessor.Configuration.DefaultLockPlayListInKaraokeMode)
            {
               _playListManager.IsPlayListLocked = true;
            }
            else
            {
               _playListManager.IsPlayListLocked = false;
            }
         }
         playListPanel.UpdateLockUnlockButton();

         if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
         {
            //Slider orgVolumeControl = cwVolumeControl.FindUid("orgVolumeControl") as Slider;
            orgVolumeControl.Visibility = System.Windows.Visibility.Collapsed;
         }

         //if (!StaticAccessor.Configuration.FirewallToolExecuted)
         //{
         //   //run firewall tool
         //   FirewallToolExecuter.Run();
         //   StaticAccessor.Configuration.FirewallToolExecuted = true;
         //   StaticAccessor.Configuration.Save();
         //}

         if (StaticAccessor.Configuration.UseStreamPlayServer)
            StartStreamPlayHttpServer();

         TempFileRemover.RemvoeAsync();

         //load initial search results
         timer = new System.Windows.Threading.DispatcherTimer();
         timer.Interval = TimeSpan.FromSeconds(3);
         timer.Tick += new EventHandler(timer_Tick);
         timer.Start();

         if (!File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer.exe")) &&
            !Directory.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer2")))
         {
            LocalLog.WriteMessage("downloading MPlayer2...");
            threadMPlayer2 = new Thread(() =>
            {
               AppStartHelper.GetMPlayer2();
            });
            threadMPlayer2.Start();
         }

         if (!Directory.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer")) ||
            !Directory.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos")))
         {
            System.ComponentModel.BackgroundWorker unzipMPlayerWorker = new System.ComponentModel.BackgroundWorker();
            _busyModel.IsBusy = true;
            _busyModel.BusyMessage = Properties.Resources.N_InitializingApplication;
            unzipMPlayerWorker.DoWork += delegate(object sender1, System.ComponentModel.DoWorkEventArgs e1)
            {
               AppStartHelper.UnzipMPlayer();
               AppStartHelper.UnzipPhotos();
            };
            unzipMPlayerWorker.RunWorkerCompleted += delegate(object sender1, System.ComponentModel.RunWorkerCompletedEventArgs e1)
            {
               _busyModel.IsBusy = false;
            };
            unzipMPlayerWorker.RunWorkerAsync();
         }

         Search.Instance.SearchTypeChanged += new EventHandler<SearchTypeChangedEventArgs>(Instance_SearchTypeChanged);

         //build index
         if (!LuceneSearchKTV.SearcherInitialized ||
            !LuceneSearchSinger.SearcherInitialized ||
            StaticAccessor.Configuration.IndexUpgradeTried < LuceneSearchHelper.MinIndexUpgradeTried)
         {
            LuceneSearchHelper.RebuildIndex();
         }

         //test
         //Stopwatch watch = new Stopwatch();
         //watch.Reset();
         //watch.Start();
         //var f1 = LuceneSearch.FindKTV(new List<string>(new string[] { "ldh", "a" }));
         //watch.Stop();
         //Console.WriteLine("LS Get {0} results: \t{1}ms", f1.Count, watch.ElapsedMilliseconds);

         if (!StaticAccessor.Configuration.MediaPlayerVersionWarned &&
            SystemInformation.GetMediaPlayerVersion() < new Version(10, 0, 0, 0))
         {
            MessageBox.Show(Properties.Resources.N_MediaPlayerVersionWarning, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Exclamation);
            StaticAccessor.Configuration.MediaPlayerVersionWarned = true;
            StaticAccessor.Configuration.Save();
         }

         StaticAccessor.OkeDBAccessor.KTVTypeAddedRemoved += new EventHandler(OkeDBAccessor_KTVTypeAddedRemoved);
         StaticAccessor.OkeDBAccessor.LanguageAddedRemoved += new EventHandler(OkeDBAccessor_LanguageAddedRemoved);

         if (StaticAccessor.Configuration.ClickOpenPopupMenu)
            MacLabel.EnableClickPopup4All();

         if (AdminSetting.Instance.IsCommercialMode)
         {
            List<KeyValuePair<SearchType, string>> searchTypesTobeRemoved = (from k in Search.Instance.SearchTypes
                                                                             where k.Key == SearchType.MediaClip || k.Key == SearchType.MyPerformance
                                                                             select k).ToList();
            searchTypesTobeRemoved.ForEach((k) => Search.Instance.SearchTypes.Remove(k));

            BindingOperations.ClearBinding(searchOptionPanel.selectedSingerTag4KTV, UserControl.VisibilityProperty);
            BindingOperations.ClearBinding(searchOptionPanel.singerTag, UserControl.VisibilityProperty);
            searchOptionPanel.selectedSingerTag4KTV.Visibility = System.Windows.Visibility.Collapsed;
            searchOptionPanel.singerTag.Visibility = System.Windows.Visibility.Collapsed;

            StaticAccessor.Player.SetStartPosition(System.Windows.Forms.FormStartPosition.Manual);

            if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Primary)
            {
               StaticAccessor.Player.SetLocation(System.Windows.Forms.Screen.AllScreens.First(screen => screen.Primary).WorkingArea.Location);
            }
            else if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Secondary)
            {
               try
               {
                  StaticAccessor.Player.SetLocation(System.Windows.Forms.Screen.AllScreens.First(screen => !screen.Primary).WorkingArea.Location);
               }
               catch
               {
                  //no second display
                  StaticAccessor.Player.SetStartPosition(System.Windows.Forms.FormStartPosition.CenterScreen);
                  StaticAccessor.Player.SetWindowState(System.Windows.Forms.FormWindowState.Normal);
               }
            }

            StaticAccessor.Player.ShowHideUI(true);
            StaticAccessor.Player.PlayerViewState = ViewState.FullScreen;
            StaticAccessor.Player.TopMostValue = true;

            this.WindowState = System.Windows.WindowState.Normal;

            try
            {
               if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Primary)
               {
                  System.Windows.Forms.Screen screen = System.Windows.Forms.Screen.AllScreens.First(s => !s.Primary);
                  System.Drawing.Rectangle rect = screen.Bounds;//WorkingArea;
                  this.Top = rect.Location.Y;
                  this.Left = rect.Location.X;
                  this.Height = rect.Height;
                  this.Width = rect.Width;
               }
               else if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Secondary)
               {
                  try
                  {
                     System.Windows.Forms.Screen screen = System.Windows.Forms.Screen.AllScreens.First(s => s.Primary);
                     System.Drawing.Rectangle rect = screen.Bounds;//WorkingArea;
                     this.Top = rect.Location.Y;
                     this.Left = rect.Location.X;
                     this.Height = rect.Height;
                     this.Width = rect.Width;
                  }
                  catch
                  {
                     //no second display
                  }
               }
            }
            catch 
            { 
               //could be all screen are not primary, very edge case
            }
         }

         switch (Search.Instance.SelectedSearchType.Key)
         {
            case SearchType.KTVQuickSearch:
               ktvSearchControl.Visibility = System.Windows.Visibility.Visible;
               ktvNameSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               singerSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               mediaClipSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               myperfSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               break;
            case SearchType.KTVNameSearch:
               ktvSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               ktvNameSearchControl.Visibility = System.Windows.Visibility.Visible;
               singerSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               mediaClipSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               myperfSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               break;
            case SearchType.Singer:
               ktvSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               ktvNameSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               singerSearchControl.Visibility = System.Windows.Visibility.Visible;
               mediaClipSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               myperfSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               break;
            case SearchType.MediaClip:
               ktvSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               ktvNameSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               singerSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               mediaClipSearchControl.Visibility = System.Windows.Visibility.Visible;
               myperfSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               break;
            case SearchType.MyPerformance:
               ktvSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               ktvNameSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               singerSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               mediaClipSearchControl.Visibility = System.Windows.Visibility.Collapsed;
               myperfSearchControl.Visibility = System.Windows.Visibility.Visible;
               break;
         }

         Storyboard sbShow = this.Resources["ShowSearchControl"] as Storyboard;
         sbShow.Completed += new EventHandler(sbShow_Completed);

         //init handwriting 
         BackgroundWorker worker = new BackgroundWorker();
         worker.DoWork += new DoWorkEventHandler(initHandwritingWorker_DoWork);
         worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(initHandwritingWorker_RunWorkerCompleted);
         worker.RunWorkerAsync();

         #region language menus
         var menuPanel = languageSelection.PopupContent as StackPanel;
         foreach (var cMap in CultureResources.SupportedCultures)
         {
            if (cMap.Culture == null)
               continue;

            MenuItem item = new MenuItem();
            item.Tag = cMap;
            item.Click += new RoutedEventHandler(mniLanguage_Click);
            item.Header = cMap.FullName;
            menuPanel.Children.Add(item);
         }
         #endregion

         playListPanel.PlayListVisibilityChanged += playListPanel_PlayListVisibilityChanged;

         //start broadcast service
         BroadcastService.Start();

         _systemTimeTimer = new DispatcherTimer();
         _systemTimeTimer.Interval = TimeSpan.FromMinutes(1);
         _systemTimeTimer.Tick += _systemTimeTimer_Tick;
         _systemTimeTimer.Start();
         _systemTimeTimer_Tick(null, null);
         
         //LoadLastPlayList();
         Thread t = new Thread(LoadLastPlayList);
         t.Start();
         
         InitRemote();
      }

      void _systemTimeTimer_Tick(object sender, EventArgs e)
      {
         clockText.Text = string.Format("{0:HH:mm}", DateTime.Now);
      }

      void LoadLastPlayList()
      {
         if (!StaticAccessor.Configuration.AutoSaveCurrentPlayList)
            return;

         Thread.Sleep(3000);

         Dispatcher.BeginInvoke(new Action(() =>
            {
               //load last playlist
               try
               {
                  string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
                  string file = System.IO.Path.Combine(path, "LastPlayList.tpl");
                  if (File.Exists(file) && StaticAccessor.Configuration.AutoSaveCurrentPlayList)
                  {
                     int current;
                     _playListManager.LoadPlayList(file, out current);

                     if (_playListManager.PlayList.Count > 0 &&
                        current >= 0 && current < _playListManager.PlayList.Count)
                     {
                        _playListManager.Current = current;
                     }
                  }
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }));
      }

      void initHandwritingWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         HandwritingRecognizer.UpdateInstances();
      }

      void initHandwritingWorker_DoWork(object sender, DoWorkEventArgs e)
      {
         HandwritingRecognizer.Initialize();
      }

      System.Windows.Threading.DispatcherTimer timer;

      void timer_Tick(object sender, EventArgs e)
      {
         timer.Stop();
         OnSearchSettingChanged(this, null);
      }

      void KTVRoom_Activated(object sender, EventArgs e)
      {
         this.Activated -= new EventHandler(KTVRoom_Activated);

         if (_firstTimeUser)
         {
            //MessageBox.Show(Properties.Resources.N_ShareDBUpdateDetails, Properties.Resources.N_ShareDBUpdate, MessageBoxButton.OK, MessageBoxImage.None);

            StaticAccessor.Configuration.ShareDBUpdateQuestioned = true;
            StaticAccessor.Configuration.EnableShareDBUpdate = true;
            StaticAccessor.Configuration.LastMasterDBUpdateID = -1;
            StaticAccessor.Configuration.IgnoreDBUpdateInChinese = false;

            if (StaticAccessor.Configuration.IsUINoneChinese)
            {
               if (MessageBoxResult.Yes == MessageBox.Show(Properties.Resources.N_IgnoreDBUpdateInChinese, Properties.Resources.N_IgnoreDBUpdateInChineseTitle, MessageBoxButton.YesNo, MessageBoxImage.Question))
               {
                  StaticAccessor.Configuration.IgnoreDBUpdateInChinese = true;
               }
            }

            //get last master db update id
            try
            {
               string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("data", "MasterOkeDBUpdateID.txt"));
               if (File.Exists(file))
               {
                  using (StreamReader reader = new StreamReader(file))
                  {
                     string line = reader.ReadLine();
                     StaticAccessor.Configuration.LastMasterDBUpdateID = Convert.ToInt32(line);
                     line = reader.ReadLine();
                     StaticAccessor.Configuration.LastPhotoUpdateID = Convert.ToInt32(line);
                  }
               }
            }
            catch { }

            StaticAccessor.Configuration.Save();
         }

         if (_firstTimeUser)
         {
            //remove search index if exist
            LuceneSearchHelper.RebuildIndex();

            //run wizard           
            //CreateFirstUser();
            WizardDialogBox wizard = new WizardDialogBox();
            wizard.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
            try
            {
               //possible error
               //Cannot set Owner property to a Window that has not been shown previously.
               wizard.Owner = this;
            }
            catch { }
            wizard.ShowDialog();

            //skip the rest if app is closing
            if (StaticAccessor.OkeDBAccessor.Database == null)
               return;

            //add default local user if no one created
            if (StaticAccessor.Configuration.DefaultOkerID == Guid.Empty)
            {
               Oker oker = new Oker();
               oker.ID = Guid.NewGuid();
               oker.Name = Properties.Resources.N_User;
               StaticAccessor.OkeDBAccessor.AddOker(oker);
               StaticAccessor.Configuration.DefaultOkerID = oker.ID;
               StaticAccessor.Configuration.Save();
               StaticAccessor.OkeDBAccessor.CurrentOker = oker;
            }

            if (WizardData.Instance.AddKTV)
            {
               OnAddKTV(this, null);
            }
            else if (WizardData.Instance.AddMediaClip)
            {
               OnAddMediaClip(this, null);
            }
         }

         _bgwAutoUpdate.RunWorkerAsync();
      }

      void KTVRoom_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         double total = e.NewSize.Width - borderProgressDuration.ActualWidth - borderPlayMode.ActualWidth;
         if (total < 0)
            return;

         playerVolumeSlider.Width = 14 * total * 0.2 / (double)StaticAccessor.Configuration.BottomSliderHeight;
         playerProgressSlider.Width = 14 * total * 0.8 * 1.2 / (double)StaticAccessor.Configuration.BottomSliderHeight;
      }

      void KTVRoom_Deactivated(object sender, EventArgs e)
      {
         searchOptionPanel.ForceDropDownHide();
         applicationButton.IsMouseOverMe = false;
      }
      
      void KTVRoom_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         WinFormMPlayer.IsShuttingDown = true;

         //stop broadcast service
         BroadcastService.Stop();

         //try to submit changes (hit counts)
         try 
         {
            StaticAccessor.SubmitMyDBChanges();
         }
         catch { }

         bool saveSettings = false;
         if (StaticAccessor.Configuration.SearchType != Search.Instance.SelectedSearchType.Key)
         {
            StaticAccessor.Configuration.SearchType = Search.Instance.SelectedSearchType.Key;
            saveSettings = true;
         }

         if (!StaticAccessor.Configuration.AutoAdjustListColumnWidth)
         {
            StaticAccessor.Configuration.SavedListColumnWidths = GetListColumnWidths();
            saveSettings = true;
         }

         if (!AdminSetting.Instance.IsCommercialMode)
         {
            try
            {
               if (!StaticAccessor.Player.TopMostValue != StaticAccessor.Configuration.IsPlayerNotTopMost)
               {
                  StaticAccessor.Configuration.IsPlayerNotTopMost = !StaticAccessor.Player.TopMostValue;
                  saveSettings = true;
               }
            }
            catch { }
         }

         try
         {
            if (threadMPlayer2 != null && threadMPlayer2.IsAlive)
            {
               threadMPlayer2.Abort();
            }
         }
         catch { }

         if (!AdminAuthHelper.Authenticate())
         {
            e.Cancel = true;
            return;
         }
         
         if (!this.IsLoaded)
            return;

         if (StaticAccessor.VideoRecorder != null)
         {
            StaticAccessor.VideoRecorder.IsApplicationShutdown = true;
            StaticAccessor.VideoRecorder.Close();
         }

         #region hide mplayers
         try
         {
            if (_mPlayer != null)
            {
               _mPlayer.ShowHideUI(false);
               _mPlayer.Mute(true);
            }
         }
         catch { }

         try
         {
            if (StaticAccessor.PreviewPlayer != null)
               StaticAccessor.PreviewPlayer.Visible = false;
         }
         catch { }

         try
         {
            if (StaticAccessor.Player != null)
               StaticAccessor.Player.ShowHideUI(false);
         }
         catch { }
         #endregion

         if (!AdminSetting.Instance.IsCommercialMode)
         {
            if (StaticAccessor.Configuration.IsWindowMaximized != (this.WindowState == System.Windows.WindowState.Maximized))
            {
               StaticAccessor.Configuration.IsWindowMaximized = (this.WindowState == System.Windows.WindowState.Maximized);
               saveSettings = true;
            }

            WindowLayout layout = new WindowLayout()
            {
               Location = this.PointToScreen(new Point(0, 0)),
               Height = this.Height,
               Width = this.Width,
               MediaSelectionPanelWidth = mediaSelectionColumn.ActualWidth,
               PlayerHeight = playerRow.ActualHeight,
            };
            if (!layout.Equals(StaticAccessor.Configuration.WindowLayout))
            {
               StaticAccessor.Configuration.WindowLayout = layout;
               saveSettings = true;
            }
         }

         this.Hide();

         try
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
               StreamPlayClientWrapper.StopAsync();

            HttpHelper.StopLitsener();
            StopStreamPlayHttpServer();

            if (!StaticAccessor.Configuration.DisableAirRemote)
            {
               AirRemoteServiceHost.Stop();
            }
            
            if (StaticAccessor.Configuration.IsSmartRemoteEnabled)
               SmartRemoteServiceHost.Stop();
         }
         catch { }

         if (StaticAccessor.PlayListManager.PlayList.Count > 0 &&
            !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            bool saveList = false;
            if (!StaticAccessor.Configuration.DonotAskSaveCurrentPlayList)
            {
               bool donotAsk;
               MessageBoxResult result = MessageBoxEx.Show(Properties.Resources.N_SavePlayListQuestion, Properties.Resources.N_SavePlayList, out donotAsk);
               saveList = result == MessageBoxResult.Yes;
               if (donotAsk)
               {
                  StaticAccessor.Configuration.DonotAskSaveCurrentPlayList = true;
                  saveSettings = true;
               }
            }
            else
               saveList = !StaticAccessor.Configuration.NotSaveCurrentPlayList;

            if (saveList)
            {
               #region save playlist
               string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
               if (!Directory.Exists(path))
                  Directory.CreateDirectory(path);

               if (_playListManager != null)
               {
                  _playListManager.SaveCurrentList();
               }
               #endregion
            }
            else
            {
               string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(System.IO.Path.Combine(@"Data", "PlayList"), "LastPlayList.tpl"));
               if (File.Exists(file))
               {
                  try
                  {
                     File.Delete(file);
                  }
                  catch { }
               }
            }

            //save  KTVPickHistory
            if (StaticAccessor.Configuration.EnableShareDBUpdate &&
               KTVPickHistory.Instance.Picks.Count > 0)
            {
               string file = KTVPickHistory.Instance.Save();
               if (!string.IsNullOrEmpty(file))
                  DBUpdateManager.UploadFile(file);
            }
         }
         else if (!StaticAccessor.Configuration.NotSaveCurrentPlayList)
         {
            string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(System.IO.Path.Combine(@"Data", "PlayList"), "LastPlayList.tpl"));
            if (File.Exists(file))
            {
               try
               {
                  File.Delete(file);
               }
               catch { }
            }
         }

         if (StaticAccessor.Recorder != null)
            StaticAccessor.Recorder.Dispose();

         if (StaticAccessor.VideoRecorder != null)
         {
            try
            {
               StaticAccessor.VideoRecorder.Close();
            }
            catch { }
         }

         if (_mPlayer != null)
         {
            //enable closing actions like shutdown mplayer process
            _mPlayer.StandaloneMode = true;
            _mPlayer.CloseAsync();
         }

         int counter = 0;
         while (ZMPlayer.ProcessKiller.GetItemsInQueue() > 0)
         {
            Thread.Sleep(1000);
            counter++;
            if (counter > 5)
               break;
         }

         try
         {
            string[] screenshots = System.IO.Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "shot0*.png");
            if (screenshots != null)
            {
               foreach (string f in screenshots)
               {
                  File.Delete(f);
               }
            }
         }
         catch { }

         if (_restartPending && File.Exists("OkeOke.Net.exe"))
         {
            try
            {
               System.Diagnostics.Process.Start("OkeOke.Net.exe");
            }
            catch { }
         }

         if (saveSettings)
            StaticAccessor.Configuration.Save();

         //check temp folder size
         #region make sure temp folder size is less than 100MB
         try
         {
            bool tempTooBig = false;
            string[] files = Directory.GetFiles(StaticAccessor.Configuration.TempFolderFullPath, "*.*", SearchOption.AllDirectories);

            // 2
            // Calculate total bytes of all files in a loop.
            long b = 0;
            foreach (string name in files)
            {
               // 3
               // Use FileInfo to get length of each file.
               FileInfo info = new FileInfo(name);
               b += info.Length;
               if (b > 100e6)
               {
                  tempTooBig = true;
                  break;
               }
            }

            if (tempTooBig)
            {
               try
               {
                  Directory.Delete(StaticAccessor.Configuration.TempFolderFullPath, true);
                  Directory.CreateDirectory(StaticAccessor.Configuration.TempFolderFullPath);
               }
               catch { }
            }
         }
         catch { }
         #endregion

         StaticAccessor.OkeDBAccessor.Dispose();

         if (OkeOke.Net.App.Current.ShutdownMode == ShutdownMode.OnExplicitShutdown)
         {
            OkeOke.Net.App.Current.Shutdown();
         }
      }
      
      private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         if (e.NewSize.Width < this.MinWidth)
            this.Width = this.MinWidth;

         if (e.NewSize.Height < this.MinHeight)
            this.Height = this.MinHeight;

         //if (StaticAccessor.Configuration.IsPlayListVisible)
         {
            if (this.WindowState == System.Windows.WindowState.Normal)
            {
               double windowWidth = double.IsNaN(this.Width) ? this.ActualWidth : this.Width;
               //if (mediaSelectionColumn.ActualWidth > windowWidth + gridPlayList.MinWidth + 8 &&
               //   windowWidth - gridPlayList.MinWidth - 8 > 0)
               //   mediaSelectionColumn.Width = new GridLength(windowWidth - gridPlayList.MinWidth - 8);
            }

            //mediaSelectionColumn.MaxWidth = e.NewSize.Width - 30 -
            //    (StaticAccessor.Configuration.IntegratePlayerInMainUI || StaticAccessor.Configuration.UseIntegratedPlayerToPreview ? 145 : 50);

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               //gridPlayList.Height = grid1.ActualHeight;
               //playListPanel.MaxHeight = e.NewSize.Height - 145 - _mplayerPlacementTarget.MinHeight;

               //borderPlayList.MaxHeight = gridPlayList.ActualHeight - _mplayerPlacementTarget.MinHeight;
               if (grid1.ActualHeight - playListRow.ActualHeight - 6 < playerRow.ActualHeight &&
                  grid1.ActualHeight - playListRow.ActualHeight - 6 >= 0)
                  playerRow.Height = new GridLength(grid1.ActualHeight - playListRow.ActualHeight - 6);

               if (grid1.ActualHeight - playListRow.MinHeight > 40)
                  playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;

               if (grid1.ActualHeight - playerRow.MinHeight - 8 > 40)
                  playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
            }
         }
         ShowNotification(e.NewSize.Width);
      }
      #endregion

      #region application event handler
      private void Thumb_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
      {
         if (this.ActualWidth + e.HorizontalChange > 10)
            this.Width = this.ActualWidth + e.HorizontalChange;

         if (this.ActualHeight + e.VerticalChange > 10)
            this.Height = this.ActualHeight + e.VerticalChange;

         //try to see if row/col changed
      }
    
      private void ControlButtonClose_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            this.Close();
         }
         catch { }
      }

      private void ControlButtonRestore_Click(object sender, RoutedEventArgs e)
      {
         this.WindowState = WindowState.Normal;
      }

      private void ControlButtonMaximize_Click(object sender, RoutedEventArgs e)
      {
         this.WindowState = WindowState.Maximized;
      }

      private void ControlButtonMinimize_Click(object sender, RoutedEventArgs e)
      {
         this.WindowState = WindowState.Minimized;
      }

      private void pnlHeader_MouseMove(object sender, MouseEventArgs e)
      {
         if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
         {
            if (sender is Grid)
            {
               Point p = e.GetPosition(searchOptionPanel.txtFilter);
               if (p.X >= 0 && p.Y >= 0 && p.X < searchOptionPanel.txtFilter.ActualWidth && p.Y < searchOptionPanel.txtFilter.ActualHeight)
                  return;
            }

            this.DragMove();
         }
      }
     
      private void Window_StateChanged(object sender, EventArgs e)
      {
         if (this.WindowState == WindowState.Normal)
         {
            this.ControlButtonRestore.Visibility = Visibility.Collapsed;
            this.ControlButtonMaximize.Visibility = Visibility.Visible;

            //if (StaticAccessor.Configuration.IsPlayListVisible)
            {
               double windowWidth = double.IsNaN(this.Width) ? this.ActualWidth : this.Width;
               //if (mediaSelectionColumn.ActualWidth > windowWidth + gridPlayList.MinWidth + 8)
               //   mediaSelectionColumn.Width = new GridLength(windowWidth - gridPlayList.MinWidth - 8);
            }
         }
         else if (this.WindowState == WindowState.Maximized)
         {
            this.ControlButtonMaximize.Visibility = Visibility.Collapsed;
            this.ControlButtonRestore.Visibility = Visibility.Visible;
         }
      }

      private void headerBar_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         if (this.WindowState == WindowState.Normal)
         {
            this.WindowState = System.Windows.WindowState.Maximized;
         }
         else if (this.WindowState == WindowState.Maximized)
         {
            this.WindowState = System.Windows.WindowState.Normal;
         }
      }

      private void ApplicationButton_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         this.Close();
      }
      #endregion

      #region header button event handler
      private void btnSettings_Click(object sender, RoutedEventArgs e)
      {
         OnConfigureApp(this, null);
      }

      private void btnAbout_Click(object sender, RoutedEventArgs e)
      {         
         OnAbout();
      }

      private void btnManageDatabase_Click(object sender, RoutedEventArgs e)
      {
         OnManageDatabase(this, null);
      }

      private void OnManageDatabase(object sender, ExecutedRoutedEventArgs e)
      {
         if (!AdminAuthHelper.Authenticate())
            return;

         try
         {
            DBManageWindow dbManage = new DBManageWindow();
            dbManage.ShowDialog();

            if (dbManage.KTVTypeChanged)
            {
               StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();
            }

            if (dbManage.LanguageNameChanged)
            {
               StaticAccessor.OkeDBAccessor.TriggerLanguageAddedRemovedEvent();
               CultureInfo selected_culture = CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo);
               OkeDBHelper.RebuildKTVLanguageMap(selected_culture, StaticAccessor.OkeDBAccessor.Database);
            }

            DBUpdateManager.ChangeMade();

            if (dbManage.RebuildSearchIndexPending)
            {
               LuceneSearchHelper.RebuildIndex();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void OnAbout()
      {
         AboutBox about = new AboutBox();
         about.ShowDialog();
      }

      private void OnFeedback(object sender, ExecutedRoutedEventArgs e)
      {
         FeedbackWindow feedback = new FeedbackWindow();
         feedback.ShowDialog();
      }

      public void OnConfigureApp(object sender, ExecutedRoutedEventArgs e)
      {
         if (!AdminAuthHelper.Authenticate())
            return;

         //bool oldConfiguration.IntegratePlayerInMainUI = StaticAccessor.Configuration.IntegratePlayerInMainUI;
         //bool oldConfiguration.UseIntegratedPlayerToPreview = StaticAccessor.Configuration.UseIntegratedPlayerToPreview;

         //bool oldConfiguration.EnableHttpServer = StaticAccessor.Configuration.EnableHttpServer;
         //int oldConfiguration.HttpPort = StaticAccessor.Configuration.HttpPort;

         //bool oldConfiguration.IsPreferPerformance = StaticAccessor.Configuration.IsPreferPerformance;

         Configuration oldConfiguration = StaticAccessor.Configuration.Clone() as Configuration;
         bool oldIsCommercialMode = AdminSetting.Instance.IsCommercialMode;

         ConfigurationWindow cfgWindow = new ConfigurationWindow();
         // cfgWindow.Configuration = StaticAccessor.Configuration;
         cfgWindow.ShowDialog();

         //sync RandomPlayEnabled and AutoRandomPlay
         StaticAccessor.Configuration.RandomPlayEnabled = StaticAccessor.Configuration.AutoRandomPlay && !AdminSetting.Instance.IsCommercialMode;

         //just in case they are changed
         SingerListBoxColConverter.ImageMaxColumns = StaticAccessor.Configuration.SingerListMaxColCount;
         SingerListBoxColConverter.ImageMinWidth = StaticAccessor.Configuration.SingerImageMinWidth;
         SingerListBoxRowConverter.ImageMaxRows = StaticAccessor.Configuration.SingerListMaxRowCount;
         SingerListBoxRowConverter.ImageMinHeight = StaticAccessor.Configuration.SingerImageMinHeight;

         if (!oldConfiguration.CaptureSettings.Equals(StaticAccessor.Configuration.CaptureSettings))
         {
            if (StaticAccessor.VideoRecorder != null)
            {
               if (StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice == "<None>")
               {
                  StaticAccessor.VideoRecorder.Hide();
                  StaticAccessor.VideoRecorder.UnloadDevice();
               }
               else
                  StaticAccessor.VideoRecorder.ReloadDevice();
            }
         }

         if (oldConfiguration.DisableSmoothAudioSwitch != StaticAccessor.Configuration.DisableSmoothAudioSwitch)
         {
            if (_mPlayer != null)
               _mPlayer.DisableSmoothAudioSwitch = StaticAccessor.Configuration.DisableSmoothAudioSwitch;
         }

         if (!StaticAccessor.Configuration.DisableAirRemote &&
            StaticAccessor.Configuration.IsAirRemoteClient)
         {
            StaticAccessor.Configuration.IsAirRemoteClient = false;
            StaticAccessor.Configuration.Save();
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            if (HttpHelper.IsServerRunning)
               StopHttpServer();

            if (StaticAccessor.Configuration.EnableHttpServer)
            {
               StaticAccessor.Configuration.EnableHttpServer = false;
               StaticAccessor.Configuration.Save();
            }
         }
         else
         {
            if (oldConfiguration.EnableHttpServer &&
               !StaticAccessor.Configuration.EnableHttpServer)
            {
               StopHttpServer();
            }
            else if(StaticAccessor.Configuration.EnableHttpServer)
            {
               if (!oldConfiguration.EnableHttpServer)
               {
                  StartHttpServer();
               }
               else if (oldConfiguration.EnableHttpServer &&
                  oldConfiguration.HttpPort != StaticAccessor.Configuration.HttpPort)
               {
                  StartHttpServer();
               }
            }
         }

         if (oldConfiguration.HttpPort != StaticAccessor.Configuration.HttpPort &&
            StaticAccessor.Configuration.EnableHttpServer)
         {
            FirewallToolExecuter.OpenPort(StaticAccessor.Configuration.HttpPort);
         }

         StaticAccessor.Recorder.BitRate = StaticAccessor.Configuration.BitRate;

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
         {
            if (StaticAccessor.Player != null)
               StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;

            StaticAccessor.SyncMPlayerSetting();

            if (oldConfiguration.IntegratePlayerInMainUI != StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               Configuration_IntegratedPlayerVisibilityChanged(this, null);
            }
            if (oldConfiguration.UseIntegratedPlayerToPreview != StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               Configuration_EnablePreviewPlayerChanged(this, null);
            }

            if (oldConfiguration.LRCBackgroundImage != StaticAccessor.Configuration.LRCBackgroundImage ||
            oldConfiguration.LRCBackgroundOpacity != StaticAccessor.Configuration.LRCBackgroundOpacity)
            {
               if (StaticAccessor.Player != null)
                  StaticAccessor.Player.SetLRCBackgroundAsync();
            }

            if (oldConfiguration.LRCFontColor != StaticAccessor.Configuration.LRCFontColor)
            {
               if (StaticAccessor.Player != null)
                  StaticAccessor.Player.ChangeFontColorAsync();
            }
         }

         if (oldConfiguration.IsPreferPerformance != StaticAccessor.Configuration.IsPreferPerformance)
         {
            if (!StaticAccessor.Configuration.IsPreferPerformance)
               ShowNotification(this.ActualWidth);
            else
            {
               try { _sbNotification.Stop(); }
               catch { }
               pnlNotification.Visibility = System.Windows.Visibility.Collapsed;
            }
         }

         if (oldConfiguration.AirRemotePort != StaticAccessor.Configuration.AirRemotePort &&
            !StaticAccessor.Configuration.DisableAirRemote)
         {
            FirewallToolExecuter.OpenPort(StaticAccessor.Configuration.AirRemotePort);
         }

         if (!oldConfiguration.DisableAirRemote && StaticAccessor.Configuration.DisableAirRemote)
         {
            AirRemoteServiceHost.Stop();
         }

         if ((!oldConfiguration.DisableAirRemote && !StaticAccessor.Configuration.DisableAirRemote) ||
            (oldConfiguration.IsSmartRemoteEnabled && StaticAccessor.Configuration.IsSmartRemoteEnabled))
         {
            if ((!string.Equals(oldConfiguration.AirRemoteHost, StaticAccessor.Configuration.AirRemoteHost) ||
               oldConfiguration.AirRemotePort != StaticAccessor.Configuration.AirRemotePort) ||
               (!string.Equals(oldConfiguration.SmartRemoteHost, StaticAccessor.Configuration.SmartRemoteHost) ||
               oldConfiguration.SmartRemotePort != StaticAccessor.Configuration.SmartRemotePort))
            {
               InitRemote();
            }
         }

         if (oldConfiguration.IsSmartRemoteEnabled != StaticAccessor.Configuration.IsSmartRemoteEnabled)
         {
            if (StaticAccessor.Configuration.IsSmartRemoteEnabled)
               InitRemote();
            else
            {
               try 
               {
                  SmartRemoteServiceHost.Stop();
               }
               catch { }
            }
         }

         if (oldConfiguration.UseStreamPlayServer && !StaticAccessor.Configuration.UseStreamPlayServer)
         {
            StopStreamPlayHttpServer();
         }

         if (!oldConfiguration.UseStreamPlayServer && StaticAccessor.Configuration.UseStreamPlayServer)
         {
            StartStreamPlayHttpServer();

            if (!StreamPlayClientWrapper.IsInitialized)
            {
               string error;
               if (!StreamPlayClientWrapper.Initialize(out error))
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_InitStreamPlayClientFailed, error),
                     Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               }
            }
         }

         if (oldConfiguration.UseStreamPlayServer && StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (!string.Equals(oldConfiguration.StreamPlayHost, StaticAccessor.Configuration.StreamPlayHost, StringComparison.InvariantCultureIgnoreCase) ||
               oldConfiguration.StreamPlayHostPort != StaticAccessor.Configuration.StreamPlayHostPort)
            {
               string error;
               if (!StreamPlayClientWrapper.Initialize(out error))
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_InitStreamPlayClientFailed, error),
                     Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               }
            }

            if (StaticAccessor.InitializedStreamPlayLocalPort != StaticAccessor.Configuration.StreamPlayLocalPort)
            {
               StreamPlayHttpServer.StopLitsener();
               FirewallToolExecuter.OpenPort(StaticAccessor.Configuration.StreamPlayLocalPort);
               StreamPlayHttpServer.CreateLitsener(StaticAccessor.Configuration.StreamPlayLocalPort);
            }
         }

         bool restartNeeded = false;
         if (!oldConfiguration.IsAirRemoteClient && !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            if (oldConfiguration.DisableAirRemote != StaticAccessor.Configuration.DisableAirRemote)
            {
               if (!StaticAccessor.Configuration.DisableAirRemote)
                  InitRemote();
            }
         }
         else
         {
            if (oldConfiguration.IsAirRemoteClient && !StaticAccessor.Configuration.IsAirRemoteClient)
               restartNeeded = true;

            if (!oldConfiguration.IsAirRemoteClient && StaticAccessor.Configuration.IsAirRemoteClient)
               InitRemote();
            else if (StaticAccessor.Configuration.IsAirRemoteClient &&
               (oldConfiguration.AirRemotePort != StaticAccessor.Configuration.AirRemotePort ||
               !string.Equals(oldConfiguration.AirRemoteHost, StaticAccessor.Configuration.AirRemoteHost, StringComparison.InvariantCultureIgnoreCase)))
               InitRemote();
         }

         if (oldConfiguration.ClickOpenPopupMenu != StaticAccessor.Configuration.ClickOpenPopupMenu)
         {
            if (StaticAccessor.Configuration.ClickOpenPopupMenu)
               MacLabel.EnableClickPopup4All();
            else
            {
               _restartPending = true;
               MessageBox.Show(Properties.Resources.N_RestartWarning,
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Information);
               this.Close();
            }
         }

         if (oldConfiguration.ControlButtonSize != StaticAccessor.Configuration.ControlButtonSize ||
            oldConfiguration.PlayListButtonSize != StaticAccessor.Configuration.PlayListButtonSize ||
            oldConfiguration.ChildWindowScale != StaticAccessor.Configuration.ChildWindowScale)
         {
            _restartPending = true;
            if (MessageBox.Show(Properties.Resources.N_RestartQuestion, Properties.Resources.N_Warning, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
               this.Close();
         }

         if (oldConfiguration.ShowDetailAudioTracks != StaticAccessor.Configuration.ShowDetailAudioTracks)
         {
            if (!StaticAccessor.Configuration.ShowDetailAudioTracks)
               btnSwitchAudio.PopupContent = null;
            else
            {
               btnSwitchAudio.PopupContent = new StackPanel();
            }
         }

         if (restartNeeded)
         {
            _restartPending = true;
            MessageBox.Show(Properties.Resources.N_AirRemoteModeChangeRestartWarning,
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
         }

         if (oldConfiguration.IsAutoStart != StaticAccessor.Configuration.IsAutoStart)
         {
            try
            {
               //update startup
               string exePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "okeoke.net.exe");
               Microsoft.Win32.RegistryKey rkApp = Microsoft.Win32.Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
               if (rkApp == null)
               {
                  MessageBox.Show("Failed to locate proper settings in registry, please contact support@okeoke.net to resolve this issue.",
                     OkeOke.Net.Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               }
               else
               {
                  object current = rkApp.GetValue("OkeOke.net");
                  if (StaticAccessor.Configuration.IsAutoStart)
                  {
                     if (current == null || !string.Equals(current.ToString(), exePath))
                        rkApp.SetValue("OkeOke.net", exePath);
                  }
                  else
                  {
                     if (current != null)
                        rkApp.DeleteValue("OkeOke.net", false);
                  }
               }
            }
            catch (Exception ex)
            {
               StaticAccessor.Configuration.IsAutoStart = oldConfiguration.IsAutoStart;
               StaticAccessor.Configuration.Save();

               if (ex is UnauthorizedAccessException)
               {
                  MessageBox.Show(Properties.Resources.N_RunProgramAsAdmin4AutoStart, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               }
               else
                  ExceptionHandler.HandleException(ex);
            }
         }

         if (oldConfiguration.MPlayerAutoHideMouse != StaticAccessor.Configuration.MPlayerAutoHideMouse)
         {
            StaticAccessor.Player.AutoHideMouseChanged();
         }

         if (AdminSetting.Instance.IsCommercialMode != oldIsCommercialMode)
         {
            MessageBox.Show(Properties.Resources.N_RestartWarning, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
            _restartPending = true;
            this.Close();
         }
      }

      private void OnAddKTV(object sender, ExecutedRoutedEventArgs e)
      {
         if (!AdminAuthHelper.Authenticate())
            return;

         //avoid possible exception on db access when calling Database.Random()
         bool randomPlayTobeRestored = false;
         if (StaticAccessor.Configuration.RandomPlayEnabled)
         {
            StaticAccessor.Configuration.RandomPlayEnabled = false;
            randomPlayTobeRestored = true;
         }

         AddKTVWindow addKTV = new AddKTVWindow(true);
         addKTV.SetContext();
         addKTV.ShowDialog();

         if (addKTV.KTVTypeChanged)
            StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();

         if (addKTV.ItemsAdded)
         {
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate ( object s, DoWorkEventArgs e1)
            {
               List<KTVTextData> ktvTextData = null;
               List<SingerTextData> singerTextData = null;
               Execute.OnUIThread(new Action(() =>
                  {
                     ktvTextData = LuceneSearchKTV.BuildTextData(addKTV.AddedKTVs.ToList());
                     singerTextData = LuceneSearchSinger.BuildTextData(addKTV.AddedSingers.ToList());
                     _busyModel.IsBusy = true;
                     _busyModel.BusyMessage = Properties.Resources.N_BuildingKTVIndex;
                  }));

               LuceneSearchKTV.AddDocs(ktvTextData);
               Execute.OnUIThread(new Action(() =>
               {
                  _busyModel.BusyMessage = Properties.Resources.N_BuildingSingerIndex;
               }));
               LuceneSearchSinger.AddDocs(singerTextData); 
            };

            worker.RunWorkerCompleted += delegate(object sender3, RunWorkerCompletedEventArgs e3)
            {
               _busyModel.IsBusy = false;
               _busyModel.BusyMessage = string.Empty; ;
               DBManageWindow window = new DBManageWindow(addKTV.AddedKTVs);
               window.ShowDialog();
               StaticAccessor.OkeDBAccessor.TriggerKTVAddedRemovedEvent();

               if (randomPlayTobeRestored)
               {
                  StaticAccessor.Configuration.RandomPlayEnabled = true;
               }
            };

            worker.RunWorkerAsync();
         }
         else if (addKTV.AddTried)
         {
            MessageBox.Show(Properties.Resources.N_NoKTVFoundDetails, Properties.Resources.N_NoKTVFound, MessageBoxButton.OK, MessageBoxImage.Information);
         }
      }

      private void OnAddMediaClip(object sender, ExecutedRoutedEventArgs e)
      {
         if (!AdminAuthHelper.Authenticate())
            return;

         AddKTVWindow addMediaClip = new AddKTVWindow(false);
         addMediaClip.SetContext();
         addMediaClip.ShowDialog();
         if (addMediaClip.ItemsAdded)
         {
            DBManageWindow window = new DBManageWindow(addMediaClip.AddedMediaClips);
            window.ShowDialog();

            StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
         }
         else if (addMediaClip.AddTried)
         {
            MessageBox.Show(Properties.Resources.N_NoMediaClipFoundDetails, Properties.Resources.N_NoMediaClipFound, MessageBoxButton.OK, MessageBoxImage.Information);
         }
      }

      private void OnAbout(object sender, ExecutedRoutedEventArgs e)
      {
         AboutBox about = new AboutBox();
         about.ShowDialog();
      }

      private void OnCheckUpgrade(object sender, ExecutedRoutedEventArgs e)
      {
         string error;
         if (OkeOke.Net.Utilities.CheckUpgrade.IsUpgradeAvailable(out error))
         {
            _RunAutoUpdate();
         }
         else
         {
            if (string.IsNullOrEmpty(error))
            {
               MessageBox.Show(Properties.Resources.N_UpgradeNotAvailable, Properties.Resources.N_AutoUpgrade, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
               MessageBox.Show(string.Format(Properties.Resources.P_CheckUpgradeFailed, error), Properties.Resources.N_AutoUpgrade, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
      }

      private void OnClose(object sender, ExecutedRoutedEventArgs e)
      {
         if (!AdminAuthHelper.Authenticate())
            return;

         this.Close();
      }
      #endregion

      #region related to virtual keyboard
      ////force to make textbox losse focus
      //void CurrentKeyboard_Enter(object sender, RoutedEventArgs e)
      //{
      //   //TODO

      //   //if (mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.IsFocused)
      //   //   mediaSelectionPanel.pnlSearchKTV.btnAddToPlayList.Focus();
      //   //else if (mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.IsFocused)
      //   //   mediaSelectionPanel.pnlAdvSearchKTV.btnAddToPlayList.Focus();
      //   //else if (mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.IsFocused)
      //   //   mediaSelectionPanel.pnlAdvSearchKTV.btnAddToPlayList.Focus();
      //   //else if (mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.IsFocused)
      //   //   mediaSelectionPanel.pnlSearchMediaClip.btnAddToPlayList.Focus();
      //   //else if (mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.IsFocused)
      //   //   mediaSelectionPanel.pnlSearchMyPerform.btnAddToPlayList.Focus();
      //}

      //void Current_Activated(object sender, EventArgs e)
      //{
      //   if (VirtualKeyboard.CurrentKeyboard != null && _forceHideVK)
      //   {
      //      _forceHideVK = false;
      //      VirtualKeyboard.CurrentKeyboard.Visibility = System.Windows.Visibility.Visible;
      //   }
      //}

      //bool _forceHideVK = false;
      //void Current_Deactivated(object sender, EventArgs e)
      //{
      //   if (VirtualKeyboard.CurrentKeyboard != null &&
      //      VirtualKeyboard.CurrentKeyboard.Visibility == System.Windows.Visibility.Visible)
      //   {
      //      _forceHideVK = true;
      //      VirtualKeyboard.CurrentKeyboard.Hide();
      //   }
      //}
      #endregion
           
      #region oke db changed
      void OkeDBAccessor_MediaClipAddedRemoved(object sender, EventArgs e)
      {
         UpdateMediaClipSearchResults();
      }

      void OkeDBAccessor_MyPerformanceAddedRemoved(object sender, EventArgs e)
      {
         UpdateMyPerformanceSearchResults();
      }

      void OkeDBAccessor_KTVAddedRemoved(object sender, EventArgs e)
      {
         StaticAccessor.OkeDBAccessor.KTVSearchCache.Clear();

         UpdateKTVSearchResults();
      }

      void OkeDBAccessor_SingerAddedRemoved(object sender, EventArgs e)
      {
         UpdateSingerSearchResults();

         StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
      }

      void OkeDBAccessor_LanguageAddedRemoved(object sender, EventArgs e)
      {
         Execute.OnUIThread(() =>
         {
            Search.Instance.KTVSearchOption.RefreshOptions();
         });
      }

      void OkeDBAccessor_KTVTypeAddedRemoved(object sender, EventArgs e)
      {
         Execute.OnUIThread(() =>
         {
            Search.Instance.KTVSearchOption.RefreshOptions();
         });
      }
      #endregion 

      #region related to maximize window
      //http://blogs.msdn.com/b/llobo/archive/2006/08/01/maximizing-window-_2800_with-windowstyle_3d00_none_2900_-considering-taskbar.aspx
      void MainWindow_SourceInitialized(object sender, EventArgs e)
      {
         System.IntPtr handle = (new WinInterop.WindowInteropHelper(this)).Handle;
         WinInterop.HwndSource.FromHwnd(handle).AddHook(new WinInterop.HwndSourceHook(WindowProc));
      }

      private static System.IntPtr WindowProc(
              System.IntPtr hwnd,
              int msg,
              System.IntPtr wParam,
              System.IntPtr lParam,
              ref bool handled)
      {
         switch (msg)
         {
            case 0x0024:
               WmGetMinMaxInfo(hwnd, lParam);
               handled = true;
               break;
         }

         return (System.IntPtr)0;
      }

      private static void WmGetMinMaxInfo(System.IntPtr hwnd, System.IntPtr lParam)
      {

         MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));

         // Adjust the maximized size and position to fit the work area of the correct monitor
         int MONITOR_DEFAULTTONEAREST = 0x00000002;
         System.IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);

         if (monitor != System.IntPtr.Zero)
         {

            MONITORINFO monitorInfo = new MONITORINFO();
            GetMonitorInfo(monitor, monitorInfo);
            RECT rcWorkArea = monitorInfo.rcWork;
            RECT rcMonitorArea = monitorInfo.rcMonitor;
            mmi.ptMaxPosition.x = Math.Abs(rcWorkArea.left - rcMonitorArea.left);
            mmi.ptMaxPosition.y = Math.Abs(rcWorkArea.top - rcMonitorArea.top);
            mmi.ptMaxSize.x = Math.Abs(rcWorkArea.right - rcWorkArea.left);
            mmi.ptMaxSize.y = Math.Abs(rcWorkArea.bottom - rcWorkArea.top);
         }

         Marshal.StructureToPtr(mmi, lParam, true);
      }


      /// <summary>
      /// POINT aka POINTAPI
      /// </summary>
      [StructLayout(LayoutKind.Sequential)]
      public struct POINT
      {
         /// <summary>
         /// x coordinate of point.
         /// </summary>
         public int x;
         /// <summary>
         /// y coordinate of point.
         /// </summary>
         public int y;

         /// <summary>
         /// Construct a point of coordinates (x,y).
         /// </summary>
         public POINT(int x, int y)
         {
            this.x = x;
            this.y = y;
         }
      }

      [StructLayout(LayoutKind.Sequential)]
      public struct MINMAXINFO
      {
         public POINT ptReserved;
         public POINT ptMaxSize;
         public POINT ptMaxPosition;
         public POINT ptMinTrackSize;
         public POINT ptMaxTrackSize;
      };

      /// <summary>
      /// </summary>
      [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
      public class MONITORINFO
      {
         /// <summary>
         /// </summary>            
         public int cbSize = Marshal.SizeOf(typeof(MONITORINFO));

         /// <summary>
         /// </summary>            
         public RECT rcMonitor = new RECT();

         /// <summary>
         /// </summary>            
         public RECT rcWork = new RECT();

         /// <summary>
         /// </summary>            
         public int dwFlags = 0;
      }


      /// <summary> Win32 </summary>
      [StructLayout(LayoutKind.Sequential, Pack = 0)]
      public struct RECT
      {
         /// <summary> Win32 </summary>
         public int left;
         /// <summary> Win32 </summary>
         public int top;
         /// <summary> Win32 </summary>
         public int right;
         /// <summary> Win32 </summary>
         public int bottom;

         /// <summary> Win32 </summary>
         public static readonly RECT Empty = new RECT();

         /// <summary> Win32 </summary>
         public int Width
         {
            get { return Math.Abs(right - left); }  // Abs needed for BIDI OS
         }
         /// <summary> Win32 </summary>
         public int Height
         {
            get { return bottom - top; }
         }

         /// <summary> Win32 </summary>
         public RECT(int left, int top, int right, int bottom)
         {
            this.left = left;
            this.top = top;
            this.right = right;
            this.bottom = bottom;
         }


         /// <summary> Win32 </summary>
         public RECT(RECT rcSrc)
         {
            this.left = rcSrc.left;
            this.top = rcSrc.top;
            this.right = rcSrc.right;
            this.bottom = rcSrc.bottom;
         }

         /// <summary> Win32 </summary>
         public bool IsEmpty
         {
            get
            {
               // BUGBUG : On Bidi OS (hebrew arabic) left > right
               return left >= right || top >= bottom;
            }
         }
         /// <summary> Return a user friendly representation of this struct </summary>
         public override string ToString()
         {
            if (this == RECT.Empty) { return "RECT {Empty}"; }
            return "RECT { left : " + left + " / top : " + top + " / right : " + right + " / bottom : " + bottom + " }";
         }

         /// <summary> Determine if 2 RECT are equal (deep compare) </summary>
         public override bool Equals(object obj)
         {
            if (!(obj is Rect)) { return false; }
            return (this == (RECT)obj);
         }

         /// <summary>Return the HashCode for this struct (not garanteed to be unique)</summary>
         public override int GetHashCode()
         {
            return left.GetHashCode() + top.GetHashCode() + right.GetHashCode() + bottom.GetHashCode();
         }


         /// <summary> Determine if 2 RECT are equal (deep compare)</summary>
         public static bool operator ==(RECT rect1, RECT rect2)
         {
            return (rect1.left == rect2.left && rect1.top == rect2.top && rect1.right == rect2.right && rect1.bottom == rect2.bottom);
         }

         /// <summary> Determine if 2 RECT are different(deep compare)</summary>
         public static bool operator !=(RECT rect1, RECT rect2)
         {
            return !(rect1 == rect2);
         }


      }

      [DllImport("user32")]
      internal static extern bool GetMonitorInfo(IntPtr hMonitor, MONITORINFO lpmi);

      /// <summary>
      /// 
      /// </summary>
      [DllImport("User32")]
      internal static extern IntPtr MonitorFromWindow(IntPtr handle, int flags);
      #endregion                      
   }
}
