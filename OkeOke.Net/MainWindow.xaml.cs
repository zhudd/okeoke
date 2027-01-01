using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Linq.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Xml;
using Microsoft.Windows.Controls.Ribbon;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net.Controls;
using OkeOke.Net.Converters;
using OkeOke.Net.Cultures;
using OkeOke.Net.Properties;
using OkeOke.Net.Utilities;
using OkeOke.SDK;
using OkeOke.SDK.Controls;
using OkeOke.ZMPlayer;
using WinInterop = System.Windows.Interop;
using Ionic.Zip;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for MainWindow.xaml
   /// </summary>
   public partial class MainWindow
   {
      public Oker CurrentOker { get; set; }

      #region variables
      private WinFormMPlayer _mPlayer;
      private PlayListManager _playListManager;

      private System.ComponentModel.BackgroundWorker _bgwAutoUpdate;

      private bool _firstTimeUser = false;

      private bool _randomPlayStopped = false;

      private bool _noWarningRandomPlay = false;

      private Slider volumeControlSoundEffectsSlider;
      private Slider volumeControlSlider;
      private Slider orgVolumeControlSlider;

      private bool _restartPending = false;
      #endregion variables

      private BusyModel _busyModel = new BusyModel();

      public UserConfigurationPanel _userConfigPanel { get; set; }

      public SearchOptionPanel _searchOptionPanel { get; set; }
            
      public MainWindow()
      {
         try
         {
            Execute.InitializeWithDispatcher();

            //init the wmi call
            Guid systemID = StaticAccessor.SystemID;

            ReadConfigs();

            CultureResources.ChangeCulture(CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo));

            //check player
            if (!StaticAccessor.Configuration.IsAirRemoteClient &&
               !StaticAccessor.Configuration.UseStreamPlayServer &&
               !File.Exists(StaticAccessor.Configuration.SelectedPlayer))
            {
               //workaround for .net issue related to splashscreen+messagebox
               Window window = new Window();
               window.Visibility = System.Windows.Visibility.Hidden;
               window.Show();

               MessageBox.Show(string.Format(Properties.Resources.P_PlayerNotFound, StaticAccessor.Configuration.SelectedPlayer),
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               window.Close();
               this.Close();
            }
            
            try
            {
               if (StaticAccessor.Configuration.DBUpgradeTried < 1 && 
                  !StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  UpgradeDatabase();
                  StaticAccessor.Configuration.DBUpgradeTried = 1;
                  StaticAccessor.Configuration.Save();
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex, false);

               //check if related to SQL version
               while(ex.InnerException != null)
                  ex = ex.InnerException;
               if (ex.StackTrace.Contains("CheckVersionMismatch"))
               {
                  MessageBox.Show(Properties.Resources.N_SQLceError, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  Application.Current.Shutdown();
                  return;
               }
            }

            //validate prerequisite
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

            //this.Resources.MergedDictionaries
            //        .Add(Microsoft.Windows.Controls.Ribbon.PopularApplicationSkins.Office2007Black);

            if (!StaticAccessor.Configuration.IsAirRemoteClient)
               OkeOke.Net.Utilities.BackupHelper.BackupMyOkeDB();

            StaticAccessor.Configuration.ShowMediaClipSelectionChanged += new EventHandler(Configuration_ShowMediaClipSelectionChanged);
            StaticAccessor.Configuration.ShowMyPerformanceSelectionChanged += new EventHandler(Configuration_ShowMyPerformanceSelectionChanged);

            _playListManager = new PlayListManager(this.Dispatcher); 
            ConvertersHolder.PlayListManager = _playListManager;
            StaticAccessor.PlayListManager = _playListManager;

            StaticAccessor.SyncMPlayerSetting();

            //BuildWinFormMPlayer();

            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               OkeDBAccessor accessortemp  = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);

               if (accessortemp.Database == null || !accessortemp.Database.DatabaseExists())
               {                 
                  OkeDBHelper.CreateNewDatabase(StaticAccessor.Configuration.MyDatabasePath);
                  accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
               }
               StaticAccessor.OkeDBAccessor = accessortemp;
               StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault();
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

                  OkeDBHelper.CreateNewDatabase(StaticAccessor.Configuration.MyDatabasePath);
                  accessortemp = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
               }

               try
               {
                  //CurrentOker = _okedbAccessor.Database.Oker.Single((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
                  accessortemp.CurrentOker = accessortemp.Database.Oker.First((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
               }
               catch
               {
                  try
                  {
                     accessortemp.CurrentOker = accessortemp.Database.Oker.First((o) => o.Active);
                  }
                  catch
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
                  StaticAccessor.Configuration.DefaultOkerID = accessortemp.CurrentOker.ID;
                  StaticAccessor.Configuration.Save();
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

            //force to init the static values
            bool supported = StaticAccessor.HandwritingSupported;
            var selectedSearchType = Search.Instance.SelectedSearchType;

            InitializeComponent();

            #region sign up AddPlayItems events
            mediaSelectionPanel.pnlAdvSearchKTV.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            mediaSelectionPanel.pnlSearchKTV.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            mediaSelectionPanel.pnlSearchMediaClip.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            mediaSelectionPanel.pnlSearchMyPerform.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);

            ktvSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            mediaClipSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            myperfSearchControl.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            #endregion

            this.ContentRendered += new EventHandler(MainWindow_ContentRendered);
            this.Closing += new System.ComponentModel.CancelEventHandler(MainWindow_Closing);
            this.MouseLeave += new MouseEventHandler(MainWindow_MouseLeave);

            StaticAccessor.Recorder = new MP3Recorder();
            StaticAccessor.Recorder.BitRate = StaticAccessor.Configuration.BitRate;

            string[] cultures = new string[] { "en", "zh-CN", "zh-HK", "zh-TW", "en-US", "zh-Hans" };
            foreach (string c in cultures)
            {
               OkeDBHelper.KnownCultures.Add(c, (new CultureInfoMap(c)).FullName);
            }

            //force to call static ctor
            int count = ImporterAccessor.Importers.Count;

            _userConfigPanel = new UserConfigurationPanel();

            _searchOptionPanel = new SearchOptionPanel();

            //auto update
            _bgwAutoUpdate = new System.ComponentModel.BackgroundWorker();
            _bgwAutoUpdate.DoWork += new System.ComponentModel.DoWorkEventHandler(_bgwAutoUpdate_DoWork);
            _bgwAutoUpdate.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(_bgwAutoUpdate_RunWorkerCompleted);

            this.KeyUp += new KeyEventHandler(MainWindow_KeyUp);

            this.Activated += new EventHandler(MainWindow_Activated);

            this.SourceInitialized += new EventHandler(MainWindow_SourceInitialized);

            playerProgressSlider.Tag = false;
            ToolTipService.SetBetweenShowDelay(playerProgressSlider, 0);
            ToolTipService.SetInitialShowDelay(playerProgressSlider, 0);

            if (StaticAccessor.Configuration.WindowLayout != null)
            {
               if (!StaticAccessor.Configuration.IsWindowMaximized)
               {
                  this.Left = StaticAccessor.Configuration.WindowLayout.Location.X;
                  this.Top = StaticAccessor.Configuration.WindowLayout.Location.Y;
                  this.Width = StaticAccessor.Configuration.WindowLayout.Width;
                  this.Height = StaticAccessor.Configuration.WindowLayout.Height;
                  mediaSelectionColumn.Width = new GridLength(StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth);
               }
               else
               {
                  this.StateChanged += new EventHandler(MainWindow_StateChanged);
               }
            }

            StaticAccessor.MainWindow = this;
            
            _busyModel.IsBusy = false;
            busyIndicator.DataContext = _busyModel;

            playerVolumeSlider.Value = StaticAccessor.Configuration.SoundVolume;
            
            //StaticAccessor.Configuration.IntegratedPlayerVisibilityChanged += new EventHandler(Configuration_IntegratedPlayerVisibilityChanged);
            //StaticAccessor.Configuration.EnablePreviewPlayerChanged += new EventHandler(Configuration_EnablePreviewPlayerChanged);

            //if (StaticAccessor.Configuration.IntegratePlayerInMainUI)
            //{
            //   if (StaticAccessor.Configuration.WindowLayout != null)
            //      playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);
            //}
            //else
            //{
            //   playerRow.Height = new GridLength(0);
            //   playerSplitter.IsEnabled = false;
            //   playerBorder.Visibility = System.Windows.Visibility.Collapsed;
            //}

            //=========================================================
            //Test
            //=========================================================

#if DEBUG
            //StaticAccessor.Configuration.UseStreamPlayServer = true;
            //StaticAccessor.Configuration.StreamPlayHost = "127.0.0.1";
            //StaticAccessor.Configuration.StreamPlayLocalHost = "127.0.0.1";
#endif

            #region remove duplicate
            //List<string> newSingers = new List<string>();
            //Dictionary<Guid, Singer> singersTobeRemoved = new Dictionary<Guid, Singer>();

            //foreach (Singer singer in StaticAccessor.OkeDBAccessor.Database.Singer)
            //{
            //   List<Singer> singers = StaticAccessor.OkeDBAccessor.Database.Singer.Where(s => s.ID == singer.ID || SqlMethods.Like(s.Name, singer.Name)).ToList();
            //   if (singers.Count>1)
            //   {
            //      newSingers.Add(singer.Name + "\t\t" + singers.Count);
            //      Debug.WriteLine(singer.Name + "\t\t" + singers.Count);

            //      Singer singerToKeep = singers.FirstOrDefault(s => s.Type != null && s.Type != 10 && s.Type != 4);
            //      if (singerToKeep == null)
            //         singerToKeep = singers.First();
            //      foreach (Singer s in singers.Where(s=>s.ID!= singerToKeep.ID))
            //      {
            //         if (!singersTobeRemoved.ContainsKey(s.ID))
            //            singersTobeRemoved.Add(s.ID, s);
            //      }
            //   }
            //}                

            //StaticAccessor.OkeDBAccessor.Database.Singer.DeleteAllOnSubmit(singersTobeRemoved.Values);
            //StaticAccessor.OkeDBAccessor.Database.SubmitChanges();

            //int i = 0;
            #endregion

            #region add new singers


            //List<Singer> newSingers = new List<Singer>();
            //foreach (Singer singer in StaticAccessor.OkeDBAccessor.Database.Singer)
            //{
            //   Singer singer2 = StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.FirstOrDefault(s => s.ID == singer.ID || SqlMethods.Like(s.Name, singer.Name));
            //   if (singer2 == null)
            //   {
            //      newSingers.Add(OkeDBHelper.CloneEntity(singer) as Singer);
            //   }
            //}

            //newSingers.ForEach(s => Debug.WriteLine(s.Name));

            //StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.InsertAllOnSubmit(newSingers);
            //StaticAccessor.OkeDBAccessor.MasterDatabase.SubmitChanges(); 
            #endregion

            //#if DEBUG
            //                StaticAccessor.OkeDBAccessor.BuildDBUpdate("Updates");
            //#endif

            //Stopwatch sw = new Stopwatch();
            //sw.Start();
            //List<KTV> ks = StaticAccessor.OkeDBAccessor.FindKTVs(StaticAccessor.OkeDBAccessor.Database.KTV, new List<string>(new string[] { "*aasdf" }), new List<Tag>(), null, int.MaxValue);
            //sw.Stop();
            //Debug.WriteLine(sw.ElapsedMilliseconds.ToString());

            //CheckFailedKTV();

            //using (StreamWriter writer = new StreamWriter("ktv.txt"))
            //{
            //    foreach (KTV ktv in StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable())
            //    {
            //        writer.WriteLine("{0},{1},{2}", ktv.SongName, ktv.Singer.Name, ktv.Path);
            //    }
            //}
            //var ktvs = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.Path != null);

            //foreach (KTV k in ktvs)
            //{ 
            //    string p = k.Path; 
            //}

            //KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k=> k.ID!=null);

            //MyPerformance perf = new MyPerformance()
            //{
            //     DateRecorded = DateTime.Now,
            //      ID = Guid.NewGuid(),
            //       OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
            //        Path = "c:\\bb.mp3",
            //         KTVID = ktv.ID.Value,
            //};

            //StaticAccessor.OkeDBAccessor.Database.MyPerformance.InsertOnSubmit(perf);
            //StaticAccessor.OkeDBAccessor.Database.SubmitChanges();

            //List<KTV> ktvs = (from k in _okedbAccessor.Database.KTV
            //                  where k.SongAcronym.Contains("DN")
            //                  select k).ToList();
            //for (int i = 0; i < 10; i++)
            //{
            //    _playListManager.PlayList.Add(new PlayItem(_okedbAccessor.Database.Oker.First(), ktvs[i]));
            //}

            //List<KTV> ks = _okedbAccessor.FindKTVs(new string[] { "ABC" });

            //_mPlayer.Show();
            //_mPlayer.Hide();

         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            Application.Current.Shutdown();
            return;
         }
      }

      void OkeDBAccessor_DatabaseRebuilt(object sender, EventArgs e)
      {
         StaticAccessor.OkeDBAccessor.ClearAllCache();

         //reload those type lists
         mediaSelectionPanel.OkeDBAccessor = StaticAccessor.OkeDBAccessor;

         try
         {           
            StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.First((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
         }
         catch
         {
            try
            {
               StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.First((o) => o.Active);
            }
            catch
            {
               //no active oker, create a guest
               Oker guest = new Oker()
               {
                  Name = "$Guest",
                  Active = true,
                  DateCreated = DateTime.Now
               };
               StaticAccessor.OkeDBAccessor.Database.Oker.InsertOnSubmit(guest);
               StaticAccessor.OkeDBAccessor.Database.SubmitChanges();

               StaticAccessor.OkeDBAccessor.CurrentOker = guest;
            }
            StaticAccessor.Configuration.DefaultOkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID;
            StaticAccessor.Configuration.Save();
         }

         //refresh all searches
         //force to load list
         Stopwatch watch = new Stopwatch();
         watch.Start();
         mediaSelectionPanel.pnlSearchKTV.searchKTV.TriggerFiltersChangedEvent();
         watch.Stop();
         Debug.WriteLine(watch.ElapsedMilliseconds);

         watch.Reset();
         watch.Stop();
         watch.Start();
         mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.TriggerFiltersChangedEvent();
         Debug.WriteLine(watch.ElapsedMilliseconds);

         watch.Reset();
         watch.Stop();
         watch.Start();
         mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.TriggerFiltersChangedEvent();
         watch.Stop();
         Debug.WriteLine(watch.ElapsedMilliseconds);


      }

      void MainWindow_StateChanged(object sender, EventArgs e)
      {
         mediaSelectionColumn.Width = new GridLength(StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth);
         this.StateChanged -= new EventHandler(MainWindow_StateChanged);
      }

      public void Configuration_EnablePreviewPlayerChanged(object sender, EventArgs e)
      {
         this.Dispatcher.Invoke(new Action(() =>
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;
               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;

               return;
            }

            if (StaticAccessor.PreviewPlayer != null && StaticAccessor.PreviewPlayer.Visible)
               StaticAccessor.PreviewPlayer.Close();

            if (StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               gridPlayList.MinWidth = 150;

               playerSplitter.IsEnabled = true;
               playerSplitter.Visibility = System.Windows.Visibility.Visible;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Visible;

               BuildWinFormMPlayer(true);

               MPlayerOverlayWF player = new MPlayerOverlayWF(StaticAccessor.PreviewPlayer, _mplayerPlacementTarget);

               if (StaticAccessor.Configuration.WindowLayout == null)
                  StaticAccessor.Configuration.WindowLayout = new WindowLayout();
               if (StaticAccessor.Configuration.WindowLayout.PlayerHeight == 0)
               {
                  StaticAccessor.Configuration.WindowLayout.PlayerHeight = mediaSelectionColumn.ActualWidth * 0.4;
               }
               playerRow.MinHeight = 120;
               playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);           
            }
            else if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;
               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;
            }

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               mediaSelectionColumn.MaxWidth = this.ActualWidth - 30 - 145;
               playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;
               playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
            }
         }));
      }

      void Configuration_IntegratedPlayerVisibilityChanged(object sender, EventArgs e)
      {
         this.Dispatcher.Invoke(new Action(() =>
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;

               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;

               return;
            }

            if (_mPlayer != null && _mPlayer.Visible)
               _mPlayer.Close();

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               gridPlayList.MinWidth = 150;

               playerSplitter.IsEnabled = true;
               playerSplitter.Visibility = System.Windows.Visibility.Visible;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Visible;

               BuildWinFormMPlayer(false);

               //_mPlayer.Visible = true;
               //_mPlayer.Width = Convert.ToInt32(playerHost.ActualWidth);
               //_mPlayer.Height = Convert.ToInt32(playerHost.ActualHeight);
               //playerHost.Child = _mPlayer;

               //MPlayerOverlay wbo = new MPlayerOverlay(_mPlayer, _mplayerPlacementTarget);
               MPlayerOverlayWF player = new MPlayerOverlayWF(_mPlayer, _mplayerPlacementTarget);

               if (StaticAccessor.Configuration.WindowLayout == null)
                  StaticAccessor.Configuration.WindowLayout = new WindowLayout();
               if (StaticAccessor.Configuration.WindowLayout.PlayerHeight == 0)
               {
                  StaticAccessor.Configuration.WindowLayout.PlayerHeight = mediaSelectionColumn.ActualWidth * 0.4;
               }
               playerRow.MinHeight = 120;
               playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);
            }
            else 
            {
               if (!StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
               {
                  gridPlayList.MinWidth = 80;

                  playerSplitter.IsEnabled = false;
                  playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
                  _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;

                  playerRow.MinHeight = 0;
                  playerRow.Height = new GridLength(0);

                  playListRow.MaxHeight = double.PositiveInfinity;
               }

               BuildWinFormMPlayer(false);
               if (_mPlayer != null)
               {
                  _mPlayer.Visible = false;
                  _mPlayer.TopLevel = true;
               }
            }

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               mediaSelectionColumn.MaxWidth = this.ActualWidth - 30 - 145;
               playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;
               playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
            }

            if (StaticAccessor.PlayListManager.CurrentItem != null)
            {
               if (_mPlayer != null)
               {
                  _mPlayer.Visible = true;
               }
               StaticAccessor.PlayListManager.Current = StaticAccessor.PlayListManager.Current;
            }
         }));
      }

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

      int _activatedCounter = 0;
      void MainWindow_Activated(object sender, EventArgs e)
      {
         if (_activatedCounter == 0)
         {
            _activatedCounter++;
            if (!StaticAccessor.Configuration.ShareDBUpdateQuestioned)
            {
               MessageBox.Show(Properties.Resources.N_ShareDBUpdateDetails, Properties.Resources.N_ShareDBUpdate, MessageBoxButton.OK, MessageBoxImage.None);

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
                     }
                  }
               }
               catch { }

               StaticAccessor.Configuration.Save();
            }

            if (!StaticAccessor.HandwritingSupported &&
            !StaticAccessor.Configuration.HandwritingNotSupportedWarned)
            {
               MessageBox.Show(Properties.Resources.N_HandwritingNotSupported, Properties.Resources.N_Error,
                  MessageBoxButton.OK, MessageBoxImage.Exclamation);
               StaticAccessor.Configuration.HandwritingNotSupportedWarned = true;
               StaticAccessor.Configuration.Save();
            }

            if (_firstTimeUser)
            {
               CreateFirstUser();
            }

            _bgwAutoUpdate.RunWorkerAsync();
         }
         else if (_activatedCounter == 1)
         {
            if (_firstTimeUser)
            {               
               var pop = Ribbon.ApplicationMenu.GetType().GetField("_mainToggleButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
               (pop.GetValue(Ribbon.ApplicationMenu) as ToggleButton).IsChecked = true;
               Ribbon.ApplicationMenu.Focus();
            }
            this.Activated -= new EventHandler(MainWindow_Activated);
         }
      }

      public void CreateFirstUser()
      {
         Oker oker = new Oker()
         {
            ID = Guid.NewGuid(),
            Active = true,
            Disabled = false,
            DateCreated = DateTime.Now,
            Deleted = false,
            IsOnline = false,
            Name = Properties.Resources.N_NewUser,
         };
         
         AddOkerWindow addOkerWindow = new AddOkerWindow(oker);
         bool? result = addOkerWindow.ShowDialog();
         if (result != null && result.Value == true)
         {
            StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.AddOker(oker);
         }

         if (StaticAccessor.OkeDBAccessor.CurrentOker.ID != Guid.Empty)
         {
            StaticAccessor.Configuration.DefaultOkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID;
            StaticAccessor.Configuration.Save();
         }
      }

      void _mPlayer_OnKeyUp(object sender, System.Windows.Forms.KeyEventArgs e)
      {
         ShortcutAction action;

         Key key = System.Windows.Input.KeyInterop.KeyFromVirtualKey(e.KeyValue);
         if (!Shortcuts.Actions.TryGetValue(key, out action))
            return;
         else
            HandleShortcut(action);
      }

      int _keyLock = 0;
      void MainWindow_KeyUp(object sender, KeyEventArgs e)
      {
         if (e.Device.Target is TextBox)
            return;

         ShortcutAction action;
         if (!Shortcuts.Actions.TryGetValue(e.Key, out action))
            return;

         e.Handled = true;

         try
         {
            if (0 == Interlocked.CompareExchange(ref _keyLock, 1, 0))
            {
               try
               {
                  HandleShortcut(action);
               }
               finally
               {
                  _keyLock = 0;
               }
            } 
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         } 
      }

      public void HandleShortcut(ShortcutAction action)
      {
         ButtonAutomationPeer btnpeer;
         IInvokeProvider invokeProvider;
         TabItem tab;
         switch (action)
         {
            #region window control
            case ShortcutAction.ShowShortCutConfig:
               ConfigShortcutWindow window = new ConfigShortcutWindow();
               window.ShowDialog();
               break;
            case ShortcutAction.ShowHideMainWindow:
               if (this.IsActive)
                  _mPlayer.BringToFront();
               else
               {
                  if (_mPlayer.PlayerViewState == ViewState.FullScreen)
                  {
                     if (_mPlayer.TopMost)
                        _mPlayer.TopMost = false;
                  }
                  this.Activate();
               }
               break;
            case ShortcutAction.MaximizePlayer:
               if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
               {
                  if (_mPlayer.PlayerViewState != ViewState.FullScreen)
                     _mPlayer.PlayerViewState = ViewState.FullScreen;
                  else
                     _mPlayer.PlayerViewState = ViewState.Normal;
               }
               break;
            case ShortcutAction.Tab:
               SendInputClass.SimulateKey(Key.Tab);
               break;
            case ShortcutAction.Enter:
               SendInputClass.SimulateKey(Key.Enter);
               break;

            case ShortcutAction.ArrowUp:
               SendInputClass.SimulateKey(Key.Up);
               break;
            case ShortcutAction.ArrowDown:
               SendInputClass.SimulateKey(Key.Down);
               break;
            case ShortcutAction.ArrowLeft:
               SendInputClass.SimulateKey(Key.Left);
               break;
            case ShortcutAction.ArrowRight:
               SendInputClass.SimulateKey(Key.Right);
               break;
            case ShortcutAction.PageDown:
               SendInputClass.SimulateKey(Key.PageDown);
               break;
            case ShortcutAction.PageUp:
               SendInputClass.SimulateKey(Key.PageUp);
               break;
            #endregion

            #region search panel selection
            case ShortcutAction.QuickSearchKTV:
               tab = mediaSelectionPanel.pnlSearchKTV.Parent as TabItem;
               if (!tab.IsSelected)
               {
                  tab.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     tab.IsSelected = true;
                  }));

                  mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.Focus();
                     mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.SelectAll();
                  }));
               }
               else
               {
                  mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.Focus();
                  mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.SelectAll();
               }
               break;

            case ShortcutAction.AdvancedSearchKTV_Singer:
               tab = mediaSelectionPanel.pnlAdvSearchKTV.Parent as TabItem;
               if (!tab.IsSelected)
               {
                  tab.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     tab.IsSelected = true;
                  }));

                  mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.Focus();
                     mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.SelectAll();
                  }));
               }
               else
               {
                  mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.Focus();
                  mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.SelectAll();
               }
               break;
            case ShortcutAction.AdvancedSearchKTV_Song:
               tab = mediaSelectionPanel.pnlAdvSearchKTV.Parent as TabItem;
               if (!tab.IsSelected)
               {
                  tab.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     tab.IsSelected = true;
                  }));

                  mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.Focus();
                     mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.SelectAll();
                  }));
               }
               else
               {
                  mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.Focus();
                  mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.SelectAll();
               }
               break;
            case ShortcutAction.QuickSearchMediaClip:
               tab = mediaSelectionPanel.pnlSearchMediaClip.Parent as TabItem;
               if (!tab.IsSelected)
               {
                  tab.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     tab.IsSelected = true;
                  }));

                  mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.Focus();
                     mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.SelectAll();
                  }));
               }
               else
               {
                  mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.Focus();
                  mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.SelectAll();
               }
               break;
            case ShortcutAction.QuickSearchMyPerformance:
               tab = mediaSelectionPanel.pnlSearchMyPerform.Parent as TabItem;
               if (!tab.IsSelected)
               {
                  tab.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     tab.IsSelected = true;
                  }));

                  mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.Focus();
                     mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.SelectAll();
                  }));
               }
               else
               {
                  mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.Focus();
                  mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.SelectAll();
               }
               break;

            #endregion

            #region play control
            case ShortcutAction.SkipCurrent:
                if(btnSkip.IsEnabled)
                   btnSkip_Click(this, null);
               break;
            case ShortcutAction.ReplayCurrent:
               if (btnReplay.IsEnabled)
                  btnReplay_Click(this, null);
               break;
            case ShortcutAction.SwitchAudio:
               if (btnSwitchAudio.IsEnabled)
                  btnSwitchAudio_Click(this, null);
               break;
            case ShortcutAction.PausePlayCurrent:
               if (btnPausePlay.IsEnabled)
                  btnPausePlay_Click(this, null);
               break;
            case ShortcutAction.MuteOnOff:
               btnVolume_Click(this, null);
               break;

            //case ShortcutAction.SkipCurrent:
            //   if (playListPanel.SkipControl.IsEnabled)
            //   {
            //      btnpeer = new ButtonAutomationPeer(playListPanel.SkipControl);
            //      invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            //      invokeProvider.Invoke();
            //   }
            //   break;
            //case ShortcutAction.ReplayCurrent:
            //   if (playListPanel.ReplayControl.IsEnabled)
            //   {
            //      btnpeer = new ButtonAutomationPeer(playListPanel.ReplayControl);
            //      invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            //      invokeProvider.Invoke();
            //   }
            //   break;
            //case ShortcutAction.SwitchAudio:
            //   if (playListPanel.SwitchAudioControl.IsEnabled)
            //   {
            //      btnpeer = new ButtonAutomationPeer(playListPanel.SwitchAudioControl);
            //      invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            //      invokeProvider.Invoke();
            //   }
            //   break;
            //case ShortcutAction.PausePlayCurrent:
            //   if (playListPanel.PlayPauseControl.IsEnabled)
            //   {
            //      btnpeer = new ButtonAutomationPeer(playListPanel.PlayPauseControl);
            //      invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
            //      invokeProvider.Invoke();
            //   }
            //   break;
            //case ShortcutAction.MuteOnOff:
            //   _mPlayer.Mute(!_mPlayer.MuteOn);
            //   break;
            case ShortcutAction.VolumeUp:
               double volume = StaticAccessor.Configuration.SoundVolume + 10;
               if (volume > 100)
                  volume = 100;
               StaticAccessor.SetPlayerVolume(volume);
               break;
            case ShortcutAction.VolumeDown:
               volume = StaticAccessor.Configuration.SoundVolume - 10;
               if (volume < 0)
                  volume = 0;
               StaticAccessor.SetPlayerVolume(volume);
               break;
            case ShortcutAction.Forward10Seconds:
               StaticAccessor.SeekPlayer(10, true); 
               break;
            case ShortcutAction.Backword10Seconds:
               StaticAccessor.SeekPlayer(-10, true); 
               break;
            case ShortcutAction.PitchUp:
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset >= 9)
                  StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset = 10;
               else
                  StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset += 1;
               StaticAccessor.Configuration.Save();
               StaticAccessor.AdjustAudioFilterControl.AudioFilterSetting.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;

               AdjustAudioFilterControl_AudioSettingChanged(this, null);
               break;
            case ShortcutAction.PitchDown:
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset <= -9)
                  StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset = -10;
               else
                  StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset -= 1;
               StaticAccessor.Configuration.Save();
               StaticAccessor.AdjustAudioFilterControl.AudioFilterSetting.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;

               AdjustAudioFilterControl_AudioSettingChanged(this, null);
               break;
            #endregion

            #region PlayList change
            case ShortcutAction.GoToPlayList:
               Execute.OnUIThreadAsync(new Action(() =>
               {
                  if (StaticAccessor.Configuration.IsPlayListVisible)
                  {
                     playListPanel.lvPlayList.Focus();
                     if (playListPanel.lvPlayList.Items.Count > 0)
                        playListPanel.lvPlayList.SelectedItem = playListPanel.lvPlayList.Items[0];
                  }
                  else
                  {
                     //_sbShow.Begin();
                  }
               })); 
               break;
            case ShortcutAction.AddSelectedItemToPlayList:
               if (mediaSelectionPanel.tbcSearchSelect.SelectedItem == mediaSelectionPanel.tiKTVQuickSearch)
               {
                  btnpeer = new ButtonAutomationPeer(mediaSelectionPanel.pnlSearchKTV.btnAddToPlayList);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               else if (mediaSelectionPanel.tbcSearchSelect.SelectedItem == mediaSelectionPanel.tiKTVAdvSearch)
               {
                  btnpeer = new ButtonAutomationPeer(mediaSelectionPanel.pnlAdvSearchKTV.btnAddToPlayList);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               else if (mediaSelectionPanel.tbcSearchSelect.SelectedItem == mediaSelectionPanel.tiMediaClip)
               {
                  btnpeer = new ButtonAutomationPeer(mediaSelectionPanel.pnlSearchMediaClip.btnAddToPlayList);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               else if (mediaSelectionPanel.tbcSearchSelect.SelectedItem == mediaSelectionPanel.tiMyPerformance)
               {
                  btnpeer = new ButtonAutomationPeer(mediaSelectionPanel.pnlSearchMyPerform.btnAddToPlayList);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            case ShortcutAction.PlayItem_MoveUp:
               if (playListPanel.MoveUpControl.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.MoveUpControl);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            case ShortcutAction.PlayItem_MoveDown:
               if (playListPanel.MoveDownControl.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.MoveDownControl);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            case ShortcutAction.PlayItem_MoveToTop:
               if (playListPanel.MoveToTopControl.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.MoveToTopControl);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            #endregion

         }

      }

      void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (!this.IsLoaded)
            return;

         #region hide mplayers
         try
         {
            if (_mPlayer != null)
               _mPlayer.Visible = false;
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
               StaticAccessor.Player.Visible = false;
         }
         catch { }
         #endregion

         if (StaticAccessor.Configuration.IsWindowMaximized != (this.WindowState == System.Windows.WindowState.Maximized))
         {
            StaticAccessor.Configuration.IsWindowMaximized = (this.WindowState == System.Windows.WindowState.Maximized);
            StaticAccessor.Configuration.Save();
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
            StaticAccessor.Configuration.Save();
         }

         this.Hide();

         try 
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
               StreamPlayClientWrapper.StopAsync();
         }
         catch { }

         HttpHelper.StopLitsener();
         StopStreamPlayHttpServer();

         if (!StaticAccessor.Configuration.DisableAirRemote)
         {
            AirRemoteServiceHost.Stop();
         }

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
                  StaticAccessor.Configuration.Save();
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
                  if (_playListManager.CurrentItem != null && _mPlayer != null)
                  {
                     _playListManager.CurrentItem.StartPosition = _mPlayer.CurrentReplayPosition;
                  }
                  _playListManager.SaveCurrentListTo(System.IO.Path.Combine(path, "LastPlayList.tpl"));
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
               if(!string.IsNullOrEmpty(file))
                  DBUpdateManager.UploadFile(file);
            }
         }
         else if (!StaticAccessor.Configuration.NotSaveCurrentPlayList)
         {
            string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(System.IO.Path.Combine(@"Data", "PlayList"),"LastPlayList.tpl"));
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

         if (_mPlayer != null)
         {
            //enable closing actions like shutdown mplayer process
            _mPlayer.StandaloneMode = true;
            _mPlayer.Close();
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
         StaticAccessor.OkeDBAccessor.Dispose();
      }

      void Configuration_ShowMyPerformanceSelectionChanged(object sender, EventArgs e)
      {
         mediaSelectionPanel.tiMyPerformance.Visibility = StaticAccessor.Configuration.ShowMyPerformanceSelection ? Visibility.Visible : Visibility.Collapsed;
      }

      void Configuration_ShowMediaClipSelectionChanged(object sender, EventArgs e)
      {
         mediaSelectionPanel.tiMediaClip.Visibility = StaticAccessor.Configuration.ShowMediaClipSelection ? Visibility.Visible : Visibility.Collapsed;
      }

      public void OnPlayItemsAdded(PlayItemsAddedEventArgs args)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
            {
               //foreach (PlayItem item in args.PlayItems)
               //{
               //   _playListManager.Add(item);
               //}

               _playListManager.AddPendingPlayItems(args.PlayItems);

               if (StaticAccessor.Configuration.AutoRandomPlay && !_randomPlayStopped)
               {
                  if (!_noWarningRandomPlay)
                  {
                     bool dontAskMeAgain = false;
                     if (MessageBoxEx.Show(Properties.Resources.N_StopRandomPlayQ, Properties.Resources.N_AreYouSure,
                         out dontAskMeAgain) == MessageBoxResult.Yes)
                     {
                        _randomPlayStopped = true;
                        StaticAccessor.PlayListManager.RandomPlayStopped = true;
                     }
                     else
                     {
                        if (dontAskMeAgain)
                           _noWarningRandomPlay = dontAskMeAgain;
                     }
                  }
               }
            }));
      }

      void MainWindow_ContentRendered(object sender, EventArgs e)
      {
         InitRemote();

         Configuration_IntegratedPlayerVisibilityChanged(this, null);
         Configuration_EnablePreviewPlayerChanged(this, null);

         StaticAccessor.AdjustAudioFilterControl = btnEq.PopupContent as AdjustAudioFilterControl;

         //force to set the attached property
         StaticAccessor.Configuration.OnVKeyboardVisibilityChanged();

         //set play list databinding to the list
         playListPanel.PlayListManager = _playListManager;

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
            mediaSelectionPanel.OkeDBAccessor = StaticAccessor.OkeDBAccessor;

         Binding binding;

         //binding = new Binding();
         //binding.Mode = BindingMode.OneTime;
         //binding.Source = StaticAccessor.Configuration;
         //binding.Path = new PropertyPath("ShowMediaClipSelection");
         //mediaSelectionPanel.tiMediaClip.SetBinding(ClosableTabItem.CIsVisibleProperty, binding);


         //binding = new Binding();
         //binding.Mode = BindingMode.OneTime;
         //binding.Source = StaticAccessor.Configuration;
         //binding.Path = new PropertyPath("ShowMyPerformanceSelection");
         //mediaSelectionPanel.tiMyPerformance.SetBinding(ClosableTabItem.CIsVisibleProperty, binding);

         mediaSelectionPanel.tiMediaClip.Visibility = StaticAccessor.Configuration.ShowMediaClipSelection ? Visibility.Visible : Visibility.Collapsed;
         mediaSelectionPanel.tiMyPerformance.Visibility = StaticAccessor.Configuration.ShowMyPerformanceSelection ? Visibility.Visible : Visibility.Collapsed;

         #region Ribbon
         Ribbon ribbon = this.Ribbon;
         RibbonApplicationMenuItem mni;
         RibbonCommand cmd;
         RibbonButton btn;

         //RibbonApplicationMenu menu = new RibbonApplicationMenu();
         //cmd = AppCommands.Close;
         //cmd.Executed += new ExecutedRoutedEventHandler(OnClose);
         //menu.Command = cmd;
         ribbon.ApplicationMenu.Command = AppCommands.AppClose;
         ribbon.ApplicationMenu.PreviewMouseDown += new MouseButtonEventHandler(ApplicationMenu_PreviewMouseDown);

         //ConfigureApp
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.ConfigureApp;
         mni.Command = cmd;
         ribbon.ApplicationMenu.Items.Add(mni);

         //AddKTV
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.AddKTV;
         mni.Command = cmd;
         if (StaticAccessor.Configuration.IsAirRemoteClient)
            mni.IsEnabled = false;
         ribbon.ApplicationMenu.Items.Add(mni);

         //AddKTV
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.AddMediaClip;
         mni.Command = cmd;
         if (StaticAccessor.Configuration.IsAirRemoteClient)
            mni.IsEnabled = false;
         ribbon.ApplicationMenu.Items.Add(mni);

         //ManageDatabase
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.ManageDatabase;
         mni.Command = cmd;
         ribbon.ApplicationMenu.Items.Add(mni);

         //TODO:
         //ManageUser
         //mni = new RibbonApplicationMenuItem();
         //cmd = AppCommands.ManageUser;
         //mni.Command = cmd;
         //ribbon.ApplicationMenu.Items.Add(mni);

         //Separator
         ribbon.ApplicationMenu.Items.Add(new Separator());

         //CheckUpgrade
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.CheckUpgrade;
         mni.Command = cmd;
         ribbon.ApplicationMenu.Items.Add(mni);

         //About
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.About;
         mni.Command = cmd;
         ribbon.ApplicationMenu.Items.Add(mni);

         //Close
         mni = new RibbonApplicationMenuItem();
         cmd = AppCommands.Close;
         mni.Command = cmd;
         ribbon.ApplicationMenu.Items.Add(mni);

         ////Ribbon.QuickAccessToolBar
         //btn = new RibbonButton();
         //btn.Command = AppCommands.EnableVirtualKeyboard;
         //ribbon.QuickAccessToolBar.Items.Add(btn);

         btn = new RibbonButton();
         btn.Command = AppCommands.ConfigureApp;
         ribbon.QuickAccessToolBar.Items.Add(btn);

         btn = new RibbonButton();
         btn.Command = AppCommands.ManageDatabase;
         ribbon.QuickAccessToolBar.Items.Add(btn);

         //btn = new RibbonButton();
         //btn.Command = AppCommands.ManageUser;
         //ribbon.QuickAccessToolBar.Items.Add(btn);

         btn = new RibbonButton();
         btn.Name = "btnAbout";
         btn.Command = AppCommands.About;
         ribbon.QuickAccessToolBar.Items.Add(btn);

         ribbon.IsMinimized = true;
         //ribbon.QuickAccessToolBar.Visibility = Visibility.Collapsed;
         ribbon.QuickAccessToolBar.CanUserCustomize = false;
         //TODO: add quick access bar button 
         #endregion

         #region User configuration panel
         //_userConfigPanel = new UserConfigurationPanel();

         //this.RibbonbarGrid.Children.Add(_userConfigPanel);

         //english is always the default start culture
         Properties.Resources.Culture = CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo);

         //only attach SelectionChanged event here to avoid the culture being updated twice
         _userConfigPanel.cboUILanguages.SelectionChanged += new System.Windows.Controls.SelectionChangedEventHandler(this.cboUILanguages_SelectionChanged);
        //in case all language dll are failed to be loaded
         try
         {
            _userConfigPanel.cboUILanguages.SelectedItem = //new CultureInfoMap(StaticAccessor.Configuration.CultureInfo);
               CultureResources.SupportedCultures.First(c => c.Culture.Name.Equals(StaticAccessor.Configuration.CultureInfo, StringComparison.InvariantCultureIgnoreCase));
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         //foreach (CultureInfoMap c in CultureResources.SupportedCultures)
         //for(int i =0; i<CultureResources.SupportedCultures.Count; i++)
         //{
         //    CultureInfoMap c = CultureResources.SupportedCultures[i];
         //    if (c.Culture.Name.Equals(StaticAccessor.Configuration.CultureInfo, StringComparison.InvariantCultureIgnoreCase))
         //    {
         //        //_userConfigPanel.cboUILanguages.SelectedItem = c;
         //        _userConfigPanel.cboUILanguages.SelectedIndex = i;
         //    }
         //}
         //var culture = CultureResources.SupportedCultures.First(c => c.Culture.Name.Equals(StaticAccessor.Configuration.CultureInfo, StringComparison.InvariantCultureIgnoreCase));
         //_userConfigPanel.cboUILanguages.SelectedIndex = CultureResources.SupportedCultures.IndexOf(culture);

         binding = new Binding();
         //binding.Source = this;
         binding.Source = StaticAccessor.OkeDBAccessor;
         binding.Path = new PropertyPath("CurrentOker");
         binding.Mode = BindingMode.TwoWay;
         //binding.Converter = OkeOke.Net.Converters.ConvertersHolder.OkerNameConverter;
         _userConfigPanel.cboUser.SetBinding(ComboBox.SelectedItemProperty, binding);

         #endregion

         #region SearchOptionPanel         
         this.RibbonbarGrid.Children.Add(_searchOptionPanel);
         #endregion
         //load last playlist
         try
         {
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
            string file = System.IO.Path.Combine(path, "LastPlayList.tpl");
            if (File.Exists(file))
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

         //populate playlist history
         try
         {
            _playListManager.LoadPlayListLoadHistory();
            _playListManager.PlayListLoadHistoryChanged += new EventHandler(_playListManager_PlayListLoadHistoryChanged);

            _playListManager_PlayListLoadHistoryChanged(this, null);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         //force to load list
         Stopwatch watch = new Stopwatch();
         watch.Start();
         mediaSelectionPanel.pnlSearchKTV.searchKTV.SearchString = "";
         watch.Stop();
         Debug.WriteLine(watch.ElapsedMilliseconds);
         watch.Reset();
         watch.Stop();
         watch.Start();
         mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.SearchString = "";
         Debug.WriteLine(watch.ElapsedMilliseconds);
         watch.Reset();
         watch.Stop();
         watch.Start();
         mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.SearchString = "";
         watch.Stop();
         Debug.WriteLine(watch.ElapsedMilliseconds);

         StaticAccessor.OkeDBAccessor.KTVAddedRemoved += new EventHandler(OkeDBAccessor_KTVAddedRemoved);
         StaticAccessor.OkeDBAccessor.MyPerformanceAddedRemoved += new EventHandler(OkeDBAccessor_MyPerformanceAddedRemoved);
         StaticAccessor.OkeDBAccessor.MediaClipAddedRemoved += new EventHandler(OkeDBAccessor_MediaClipAddedRemoved);
         StaticAccessor.PlayListManager.PlayListChanged += new EventHandler<PlayListChangedEventArgs>(PlayListManager_PlayListChanged);
         StaticAccessor.PlayListManager.CurrentPlayingChanged += new EventHandler(PlayListManager_CurrentPlayingChanged);
         if (StaticAccessor.Configuration.EnableHttpServer &&
            !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            StartHttpServer();
         }

         if (StaticAccessor.Configuration.AutoRandomPlay)
         {
            _mPlayer_OnPlayerStopped(this, null);
            _mPlayer.IsRandomPlay = true;
         }

         DBUpdateManager.Dispatcher = this.Dispatcher;

         //check for changes anyway
         DBUpdateManager.ChangeMade();
         DBUpdateManager.DownloadChanges();

         Application.Current.Activated += new EventHandler(Current_Activated);
         Application.Current.Deactivated += new EventHandler(Current_Deactivated);

         if (VirtualKeyboard.CurrentKeyboard == null)
         {
            VirtualKeyboard.CurrentKeyboard = new VirtualKeyboard();
         }

         VirtualKeyboard.CurrentKeyboard.Enter += new RoutedEventHandler(CurrentKeyboard_Enter);

         if (StaticAccessor.Configuration.IsWindowMaximized)
            this.WindowState = System.Windows.WindowState.Maximized;

         playListPanel.orgVolumeControl.Value = StaticAccessor.Configuration.OriginalAudioVolume;

         _UpdatePlayerControl();

         (btnEq.PopupContent as AdjustAudioFilterControl).MacButton = btnEq;

         if (StaticAccessor.Configuration.PlayMode == PlayMode.RandomReplay)
         {
            playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Collapsed;
         }
         else if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke &&
            !StaticAccessor.Configuration.DefaultUnlockPlayListInNoneKaraokeMode)
         {
            playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Visible;
            _playListManager.IsPlayListLocked = true;
            playListPanel.LockUnlockControl.Command = AppCommands.UnlockPlayList;
         }

         if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
         {
            Slider orgVolumeControl = (btnVolume.PART_PopupContentPresenter.Content as UIElement).FindUid("orgVolumeControl") as Slider;
            orgVolumeControl.Visibility = System.Windows.Visibility.Collapsed;
         }

         if (!StaticAccessor.Configuration.FirewallToolExecuted)
         {
            //run firewall tool
            FirewallToolExecuter.Run();
            StaticAccessor.Configuration.FirewallToolExecuted = true;
            StaticAccessor.Configuration.Save();
            //if (FirewallToolExecuter.Run())
            //{
            //   StaticAccessor.Configuration.FirewallToolExecuted = true;
            //   StaticAccessor.Configuration.Save();
            //}
         }

         if(StaticAccessor.Configuration.UseStreamPlayServer)
            StartStreamPlayHttpServer();

         TempFileRemover.RemvoeAsync();

         //load initial search results
         OnSearchSettingChanged(this, null);
      }

      #region trigger mouse click in code - not used
      
      void timer_Tick(object sender, EventArgs e)
      {
         var pos = System.Windows.Forms.Cursor.Position;
         ((DispatcherTimer)sender).Stop();
         mouse_event(MOUSEEVENTF_LEFTDOWN, Convert.ToInt64(this.Left + 22), Convert.ToInt64(this.Top + 22), 0, 0);
         mouse_event(MOUSEEVENTF_LEFTUP, Convert.ToInt64(this.Left + 22), Convert.ToInt64(this.Top + 22), 0, 0);
      }

      private const int MOUSEEVENTF_LEFTDOWN = 0x02;
      private const int MOUSEEVENTF_LEFTUP = 0x04;
      private const int MOUSEEVENTF_RIGHTDOWN = 0x08;
      private const int MOUSEEVENTF_RIGHTUP = 0x10;

      [DllImport("user32.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.StdCall)]
      public static extern void mouse_event(long dwFlags, long dx, long dy, long cButtons, long dwExtraInfo);

      #endregion

      void _mPlayer_OnPlayerStarted(object sender, EventArgs e)
      {
         Dispatcher.Invoke(new Action(() =>
        {
           btnPausePlay.IsEnabled = true;
           btnSwitchAudio.IsEnabled = true;

           playerProgressSlider.IsEnabled = true;
           playerProgressSlider.Maximum = _mPlayer.MaxReplayPosition;
           playerProgressSlider.Value = _mPlayer.CurrentReplayPosition;

           if (StaticAccessor.PlayListManager.CurrentItem!= null &&
              StaticAccessor.PlayListManager.CurrentItem.KTV != null)
           {
              KTVPickHistory.Instance.Add(StaticAccessor.PlayListManager.CurrentItem.KTV, 1);
           }
        }));
      }

      void _mPlayer_OnPlayerPausedChanged(object sender, EventArgs e)
      {
         Dispatcher.Invoke(new Action(() =>
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            if (_mPlayer.Status == PlayerStatus.Paused )
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
            }
            else
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
            }
         }));
      }

      //force to make textbox losse focus
      void CurrentKeyboard_Enter(object sender, RoutedEventArgs e)
      {
         if (mediaSelectionPanel.pnlSearchKTV.searchKTV.txtFilter.IsFocused)
            mediaSelectionPanel.pnlSearchKTV.btnAddToPlayList.Focus();
         else if (mediaSelectionPanel.pnlAdvSearchKTV.searchKTV.txtFilter.IsFocused)
            mediaSelectionPanel.pnlAdvSearchKTV.btnAddToPlayList.Focus();
         else if (mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.txtFilter.IsFocused)
            mediaSelectionPanel.pnlAdvSearchKTV.btnAddToPlayList.Focus();
         else if (mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.txtFilter.IsFocused)
            mediaSelectionPanel.pnlSearchMediaClip.btnAddToPlayList.Focus();
         else if (mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.txtFilter.IsFocused)
            mediaSelectionPanel.pnlSearchMyPerform.btnAddToPlayList.Focus();
      }

      void Current_Activated(object sender, EventArgs e)
      {
         if (VirtualKeyboard.CurrentKeyboard != null && _forceHideVK)
         {
            _forceHideVK = false;
            VirtualKeyboard.CurrentKeyboard.Visibility = System.Windows.Visibility.Visible;
         }
      }

      bool _forceHideVK = false;
      void Current_Deactivated(object sender, EventArgs e)
      {
         if (VirtualKeyboard.CurrentKeyboard != null &&
            VirtualKeyboard.CurrentKeyboard.Visibility == System.Windows.Visibility.Visible)
         {
            _forceHideVK = true;
            VirtualKeyboard.CurrentKeyboard.Hide();
         }

         btnReplay.IsMouseOverMe = false;
         btnSkip.IsMouseOverMe = false;
         btnPausePlay.IsMouseOverMe = false;
         btnSwitchAudio.IsMouseOverMe = false;
         btnRecord.IsMouseOverMe = false;
         btnEq.IsMouseOverMe = false;
         btnVolume.IsMouseOverMe = false;
         btnPlayList.IsMouseOverMe = false;
      }

      void PlayListManager_PlayListChanged(object sender, PlayListChangedEventArgs e)
      {  
         if (_playListManager.PlayList.Count == 0 &&
            StaticAccessor.Configuration.AutoRandomPlay && !_randomPlayStopped)
         {
            _mPlayer_OnPlayerStopped(this, null);            
         }

         Dispatcher.BeginInvoke(new Action(() =>
         {
            ShowNotification(this.ActualWidth);

            if (_playListManager.PlayList.Count == 0)
            {
               btnSkip.IsPressed = false;
               btnSkip.IsEnabled = false;

               btnReplay.IsPressed = false;
               btnReplay.IsEnabled = false;

               btnSwitchAudio.IsEnabled = false;
               btnPausePlay.IsEnabled = false;

               playerProgressSlider.IsEnabled = false;
               playerProgressSlider.Maximum = 0;
               playerProgressSlider.Value = 0;
            }
            else
            {
               btnSkip.IsEnabled = true;
               btnReplay.IsEnabled = true;
               btnSwitchAudio.IsEnabled = true;
            }

            //refresh toolbar button
            if (e != null && e.PlayListChange == PlayListChange.RefreshCurrent)
               _UpdatePlayerControl();

         }));
      }

      void PlayListManager_CurrentPlayingChanged(object sender, EventArgs e)
      {
         Dispatcher.BeginInvoke(new Action(() =>
         {
            _UpdatePlayerControl();
         }));
      }

      void _mPlayer_OnPlayerStopped(object sender, EventArgs e)
      {
         if (StaticAccessor.Configuration.AutoRandomPlay && !_randomPlayStopped)
         {
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
               try
               {
                  KTV ktv = null;
                  try
                  {
                     ktv = StaticAccessor.OkeDBAccessor.GetRandomKTV();
                  }
                  catch (Exception ex)
                  {
                     ExceptionHandler.HandleException(ex);
                  }
                  if (ktv != null)
                  {
                     List<PlayItem> items = new List<PlayItem>();
                     items.Add(new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv));
                     _playListManager.AddPendingPlayItems(items);
                  }
                  else
                  {
                     _randomPlayStopped = true;
                     StaticAccessor.PlayListManager.RandomPlayStopped = true;
                     MessageBox.Show(Properties.Resources.N_RandomPlayStoppedNoSongFound, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
                  }
               }
               catch (Exception ex)
               {
                  ExceptionHandler.HandleException(ex);
               }
            }));
         }

         this.Dispatcher.BeginInvoke(new Action(() =>
            {
               btnPausePlay.IsEnabled = false;
               btnSwitchAudio.IsEnabled = false;
               playerProgressSlider.IsEnabled = false;
               playerProgressSlider.Maximum = 0;
               playerProgressSlider.Value = 0;
            }));
      }

      void _mPlayer_OnNextPlayItemAlert(object sender, EventArgs e)
      {
         if ((StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke ||
            StaticAccessor.Configuration.PlayMode == PlayMode.OrderedReplay) &&
            _playListManager.PlayList.Count > 1)
         {
            string msg = string.Empty;
            int index = 0;
            if (!StaticAccessor.PlayListManager.IsPlayListLocked)
            {
               index = 1;
            }
            else
            {
               if (_playListManager.Current == _playListManager.PlayList.Count - 1)
               {
                  index = 0;
               }
               else
               {
                  index = _playListManager.Current + 1;
               }
            }
            if (_playListManager.PlayList[index].KTV != null)
               msg = string.Format("{0}: {1} - {2} [{3}]", Properties.Resources.N_NextKTV,
                  _playListManager.PlayList[index].KTV.Singer == null ? "" : _playListManager.PlayList[index].KTV.Singer.Name,
                  _playListManager.PlayList[index].KTV.SongName,
                  _playListManager.PlayList[index].KTV.Length.HasValue ?
                     ConvertersHolder.DurationConverter.Convert(_playListManager.PlayList[index].KTV.Length.Value, null, null, null) :
                     0);
            else
               msg = string.Format("{0}: {1} [{2}]", Properties.Resources.N_NextItem,
                  _playListManager.PlayList[index].Name,
                   ConvertersHolder.DurationConverter.Convert(_playListManager.PlayList[index].Duration, null, null, null));

            StaticAccessor.ShowMessageInPlayer(msg);
         }
      }

      public void StartHttpServer()
      {
         HttpHelper.CreateLitsener(StaticAccessor.Configuration.HttpPort);
         HttpHelper.Dispatcher = this.Dispatcher;
         try
         {
            if (HttpHelper.IsServerRunning)
            {
               HttpHelper.PlayItemsAdded -= new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            }
         }
         catch { }

         HttpHelper.PlayItemsAdded += new PlayItemsAddedEventHandler(OnPlayItemsAdded);
      }

      public void StopHttpServer()
      {
         try
         {
            if (HttpHelper.IsServerRunning)
            {
               HttpHelper.PlayItemsAdded -= new PlayItemsAddedEventHandler(OnPlayItemsAdded);
            }
         }
         catch { }

         HttpHelper.StopLitsener();
      }

      void ApplicationMenu_PreviewMouseDown(object sender, MouseButtonEventArgs e)
      {
         e.Handled = false;
         if (VirtualKeyboard.CurrentKeyboard != null)
            VirtualKeyboard.CurrentKeyboard.Hide();
      }

      void ApplicationMenu_MouseDown(object sender, MouseButtonEventArgs e)
      {
         if (VirtualKeyboard.CurrentKeyboard != null)
            VirtualKeyboard.CurrentKeyboard.Hide();
      }

      void _mPlayer_OnLocaleWarning(object sender, EventArgs e)
      {
         if (StaticAccessor.Configuration != null)
         {
            if (StaticAccessor.Configuration.LocaleWarningShown)
               return;

            StaticAccessor.Configuration.LocaleWarningShown = true;
            try { StaticAccessor.Configuration.Save(); } catch { }
         }

         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            string changeLocale = string.Empty;
            if (Environment.OSVersion.Version.Major < 6)
               changeLocale = Properties.Resources.N_ChangeLocaleXP;
            else
               changeLocale = Properties.Resources.N_ChangeLocaleVista;

            MessageBox.Show(Properties.Resources.N_LocaleWarning + "\n\n" + changeLocale,
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
         }));
      }

      void _mPlayer_OnDirect3dFailureWarning(object sender, EventArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            MessageBox.Show(string.Format(Properties.Resources.P_Direct3dFailureWarning, Properties.Resources.N_UseDirectX),
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
         }));
      }      

      void OkeDBAccessor_MediaClipAddedRemoved(object sender, EventArgs e)
      {
         mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.Filters.Clear();
         mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.SearchString = mediaSelectionPanel.pnlSearchMediaClip.searchMediaClip.SearchString;
         UpdateMediaClipSearchResults();
      }

      void OkeDBAccessor_MyPerformanceAddedRemoved(object sender, EventArgs e)
      {
         mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.Filters.Clear();
         mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.SearchString = mediaSelectionPanel.pnlSearchMyPerform.searchMyPerformance.SearchString;
         UpdateMyPerformanceSearchResults();
      }

      void OkeDBAccessor_KTVAddedRemoved(object sender, EventArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {

            mediaSelectionPanel.pnlSearchKTV.searchKTV.Filters.Clear();
            mediaSelectionPanel.pnlSearchKTV.OrderByDateAdded = true;
            mediaSelectionPanel.pnlSearchKTV.searchKTV.SearchString = mediaSelectionPanel.pnlSearchKTV.searchKTV.SearchString;

            mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.Filters.Clear();
            mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.SearchString = mediaSelectionPanel.pnlAdvSearchKTV.searchSinger.SearchString;
            UpdateKTVSearchResults();
         }));
      }

      void _playListManager_PlayListLoadHistoryChanged(object sender, EventArgs e)
      {
         playListPanel.mniLoadRecentPlayList.Items.Clear();
         foreach (KeyValuePair<string, DateTime> playlistLoaded in _playListManager.PlayListLoadHistory.PlayListLoaded.OrderByDescending(pair => pair.Value).Take(5))
         {
            RibbonMenuItem item = new RibbonMenuItem();
            item.Header = playlistLoaded.Key;
            playListPanel.mniLoadRecentPlayList.Items.Add(item);
            item.Click += new RoutedEventHandler(mniLoadPlayList_Click);
         }

         LoadRecentPlayLists();
      }

      void mniLoadPlayList_Click(object sender, RoutedEventArgs e)
      {
         string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(
            StaticAccessor.Configuration.IsAirRemoteClient ? "AirRemtoe" : "Data", "PlayList"));
         string file;
         if (sender is string)
         {
            file = System.IO.Path.Combine(path, System.IO.Path.GetFileName(sender.ToString()));
         }
         else
         {
            file = System.IO.Path.Combine(path, string.Format("{0}.pl", (sender is MenuItem) ? (sender as MenuItem).Header : sender.ToString()));
            playListPanel.LoadPlayList(file);
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.LoadSavedPlayList(System.IO.Path.GetFileName(file));
         }
      }

      #region System Settings
      private void ReadConfigs()
      {
         string configFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), System.IO.Path.Combine("data", "settings.xml"));// + OkeOke.SDK.Properties.Resources.N_ConfigFile
         try
         {
            if (!System.IO.File.Exists(configFile))
               throw (new Exception("Config Not Exist"));

            StaticAccessor.Configuration = Configuration.GetConfigs(configFile);
         }
         catch (Exception ex)
         {
            if (ex.Message != "Config Not Exist")
            {
               MessageBox.Show(Properties.Resources.E_GetConfigFailed);
            }
            StaticAccessor.Configuration = new Configuration();
            StaticAccessor.Configuration.LoadDefaultSetting();
            StaticAccessor.Configuration.FirewallToolExecuted = true;
            StaticAccessor.Configuration.Save();
            StaticAccessor.Configuration = Configuration.GetConfigs(configFile);

            //open port
            FirewallToolExecuter.ApplyDefault();
         }
      }
      #endregion System Settings

      public void cboUILanguages_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         try
         {
            CultureInfo selected_culture = (_userConfigPanel.cboUILanguages.SelectedItem as CultureInfoMap).Culture;
            if(sender != _userConfigPanel.cboUILanguages)
               selected_culture = ((sender as ComboBox).SelectedItem as CultureInfoMap).Culture;

            if (selected_culture == null)
            {
               _userConfigPanel.cboUILanguages.SelectedItem = e.RemovedItems[0];

               if (MessageBox.Show(Properties.Resources.N_HowToAddMoreLanguage, Properties.Resources.N_MoreLanguage, MessageBoxButton.YesNo, MessageBoxImage.Information)
                  == MessageBoxResult.Yes)
               {
                  OkeOke.Net.Utilities.AppStartHelper.OpenWebpage("http://okeoke.net/morelanguage.html");
               }
               return;
            }

            //if not current language
            //could check here whether the culture we want to change to is available in order to provide feedback / action
            if (Properties.Resources.Culture != null &&
                (!Properties.Resources.Culture.Equals(selected_culture) || OkeDBHelper.SingerTypesWithAll.Count == 0))
            {
               Debug.WriteLine(string.Format("Change Current Culture to [{0}]", selected_culture));

               //save language in settings
               //Properties.Settings.Default.CultureDefault = selected_culture;
               //Properties.Settings.Default.Save();

               //change resources to new culture
               CultureResources.ChangeCulture(selected_culture);

               if (StaticAccessor.Configuration.CultureInfo != selected_culture.Name)
               {
                  StaticAccessor.Configuration.CultureInfo = selected_culture.Name;
                  StaticAccessor.Configuration.Save();
               }
               //could apply a theme tied to this culture if desired

               foreach (CultureInfoMap info in CultureResources.SupportedCultures)
               {
                  if (info.Culture == null)
                  {
                     info.FullName = Properties.Resources.N_MoreLanguage;
                  }
               }

               OkeDBHelper.SingerTypesWithAll.Clear();
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_All, 0);
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_Male, 1);
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_Female, 2);
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_Group, 3);
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_Other, 4);
               OkeDBHelper.SingerTypesWithAll.Add(Properties.Resources.N_Unknown, 10);

               OkeDBHelper.SingerTypes.Clear();
               OkeDBHelper.SingerTypes.Add(Properties.Resources.N_Male, 1);
               OkeDBHelper.SingerTypes.Add(Properties.Resources.N_Female, 2);
               OkeDBHelper.SingerTypes.Add(Properties.Resources.N_Group, 3);
               OkeDBHelper.SingerTypes.Add(Properties.Resources.N_Other, 4);
               OkeDBHelper.SingerTypes.Add(Properties.Resources.N_Unknown, 10);

               OkeDBHelper.OnSingerTypesNameChanged(this, null);

               OkeDBHelper.TagTypes.Clear();
               OkeDBHelper.TagTypes.Add(Properties.Resources.N_KTV, (int)TagType.KTV);
               OkeDBHelper.TagTypes.Add(Properties.Resources.N_Singer, (int)TagType.Singer);
               OkeDBHelper.TagTypes.Add(Properties.Resources.N_MediaClip, (int)TagType.MediaClip);
               OkeDBHelper.TagTypes.Add(Properties.Resources.N_MyPerformance, (int)TagType.MyPerformance);

               OkeDBHelper.AllKTVType.ID = Guid.Empty;
               OkeDBHelper.AllKTVType.Name = Properties.Resources.N_All;
               OkeDBHelper.AllSingerType = new KeyValuePair<string, int>(Properties.Resources.N_All, 0);

               OkeDBHelper.AllLanguage.ID = Guid.Empty;
               OkeDBHelper.AllLanguage.TranslatedName = Properties.Resources.N_All;

               OkeDBHelper.RebuildAudioChannelMap(3,
                  Properties.Resources.N_AudioTrack,
                  Properties.Resources.N_LeftAudioChannel,
                  Properties.Resources.N_RightAudioChannel,
                  Properties.Resources.N_VoiceRemoval);

               try
               {
                  OkeDBHelper.RebuildKTVLanguageMap(selected_culture, StaticAccessor.OkeDBAccessor.Database);
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }

               #region update search option list
               #region singer type
               Search.Instance.KTVSearchOption.RefreshSingerTypes();

               Search.Instance.SingerSearchOption.RefreshSingerTypes(); 
               #endregion

               #region language
               Search.Instance.KTVSearchOption.RefreshLanguages();
               #endregion

               #endregion

               #region Ribbon control UI update
               AppCommands.About.LabelTitle = Properties.Resources.N_AboutOkeOkeNet;
               AppCommands.About.ToolTipTitle = Properties.Resources.N_AboutOkeOkeNet;

               AppCommands.AddKTV.LabelTitle = Properties.Resources.N_AddKTV;
               AppCommands.AddKTV.ToolTipTitle = Properties.Resources.N_AddKTV;
               AppCommands.AddKTV.ToolTipDescription = Properties.Resources.N_AddKTVDetail;

               AppCommands.AddMediaClip.LabelTitle = Properties.Resources.N_AddMediaClips;
               AppCommands.AddMediaClip.ToolTipTitle = Properties.Resources.N_AddMediaClips;
               AppCommands.AddMediaClip.ToolTipDescription = Properties.Resources.N_AddMediaClipsDetail;

               AppCommands.AddMediaToList.ToolTipTitle = Properties.Resources.N_AddMediaToPlayList;
               AppCommands.AddMediaToList.ToolTipDescription = Properties.Resources.N_AddMediaToPlayList;

               AppCommands.AddUser.ToolTipTitle = Properties.Resources.N_AddUser;
               AppCommands.AddUser.ToolTipDescription = Properties.Resources.N_AddUserDetail;

               AppCommands.AppClose.LabelTitle = Properties.Resources.N_Close;
               AppCommands.AppClose.ToolTipTitle = Properties.Resources.N_OkeOkeNet;
               AppCommands.AppClose.ToolTipDescription = Properties.Resources.N_MoreOptions;

               AppCommands.Close.LabelTitle = Properties.Resources.N_Close;
               AppCommands.Close.ToolTipTitle = Properties.Resources.N_CloseApplication;

               AppCommands.ConfigureApp.LabelTitle = Properties.Resources.N_ConfigAppSetting;
               AppCommands.ConfigureApp.ToolTipTitle = Properties.Resources.N_ConfigAppSetting;
               //AppCommands.ToolTipDescription = Properties.Resources.N_;

               //AppCommands.DeletePlayItem.LabelTitle = Properties.Resources.N_DeletePlayItem;
               AppCommands.DeletePlayItem.ToolTipTitle = Properties.Resources.N_Delete;
               AppCommands.DeletePlayItem.ToolTipDescription = Properties.Resources.N_DeletePlayItem;

               //AppCommands.DisableRecord.LabelTitle = Properties.Resources.N_;
               AppCommands.DisableRecord.ToolTipTitle = Properties.Resources.N_DisableRecord;
               AppCommands.DisableRecord.ToolTipDescription = Properties.Resources.N_DisableRecordDetail;

               //AppCommands.EditUser.LabelTitle = Properties.Resources.N_;
               AppCommands.EditUser.ToolTipTitle = Properties.Resources.N_EditUserInfo;
               AppCommands.EditUser.ToolTipDescription = Properties.Resources.N_EditUserInfo;

               //AppCommands.EnableRecord.LabelTitle = Properties.Resources.N_;
               AppCommands.EnableRecord.ToolTipTitle = Properties.Resources.N_EnableRecord;
               AppCommands.EnableRecord.ToolTipDescription = Properties.Resources.N_EnableRecordDetail;

               //AppCommands.EnableVirtualKeyboard.LabelTitle = Properties.Resources.N_;
               AppCommands.EnableVirtualKeyboard.ToolTipTitle = Properties.Resources.N_EnableVKbd;
               //AppCommands.EnableVirtualKeyboard.ToolTipDescription = Properties.Resources.N_EnableVKbd;

               AppCommands.ManageDatabase.LabelTitle = Properties.Resources.N_ManageDatabase;
               AppCommands.ManageDatabase.ToolTipTitle = Properties.Resources.N_ManageDatabase;
               AppCommands.ManageDatabase.ToolTipDescription = Properties.Resources.N_ManageDatabaseDetail;

               AppCommands.ManageUser.LabelTitle = Properties.Resources.N_ManageUser;
               AppCommands.ManageUser.ToolTipTitle = Properties.Resources.N_ManageUser;
               AppCommands.ManageUser.ToolTipDescription = Properties.Resources.N_ManageUserDetail;

               //AppCommands.MoveDown.LabelTitle = Properties.Resources.N_;
               AppCommands.MoveDown.ToolTipTitle = Properties.Resources.N_MoveDown;
               AppCommands.MoveDown.ToolTipDescription = Properties.Resources.N_MoveDownDetail;

               //AppCommands.MoveToTop.LabelTitle = Properties.Resources.N_;
               AppCommands.MoveToTop.ToolTipTitle = Properties.Resources.N_MoveToTop;
               AppCommands.MoveToTop.ToolTipDescription = Properties.Resources.N_MoveToTopDetail;

               //AppCommands.MoveUp.LabelTitle = Properties.Resources.N_;
               AppCommands.MoveUp.ToolTipTitle = Properties.Resources.N_MoveUp;
               AppCommands.MoveUp.ToolTipDescription = Properties.Resources.N_MoveUpDetail;

               //AppCommands.Pause.LabelTitle = Properties.Resources.N_;
               AppCommands.Pause.ToolTipTitle = Properties.Resources.N_Pause;
               AppCommands.Pause.ToolTipDescription = Properties.Resources.N_PauseDetail;

               //AppCommands.LabelTitle = Properties.Resources.N_;
               AppCommands.Play.ToolTipTitle = Properties.Resources.N_Play;
               AppCommands.Play.ToolTipDescription = Properties.Resources.N_PlayDetail;

               //AppCommands.LabelTitle = Properties.Resources.N_;
               AppCommands.Skip.ToolTipTitle = Properties.Resources.N_Skip;
               AppCommands.Skip.ToolTipDescription = Properties.Resources.N_SkipDetail;

               //AppCommands.SwitchAudio.LabelTitle = Properties.Resources.N_;
               AppCommands.SwitchAudio.ToolTipTitle = Properties.Resources.N_SwitchAudio;
               AppCommands.SwitchAudio.ToolTipDescription = Properties.Resources.N_SwitchAudioDetail;

               AppCommands.CheckUpgrade.LabelTitle = Properties.Resources.N_CheckUpgrade;
               AppCommands.CheckUpgrade.ToolTipTitle = Properties.Resources.N_CheckUpgrade;
               AppCommands.CheckUpgrade.ToolTipDescription = Properties.Resources.N_CheckUpgradeAvailability;

               AppCommands.Replay.ToolTipTitle = Properties.Resources.N_Replay;
               AppCommands.Replay.ToolTipDescription = Properties.Resources.N_ReplayCurrentItem;

               AppCommands.AdjustEqualizer.ToolTipTitle = Properties.Resources.N_AdjustEqualizerAndPitch;
               AppCommands.AdjustEqualizer.ToolTipDescription = Properties.Resources.N_AdjustEqualizerAndPitch;

               AppCommands.AdjustVolume.ToolTipTitle = Properties.Resources.N_AdjustVolume;
               AppCommands.AdjustVolume.ToolTipDescription = Properties.Resources.N_AdjustVolume;

               AppCommands.PlayListControl.ToolTipTitle = Properties.Resources.N_LoadPlayList;
               AppCommands.PlayListControl.ToolTipDescription = Properties.Resources.N_LoadPlayList;

               AppCommands.LockPlayList.ToolTipTitle = Properties.Resources.N_LockPlayList;
               AppCommands.LockPlayList.ToolTipDescription = Properties.Resources.N_LockPlayList;

               AppCommands.UnlockPlayList.ToolTipTitle = Properties.Resources.N_UnlockPlayList;
               AppCommands.UnlockPlayList.ToolTipDescription = Properties.Resources.N_UnlockPlayList;

               playListPanel.mniPlayListSaveAs.Header = Properties.Resources.N_SavePlayList;
               playListPanel.mniLoadRecentPlayList.Header = Properties.Resources.N_LoadRecentPlayList;

               ICommand command = this.Ribbon.ApplicationMenu.Command;
               this.Ribbon.ApplicationMenu.Command = null;
               this.Ribbon.ApplicationMenu.Command = command;

               foreach (object obj in this.Ribbon.QuickAccessToolBar.Items)
               {
                  if (obj is RibbonButton)
                  {
                     RibbonButton btn = obj as RibbonButton;
                     ICommand cmd = btn.Command;
                     btn.Command = null;
                     btn.Command = cmd;
                  }
               }

               foreach (object obj in this.Ribbon.ApplicationMenu.Items)
               {
                  if (obj is RibbonApplicationMenuItem)
                  {
                     RibbonApplicationMenuItem mni = obj as RibbonApplicationMenuItem;
                     ICommand cmd = mni.Command;
                     mni.Command = null;
                     mni.Command = cmd;
                  }
               }

               foreach (UIElement element in this.playListPanel.ribbonGroupPanel1.Children)
               {
                  if (element is RibbonButton)
                  {
                     RibbonButton btn = element as RibbonButton;
                     ICommand cmd = btn.Command;
                     btn.Command = null;
                     btn.Command = cmd;
                  }
               }

               foreach (UIElement element in this.playListPanel.ribbonGroupPanel2.Children)
               {
                  if (element is RibbonButton)
                  {
                     RibbonButton btn = element as RibbonButton;
                     ICommand cmd = btn.Command;
                     btn.Command = null;
                     btn.Command = cmd;
                  }
               }
               #endregion

               #region mac button tooltip
               btnEq.ToolTip = Properties.Resources.N_AdjustEqualizerAndPitch;
               btnPausePlay.ToolTip = Properties.Resources.N_PausePlayCurrent;
               btnPlayList.ToolTip = Properties.Resources.N_PlayList;
               if (StaticAccessor.IsRecorderEnabled)
                  btnRecord.ToolTip = Properties.Resources.N_DisableRecord;
               else
                  btnRecord.ToolTip = Properties.Resources.N_EnableRecord;
               btnReplay.ToolTip = Properties.Resources.N_ReplayCurrent;
               btnSkip.ToolTip = Properties.Resources.N_SkipCurrent;
               btnSwitchAudio.ToolTip = Properties.Resources.N_SwitchAudioDetail;
               btnVolume.ToolTip = Properties.Resources.N_AdjustVolume;
               #endregion

               StaticAccessor.OkeDBAccessor.TriggerTagChangedEvent();

               //update oker Guest with localized name, hack but easy to implement
               try
               {
                  Oker guest = StaticAccessor.OkeDBAccessor.Database.Oker.Single(oker => oker.ID == Guid.Empty);
                  if (guest != null && !string.Equals(guest.Name, Properties.Resources.N_Guest))
                  {
                     guest.Name = Properties.Resources.N_Guest;
                     StaticAccessor.OkeDBAccessor.Database.SubmitChanges();
                  }
               }
               catch { }

               //force to change back to simplified DB
               if (StaticAccessor.Configuration.MasterDatabaseLocation.Equals(@"data\MasterOkeDB_zh-hant.sdf", StringComparison.InvariantCultureIgnoreCase))
               {
                  StaticAccessor.Configuration.MasterDatabaseLocation = System.IO.Path.Combine("data", "masterokedb.sdf");
                  StaticAccessor.Configuration.Save();
                  StaticAccessor.OkeDBAccessor.ChangeMasterOkeDB(StaticAccessor.Configuration.MasterDatabasePath);
               }

               //if (selected_culture.Name.Equals("zh-hant", StringComparison.InvariantCultureIgnoreCase))
               //{
               //   if (File.Exists(@"data\MasterOkeDB_zh-hant.sdf"))
               //   {
               //      StaticAccessor.Configuration.MasterDatabaseLocation = @"data\MasterOkeDB_zh-hant.sdf";
               //      StaticAccessor.Configuration.Save();
               //      StaticAccessor.OkeDBAccessor.ChangeMasterOkeDB(StaticAccessor.Configuration.MasterDatabaseLocation);
               //   }
               //}
               //else if (StaticAccessor.Configuration.MasterDatabaseLocation.Equals(@"data\MasterOkeDB_zh-hant.sdf", StringComparison.InvariantCultureIgnoreCase))
               //{
               //   StaticAccessor.Configuration.MasterDatabaseLocation = System.IO.Path.Combine("data", "masterokedb.sdf");
               //   StaticAccessor.Configuration.Save();
               //   StaticAccessor.OkeDBAccessor.ChangeMasterOkeDB(StaticAccessor.Configuration.MasterDatabaseLocation);
               //}

               if (StaticAccessor.Configuration.CultureInfo.StartsWith("zh-", StringComparison.InvariantCultureIgnoreCase))
               {
                  mediaSelectionPanel.pnlSearchKTV.RefreshList(false);
                  mediaSelectionPanel.pnlAdvSearchKTV.RefreshSingerList(false);
                  mediaSelectionPanel.pnlSearchMediaClip.RefreshList(false);
                  mediaSelectionPanel.pnlSearchMyPerform.RefreshList(false);
               }

               //force databinding
               playListPanel.BindPlayList();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void Button_Click(object sender, RoutedEventArgs e)
      {
         KTV ktv = new KTV();
         ktv.Length = 100;
         ktv.Width = 200;
         ktv.Height = 200;
         ktv.Path = "d:\\001845.mpg";

         _mPlayer.Visible = true;
         _mPlayer.Play(ktv.Path);

         //OKDBManageForm frm = new OKDBManageForm(_okdb);
         //frm.Show();

      }

      #region Windows State Control
      private void Grid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         DragMove();

         if (e.ClickCount == 2)
         {
            if (this.WindowState == WindowState.Normal)
               this.WindowState = WindowState.Maximized;
            else
               this.WindowState = WindowState.Normal;
         }
      }

      void Minimize_Click(object sender, RoutedEventArgs e)
      {
         this.WindowState = WindowState.Minimized;
      }

      void Maximize_Click(object sender, RoutedEventArgs e)
      {
         //if (this.WindowState == WindowState.Normal)
         //    this.WindowState = WindowState.Maximized;
         //else
         //    this.WindowState = WindowState.Normal;
      }

      void Close_Click(object sender, RoutedEventArgs e)
      {
         Application.Current.Shutdown();
      }


      private void GlassWindow_StateChanged(object sender, EventArgs e)
      {
         if (this.WindowState == System.Windows.WindowState.Normal)
         {
            double windowWidth = double.IsNaN(this.Width) ? this.ActualWidth : this.Width;
            if (mediaSelectionColumn.ActualWidth > windowWidth + gridPlayList.MinWidth + 8)
               mediaSelectionColumn.Width = new GridLength(windowWidth - gridPlayList.MinWidth - 8);
         }
      }
      #endregion

      private void GlassWindow_Unloaded(object sender, RoutedEventArgs e)
      {
         if (VirtualKeyboard.CurrentKeyboard != null)
            VirtualKeyboard.CurrentKeyboard.Close();
      }

      private void OnConfigureApp(object sender, ExecutedRoutedEventArgs e)
      {
         //bool oldConfiguration.IntegratePlayerInMainUI = StaticAccessor.Configuration.IntegratePlayerInMainUI;
         //bool oldConfiguration.UseIntegratedPlayerToPreview = StaticAccessor.Configuration.UseIntegratedPlayerToPreview;

         //bool oldConfiguration.EnableHttpServer = StaticAccessor.Configuration.EnableHttpServer;
         //int oldConfiguration.HttpPort = StaticAccessor.Configuration.HttpPort;

         //bool oldConfiguration.IsPreferPerformance = StaticAccessor.Configuration.IsPreferPerformance;

         Configuration oldConfiguration = StaticAccessor.Configuration.Clone() as Configuration;
                  
         ConfigurationWindow cfgWindow = new ConfigurationWindow();
         // cfgWindow.Configuration = StaticAccessor.Configuration;
         cfgWindow.ShowDialog();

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
            else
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

         if(!oldConfiguration.DisableAirRemote && !StaticAccessor.Configuration.DisableAirRemote)
         {
            if(!string.Equals(oldConfiguration.AirRemoteHost, StaticAccessor.Configuration.AirRemoteHost) ||
               oldConfiguration.AirRemotePort != StaticAccessor.Configuration.AirRemotePort)
            {
                InitRemote();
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
            if (!string.Equals(oldConfiguration.StreamPlayHost, StaticAccessor.Configuration.StreamPlayHost, StringComparison.InvariantCultureIgnoreCase)||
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

         if (restartNeeded)
         {
            _restartPending = true;
            MessageBox.Show(Properties.Resources.N_AirRemoteModeChangeRestartWarning, 
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();            
         }
      }

      private void OnAddKTV(object sender, ExecutedRoutedEventArgs e)
      {
         AddKTVWindow addKTV = new AddKTVWindow(true);
         addKTV.Left = this.PointToScreen(new Point(0, 0)).X;
         addKTV.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
         addKTV.SetContext();
         addKTV.ShowDialog();

         if (addKTV.KTVTypeChanged)
            StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();

         if (addKTV.ItemsAdded)
         {
            DBManageWindow window = new DBManageWindow(StaticAccessor.OkeDBAccessor, addKTV.AddedKTVs);
            window.ShowDialog();

            StaticAccessor.OkeDBAccessor.TriggerKTVAddedRemovedEvent();
         }
         else if (addKTV.AddTried)
         {
            MessageBox.Show(Properties.Resources.N_NoKTVFoundDetails, Properties.Resources.N_NoKTVFound, MessageBoxButton.OK, MessageBoxImage.Information);
         }
      }

      private void OnAddMediaClip(object sender, ExecutedRoutedEventArgs e)
      {
         AddKTVWindow addMediaClip = new AddKTVWindow(false);
         addMediaClip.Left = this.PointToScreen(new Point(0, 0)).X;
         addMediaClip.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
         addMediaClip.SetContext();
         addMediaClip.ShowDialog();
         if (addMediaClip.ItemsAdded)
         {
            DBManageWindow window = new DBManageWindow(StaticAccessor.OkeDBAccessor, addMediaClip.AddedMediaClips);
            window.ShowDialog();

            StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
         }
         else if (addMediaClip.AddTried)
         {
            MessageBox.Show(Properties.Resources.N_NoMediaClipFoundDetails, Properties.Resources.N_NoMediaClipFound, MessageBoxButton.OK, MessageBoxImage.Information);
         }
      }

      private void OnManageDatabase(object sender, ExecutedRoutedEventArgs e)
      {
         try
         {
            DBManageWindow dbManage = new DBManageWindow(StaticAccessor.OkeDBAccessor);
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
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void OnManageUser(object sender, ExecutedRoutedEventArgs e)
      {
         throw new NotImplementedException();
      }

      private void OnAbout(object sender, ExecutedRoutedEventArgs e)
      {
         //test
#if DEBUG
         //Dictionary<KTV, ModifiedKTV> modifiedKTVs = new Dictionary<KTV, ModifiedKTV>();
         //Dictionary<Singer, ModifiedSinger> modifiedSingers = new Dictionary<Singer, ModifiedSinger>();

         //foreach (KTV k in StaticAccessor.OkeDBAccessor.Database.KTV.Take(20))
         //{
         //   ModifiedKTV item = new ModifiedKTV() { OldItem = k };
         //   item.NewItem = OkeDBHelper.CloneEntity(k) as KTV;
         //   item.NewItem.SongName += "test";

         //   item.NewItem.SongAcronym += "a";
         //   item.NewItem.AidAcc = 1;
         //   item.NewItem.AidOrg = 2;
         //   item.NewItem.AudioTrackNum = 3;
         //   item.NewItem.Height = 100;
         //   item.NewItem.Width = 100;
         //   item.NewItem.Type = StaticAccessor.OkeDBAccessor.Database.KTVType.First().ID;

         //   modifiedKTVs.Add(k, item);
         //}

         //foreach (Singer s in StaticAccessor.OkeDBAccessor.Database.Singer.Take(20))
         //{
         //   ModifiedSinger item = new ModifiedSinger() { OldItem = s };
         //   item.NewItem = OkeDBHelper.CloneEntity(s) as Singer;
         //   item.NewItem.Name += "test";
         //   item.NewItem.Alias += "c";
         //   item.NewItem.Acronym += "a";
         //   item.NewItem.Type = 3;

         //   modifiedSingers.Add(s, item);
         //}

         //DBPendingUpdatesWindow window = new DBPendingUpdatesWindow(modifiedKTVs, modifiedSingers);
         //window.ShowDialog();
#endif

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
         this.Close();
      }

      #region Auto update
      void _RunAutoUpdate()
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_RunAutoUpgrade, Properties.Resources.N_AutoUpgrade, MessageBoxButton.YesNo, MessageBoxImage.Question);
         if (result == MessageBoxResult.Yes)
         {
            this.Dispatcher.BeginInvoke(new Action(() =>
               {
                  try
                  {
                     Process.Start(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OkeOke.AutoUpdate.exe"));
                     Thread.Sleep(2000);
                     this.Close();
                  }
                  catch(Exception ex) 
                  {
                     LocalLog.WriteMessage(ex);
                  }
               }));
         }
      }

      void _bgwAutoUpdate_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
      {
         if ((bool)e.Result)
         {
            _RunAutoUpdate();
         }
      }

      void _bgwAutoUpdate_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
      {
         if (OkeOke.Net.Utilities.CheckUpgrade.UpgradeTried())
            e.Result = false;
         else
         {
            string error;
            e.Result = OkeOke.Net.Utilities.CheckUpgrade.IsUpgradeAvailable(out error);
         }
      }
      #endregion

      private void UpgradeDatabase()
      {
         if (File.Exists(StaticAccessor.Configuration.MyDatabasePath))
         {
            try
            {
               OkeDBHelper.AddNewColumns(StaticAccessor.Configuration.MyDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            try
            {
               OkeDBHelper.AddNewColumnFPS(StaticAccessor.Configuration.MyDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            try
            {
               OkeDBHelper.AddNewColumnMediaClipAudioTracks(StaticAccessor.Configuration.MyDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            //try
            //{
            //   OkeDBHelper.ModifyOnDeleteOption(StaticAccessor.Configuration.MyDatabaseLocation);
            //}
            //catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            //{
            //   if (sqlceEx != null && sqlceEx.HResult != -2147217858)
            //   {
            //      ExceptionHandler.HandleException(sqlceEx as Exception);
            //   }
            //}
            //catch (Exception ex)
            //{
            //   ExceptionHandler.HandleException(ex);
            //}
         }

         if (File.Exists(StaticAccessor.Configuration.MasterDatabasePath))
         {
            try
            {
               OkeDBHelper.AddNewColumns(StaticAccessor.Configuration.MasterDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            try
            {
               OkeDBHelper.AddNewColumnFPS(StaticAccessor.Configuration.MasterDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            try
            {
               OkeDBHelper.AddNewColumnMediaClipAudioTracks(StaticAccessor.Configuration.MasterDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217858)
               {
                  ExceptionHandler.HandleException(sqlceEx as Exception);
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

         }
      }

      private void PlayModeMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (sender is MenuItem)
         {
            MenuItem menu = sender as MenuItem;

            StaticAccessor.Configuration.PlayMode = (PlayMode)PlayModeConverter.Instance.ConvertBack(menu.Header, null, null, null);
            AirRemoteClientWrapper.SetPlayMode(StaticAccessor.Configuration.PlayMode);
         }
         else
            StaticAccessor.Configuration.PlayMode = (PlayMode)sender;

         if (StaticAccessor.Player != null)
            StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;
         StaticAccessor.Configuration.Save();

         modeSelection.IsMouseOverMe = false;

         Slider orgVolumeControl = (btnVolume.PART_PopupContentPresenter.Content as UIElement).FindUid("orgVolumeControl") as Slider;
         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
         {
            orgVolumeControl.Visibility = System.Windows.Visibility.Visible;
            orgVolumeControl.Value = StaticAccessor.Configuration.OriginalAudioVolume;
         }
         else
         {
            orgVolumeControl.Visibility = System.Windows.Visibility.Collapsed;
            orgVolumeControl.Value = 100;
         }

         //if(StaticAccessor.Configuration.PlayMode == PlayMode.RandomReplay)
         //{
         //    playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Collapsed;
         //}
         //else 

         if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
         {
            if (!StaticAccessor.Configuration.DefaultUnlockPlayListInNoneKaraokeMode)
            {
               playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Visible;
               _playListManager.IsPlayListLocked = true;
               playListPanel.LockUnlockControl.Command = AppCommands.UnlockPlayList;
            }
            else
            {
               playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Visible;
               _playListManager.IsPlayListLocked = false;
               playListPanel.LockUnlockControl.Command = AppCommands.LockPlayList;
            }
         }
         else
         {
            if (!StaticAccessor.Configuration.DefaultLockPlayListInKaraokeMode)
            {
               playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Visible;
               _playListManager.IsPlayListLocked = true;
               playListPanel.LockUnlockControl.Command = AppCommands.UnlockPlayList;
            }
            else
            {
               playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Visible;
               _playListManager.IsPlayListLocked = false;
               playListPanel.LockUnlockControl.Command = AppCommands.LockPlayList;
            }
         }
      }

      public void btnSkip_Click(object sender, RoutedEventArgs e)
      {
         //BackgroundWorker worker = new BackgroundWorker();
         //worker.DoWork += new DoWorkEventHandler(worker_DoWork);
         //worker.RunWorkerAsync();

         _playListManager.IncrementSkipCount();

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
         {
            //StaticAccessor.Recorder.Cancel();
            StaticAccessor.SaveMyPerformance();
         }
         else
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SkipCurrent, null);
         }
      }

      void worker_DoWork(object sender, DoWorkEventArgs e)
      {
         //this.Dispatcher.BeginInvoke(new Action(() =>
         //{
            playListPanel.OnSkip(this, null);
         //}));
      }

      public void btnReplay_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.ReplayCurrent, null);
         }
         else
         {
            playListPanel.OnReplay(this, null);
         }
      }

      public void btnPausePlay_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient || 
            StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
               AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.PausePlayCurrent, null);
            else
            {
               StreamPlayClientWrapper.PausePlayAsync(!StaticAccessor.IsRemotePlayerPaused);
               StaticAccessor.IsRemotePlayerPaused = !StaticAccessor.IsRemotePlayerPaused;
            }

            ImageSourceConverter imgs = new ImageSourceConverter();
            if (StaticAccessor.IsRemotePlayerPaused)
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
            }
            else
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
            }
         }
         else
         {
            if (_mPlayer.Status == PlayerStatus.Paused)
               playListPanel.OnPlay(this, null);
            else
               playListPanel.OnPause(this, null);
         }
      }

      public void btnSwitchAudio_Click(object sender, RoutedEventArgs e)
      {
         playListPanel.OnSwitchAudio(this, null);
         UpdatebtnSwitchAudioPopupContent();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SwitchAudio, StaticAccessor.PlayListManager.CurrentItem.Clone() as PlayItem);
         }
      }

      private void UpdatebtnSwitchAudioPopupContent()
      {
         //update dropdownmenu checkboxes
         StackPanel panel = btnSwitchAudio.PopupContent as StackPanel;
         foreach (object o in panel.Children)
         {
            MenuItem item = o as MenuItem;
            if (item == null)
               continue;

            int index;
            if (!int.TryParse(item.Tag.ToString(), out index))
            {
               item.IsChecked = _playListManager.CurrentItem.VoiceRemoval;
               continue;//vocalremoval
            }

            if (index < 0)
            {
               if (_playListManager.CurrentItem.SelectedAudioChannel == null)
               {
                  item.IsChecked = true;
               }
               else
               {
                  if ((int)_playListManager.CurrentItem.SelectedAudioChannel.Value == index)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     item.IsChecked = false;
                  }
               }
            }
            else
            {
               if (_playListManager.CurrentItem.SelectedAudioTrack == null)
               {
                  item.IsChecked = true;
               }
               else
               {
                  if ((int)_playListManager.CurrentItem.SelectedAudioTrack.Value == index)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     item.IsChecked = false;
                  }
               }
            }
         }
      }

      private void btnRecord_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(StaticAccessor.IsRecorderEnabled? ShortcutAction.DisableRecorder : ShortcutAction.EnableRecorder, null);
         }

         ImageSourceConverter imgs = new ImageSourceConverter();

         if (StaticAccessor.IsRecorderEnabled)
         {
            StaticAccessor.SaveMyPerformance();

            StaticAccessor.IsRecorderEnabled = false;
            btnRecord.ToolTip = Properties.Resources.N_EnableRecord;

            (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/record.png"));
         }
         else
         {
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.RecordedKTVFolder))
            {
               MessageBox.Show(Properties.Resources.N_NoRecordedKTVFolderConfigured, Properties.Resources.N_ConfigurationError, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            StaticAccessor.IsRecorderEnabled = true;
            btnRecord.ToolTip = Properties.Resources.N_DisableRecord;

            (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/norecord.png"));

            if (!StaticAccessor.Configuration.IsRecordingFuncDetailWarned &&
               sender != null) //ignore msgbx if the command is from airremote
            {
               bool dontAskAgain;
               MessageBoxEx.Show(string.Format(Properties.Resources.N_RecordingFuncDetail,
                     System.IO.Path.GetFullPath(StaticAccessor.Configuration.RecordedKTVFolder)),
                  Properties.Resources.N_RecordingEnabled,
                  MessageBoxButton.OK, out dontAskAgain);
               if (dontAskAgain)
               {
                  StaticAccessor.Configuration.IsRecordingFuncDetailWarned = true;
                  StaticAccessor.Configuration.Save();
               }
            }
         }
      }

      private void _UpdatePlayerControl()
      {
         Dispatcher.BeginInvoke(new Action(() =>
        {
           btnSkip.IsEnabled = (_playListManager.CurrentItem != null);
           btnReplay.IsEnabled = (_playListManager.CurrentItem != null);
           if (_mPlayer != null)
           {
              btnPausePlay.IsEnabled = (_mPlayer.Status == PlayerStatus.Running || _mPlayer.Status == PlayerStatus.Paused);
              btnSwitchAudio.IsEnabled = _mPlayer.Status == PlayerStatus.Running;
           }
           else
           {
              btnPausePlay.IsEnabled = false;
              btnSwitchAudio.IsEnabled = false;
           }          

           //mniPlayListSaveAs.IsEnabled = (_playListManager.PlayList.Count != 0);

           StackPanel menuPanel = btnSwitchAudio.PopupContent as StackPanel;
           menuPanel.Children.Clear();
           if (_playListManager.CurrentItem != null)
           {
              MenuItem item;
              RibbonSeparator separator;

              item = new MenuItem();
              item.Header = Properties.Resources.N_VoiceRemoval;
              item.Tag = "VoiceRemoval";
              item.IsCheckable = true;
              item.Click += new RoutedEventHandler(audioControlItem_Click);
              item.IsChecked = _playListManager.CurrentItem.VoiceRemoval;
              if (_mPlayer != null)
                 _mPlayer.VoiceRemoval = _playListManager.CurrentItem.VoiceRemoval;
              menuPanel.Children.Add(item);

              separator = new RibbonSeparator();
              menuPanel.Children.Add(separator);

              item = new MenuItem();
              item.Header = Properties.Resources.N_LeftAudioChannel;
              item.Tag = (int)OkeOke.ZMPlayer.AudioChannel.Left;
              item.IsCheckable = true;
              item.Click += new RoutedEventHandler(audioControlItem_Click);
              if (_playListManager.CurrentItem.SelectedAudioTrack != null ||
                  (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                  _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left))
                 item.IsChecked = true;
              else if (_playListManager.CurrentItem.MediaClip != null)
                 item.IsChecked = true;
              menuPanel.Children.Add(item);

              if (!_playListManager.CurrentItem.OnlyOneChannel)
              {
                 item = new MenuItem();
                 item.Header = Properties.Resources.N_RightAudioChannel;
                 item.Tag = (int)OkeOke.ZMPlayer.AudioChannel.Right;
                 item.IsCheckable = true;
                 item.Click += new RoutedEventHandler(audioControlItem_Click);
                 if (_playListManager.CurrentItem.SelectedAudioTrack != null ||
                     (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                     _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Right))
                    item.IsChecked = true;
                 else if (_playListManager.CurrentItem.MediaClip != null)
                    item.IsChecked = true;
                 menuPanel.Children.Add(item);
              }

              separator = new RibbonSeparator();
              menuPanel.Children.Add(separator);

              if (_playListManager.CurrentItem.AudioTracks != null &&
                  _playListManager.CurrentItem.AudioTracks.Count > 1)
              {
                 foreach (int id in _playListManager.CurrentItem.AudioTracks)
                 {
                    item = new MenuItem();
                    item.Header = string.Format("{0} {1}", Properties.Resources.N_AudioTrack, id);
                    item.Tag = id;
                    item.IsCheckable = true;
                    item.Click += new RoutedEventHandler(audioControlItem_Click);
                    menuPanel.Children.Add(item);

                    if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                        _playListManager.CurrentItem.SelectedAudioTrack.Value == id)
                       item.IsChecked = true;
                    else if (_playListManager.CurrentItem.MediaClip != null &&
                       _playListManager.CurrentItem.AudioTracks.IndexOf(id) == 0)
                       item.IsChecked = true;
                 }
              }
           }
        }));
      }

      void audioControlItem_Click(object sender, RoutedEventArgs e)
      {
         MenuItem item = sender as MenuItem;
         if (item == null)
            return;

         if (item.Tag is string)
         {
            if (string.Equals(item.Tag.ToString(), "VoiceRemoval", StringComparison.InvariantCultureIgnoreCase))
            {
               _playListManager.CurrentItem.VoiceRemoval = item.IsChecked;
            }
         }
         else
         {
            switch ((int)item.Tag)
            {
               case (int)OkeOke.ZMPlayer.AudioChannel.Left:
                  if (item.IsChecked)
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  else
                  {
                     if (_playListManager.CurrentItem.KTV != null &&
                         _playListManager.CurrentItem.MyPerformance == null &&
                          _playListManager.CurrentItem.KTV.AudioTrackNum == -1)
                     {
                        item.IsChecked = true;
                     }
                     else
                     {
                        _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Right;
                        foreach (object o in (item.Parent as StackPanel).Children)
                        {
                           if (!(o is MenuItem) || (o as MenuItem) == item)
                              continue;

                           int index;
                           if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                              continue;//vocalremoval

                           if ((int)((o as MenuItem).Tag) == (int)OkeOke.ZMPlayer.AudioChannel.Right)
                              (o as MenuItem).IsChecked = true;
                        }
                     }
                  }
                  break;
               case (int)OkeOke.ZMPlayer.AudioChannel.Right:
                  if (item.IsChecked)
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  else
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Left;
                     foreach (object o in (item.Parent as StackPanel).Children)
                     {
                        if (!(o is MenuItem) || (o as MenuItem) == item)
                           continue;

                        int index;
                        if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                           continue;//vocalremoval

                        if ((int)((o as MenuItem).Tag) == (int)OkeOke.ZMPlayer.AudioChannel.Left)
                           (o as MenuItem).IsChecked = true;
                     }
                  }
                  break;
               default:
                  if (!item.IsChecked)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     foreach (object o in (item.Parent as StackPanel).Children)
                     {
                        if (!(o is MenuItem) || (o as MenuItem) == item)
                           continue;

                        int index;
                        if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                           continue;//vocalremoval

                        if (o is MenuItem && index >= 0)
                        {
                           (o as MenuItem).IsChecked = false;
                        }
                        else if (o is MenuItem && index < 0)
                        {
                           (o as MenuItem).IsChecked = true;
                        }
                     }
                     _playListManager.CurrentItem.SelectedAudioTrack = (int)item.Tag;
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  break;
            }
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SwitchAudio, _playListManager.CurrentItem);
         }
         else if (StaticAccessor.Configuration.UseStreamPlayServer)
         {
            StaticAccessor.PlayListManager.PlayCurrent(StaticAccessor.RemotePlayerPosition, false);
         }
         else
         {
            SwitchToSelectedAudio();
         }
      }

      private void SwitchToSelectedAudio()
      {
         _mPlayer.SwitchAudio(_playListManager.CurrentItem.SelectedAudioChannel, _playListManager.CurrentItem.SelectedAudioTrack, _playListManager.CurrentItem.VoiceRemoval);

         string msg = string.Empty;
         bool audioSelectionMatch = false;

         if (_playListManager.CurrentItem.KTV != null && _playListManager.CurrentItem.MyPerformance == null)
         {
            if (_playListManager.CurrentItem.KTV.AidAcc != null &&
                _playListManager.CurrentItem.KTV.AidOrg != null)
            {
               bool switchToOrg = false;
               if (_playListManager.CurrentItem.KTV.AidAcc.Value >= 0)
               {
                  if (_playListManager.CurrentItem.SelectedAudioChannel == null)
                  {
                     audioSelectionMatch = true;
                     if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                         _playListManager.CurrentItem.KTV.AidOrg.Value == _playListManager.CurrentItem.SelectedAudioTrack)
                     {
                        switchToOrg = true;
                     }
                     else
                     {
                        switchToOrg = false;
                     }
                  }
               }
               else if(_playListManager.CurrentItem.SelectedAudioTrack == null)
               {
                  if (_playListManager.CurrentItem.KTV.AidAcc == -3)
                  {
                     if (_playListManager.CurrentItem.SelectedAudioChannel == null)
                     {
                        audioSelectionMatch = true;

                        if (_playListManager.CurrentItem.VoiceRemoval)
                        {
                           switchToOrg = false;
                        }
                        else
                        {
                           switchToOrg = true;
                        }
                     }
                  }
                  else
                  {
                     if (!_playListManager.CurrentItem.VoiceRemoval)
                     {
                        audioSelectionMatch = true;
                        if (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                            _playListManager.CurrentItem.KTV.AidAcc.Value == (int)_playListManager.CurrentItem.SelectedAudioChannel.Value)
                        {
                           switchToOrg = false;
                        }
                        else
                        {
                           switchToOrg = true;
                        }
                     }
                  }
               }

               if (switchToOrg)
                  msg = Properties.Resources.N_OriginalAudio;
               else if(!StaticAccessor.Configuration.DisableSmoothAudioSwitch)
               {
                  msg = Properties.Resources.N_AccompanimentAudio;
                  if (StaticAccessor.Configuration.OriginalAudioVolume >= 1 &&
                     StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke &&
                     !StaticAccessor.Configuration.UseStreamPlayServer)
                  {
                     msg += string.Format("({0:##}%{1})",
                        StaticAccessor.Configuration.OriginalAudioVolume,
                        Properties.Resources.N_OriginalAudio);
                  }
               }

               if (StaticAccessor.Player != null)
                  StaticAccessor.Player.IsPlayingOriginal = switchToOrg;
               StaticAccessor.AudioSelection.IsPlayingOriginal = switchToOrg;
            }
         }
         
         if(!audioSelectionMatch)
         {
            msg = string.Empty;

            if (_playListManager.CurrentItem.SelectedAudioTrack != null)
               msg += string.Format("{0}{1}", Properties.Resources.N_AudioTrack, _playListManager.CurrentItem.SelectedAudioTrack.Value);

            if (_playListManager.CurrentItem.SelectedAudioChannel != null)
               msg += string.Format(" {0}", _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left ?
                  Properties.Resources.N_LeftAudioChannel : Properties.Resources.N_RightAudioChannel);

            if (_playListManager.CurrentItem.VoiceRemoval)
               msg += Properties.Resources.N_VoiceRemoval;
         }

         StaticAccessor.ShowMessageInPlayer(msg);
      }
      
      private void SoundEffectButton_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               AirRemoteClientWrapper.ApplySoundEffectAsync((sender is Button) ? (sender as Button).Tag.ToString() : sender.ToString());
            }
            else
            {
               string fileName = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                  System.IO.Path.Combine("soundeffects", string.Format(@"{0}.mp3", (sender is Button) ? (sender as Button).Tag.ToString() : sender.ToString())));

               if (File.Exists(fileName))
               {
                  Thread t = new Thread(() => _PlaySoundEffect(fileName));
                  t.Start();
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private void _PlaySoundEffect(string fileName)
      {
         MediaPlayer player = new MediaPlayer();
         player.Open(new Uri(fileName));
         player.Volume = Convert.ToDouble(StaticAccessor.Configuration.SoundEffectVolume) / 100;
         player.Play();
         try
         {
            System.Threading.Thread.Sleep(500);
            Console.WriteLine(Convert.ToInt32(player.NaturalDuration.TimeSpan.TotalMilliseconds).ToString());
            System.Threading.Thread.Sleep(Convert.ToInt32(player.NaturalDuration.TimeSpan.TotalMilliseconds));
         }
         catch { }
      }

      #region sound effect volume
      
      //private void volumeControlSoundEffects_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      //{
      //   Slider volumeControlSoundEffect = sender as Slider;
      //   if (Math.Abs(volumeControlSoundEffect.Value - StaticAccessor.Configuration.SoundEffectVolume) > 1e-3)
      //   {
      //      StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(volumeControlSoundEffect.Value);
      //      StaticAccessor.Configuration.Save();
      //   }
      //}

      private void volumeControlSoundEffects_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(volumeControlSoundEffectsSlider.Value);
         StaticAccessor.Configuration.Save();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetSoundEffectVolumeAsync(StaticAccessor.Configuration.SoundEffectVolume);
         }

         volumeControlSoundEffectsSlider.Tag = false;
      }

      private void volumeControlSoundEffects_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         volumeControlSoundEffectsSlider.Tag = true;
      }

      private void volumeControlSoundEffects_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (volumeControlSoundEffectsSlider.IsEnabled && volumeControlSoundEffectsSlider.Maximum > 0)
         {
            Point point = e.GetPosition(volumeControlSoundEffectsSlider);
            if (point.X > 0 && point.X < volumeControlSoundEffectsSlider.ActualWidth)
            {
               double position = volumeControlSoundEffectsSlider.Maximum * point.X / volumeControlSoundEffectsSlider.ActualWidth;

               StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(position);
               StaticAccessor.Configuration.Save();

               if (StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  AirRemoteClientWrapper.SetSoundEffectVolumeAsync(StaticAccessor.Configuration.SoundEffectVolume);
               }
            }
            //e.Handled = true;
         }
      }

      #endregion  

      #region volumeControl slider
      private void volumeControl_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }

         Slider volumeControl = sender as Slider;
         StaticAccessor.SetPlayerVolume(volumeControl.Value);
         //if (Math.Abs(volumeControl.Value - _mPlayer.Volume) > 1e-3)
         //{
         //   _mPlayer.SetVolume(volumeControl.Value);
         //}
      }

      private void volumeControlSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }

         StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(volumeControlSlider.Value);

         StaticAccessor.SetPlayerVolume((sender as Slider).Value);

         if (sender != volumeControlSlider)
         {
            volumeControlSlider.Value = (sender as Slider).Value;
         }

         volumeControlSlider.Tag = false;
      }

      private void volumeControlSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         volumeControlSlider.Tag = true;
      }

      private void volumeControlSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (volumeControlSlider.IsEnabled && volumeControlSlider.Maximum > 0)
         {
            Point point = e.GetPosition(volumeControlSlider);
            if (point.X > 0 && point.X < volumeControlSlider.ActualWidth)
            {
               double position = volumeControlSlider.Maximum * point.X / volumeControlSlider.ActualWidth;
               
               if (StaticAccessor.IsPlayerMuted)
               {
                  ImageSourceConverter imgs = new ImageSourceConverter();

                  StaticAccessor.MutePlayer(false);

                  StaticAccessor.IsPlayerMuted = false;

                  (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                     "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
               }

               StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(volumeControlSlider.Value);
               StaticAccessor.SetPlayerVolume(volumeControlSlider.Value);
            }
         }
      }
      #endregion

      #region orgVolumeControl slider
      private void orgVolumeControl_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }

         Slider orgVolumeControl = sender as Slider;

         StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControl.Value;

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControl.Value);
         }
         else if (!StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            {
               if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControl.Value) > 1e-3)
               {
                  _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
                  StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControl.Value;
                  StaticAccessor.Configuration.Save();
               }
            }
            else
            {
               if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControl.Value) > 1e-3)
               {
                  _mPlayer.OriginalAudioVolume = 100 - orgVolumeControl.Value;
               }
            }
         }
      }

      private void orgVolumeControlSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControlSlider.Value);
         }
         else if(!StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            {
               _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
            }
            else
            {
               _mPlayer.OriginalAudioVolume = 100 - orgVolumeControlSlider.Value;
            }
         }
         
         StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
         StaticAccessor.Configuration.Save();

         orgVolumeControlSlider.Tag = false;
      }

      private void orgVolumeControlSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         orgVolumeControlSlider.Tag = true;
      }

      private void orgVolumeControlSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (orgVolumeControlSlider.IsEnabled && orgVolumeControlSlider.Maximum > 0)
         {
            Point point = e.GetPosition(orgVolumeControlSlider);
            if (point.X > 0 && point.X < orgVolumeControlSlider.ActualWidth)
            {
               double position = orgVolumeControlSlider.Maximum * point.X / orgVolumeControlSlider.ActualWidth;
               
               if (StaticAccessor.IsPlayerMuted)
               {
                  ImageSourceConverter imgs = new ImageSourceConverter();

                  StaticAccessor.MutePlayer(false);

                  StaticAccessor.IsPlayerMuted = false;

                  (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                     "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
               }

               StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
               if (StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControlSlider.Value);
               }
               else if(!StaticAccessor.Configuration.UseStreamPlayServer)
               {
                  if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
                  {
                     if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControlSlider.Value) > 1e-3)
                     {
                        _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
                        StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
                        StaticAccessor.Configuration.Save();
                     }
                  }
                  else
                  {
                     if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControlSlider.Value) > 1e-3)
                     {
                        _mPlayer.OriginalAudioVolume = 100 - orgVolumeControlSlider.Value;
                     }
                  }
               }
            }
         }
      }
      #endregion

      private void AdjustAudioFilterControl_AudioSettingChanged(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            return;
         }
         else if (sender == null || (sender as AdjustAudioFilterControl).SettingChanged)
         {
            _playListManager.ItemWithEqualizerSetting = _playListManager.CurrentItem;
            _mPlayer.AudioFilters.Enable51Audio = StaticAccessor.Configuration.SelectedAudioFilterSetting.Enable51Audio;
            _mPlayer.AudioFilters.Equalizer = StaticAccessor.Configuration.SelectedAudioFilterSetting.GetEqualizerSetting();
            _mPlayer.AudioFilters.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;

            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.ReplayAsync(_mPlayer.AudioFilters, null);
            }
            else
            {
               if (_mPlayer.Status == PlayerStatus.Paused || _mPlayer.Status == PlayerStatus.Running)
                  _mPlayer.Replay(true);
               else
                  _mPlayer.RebuildPlayerArguments();
            }
         }
      }

      #region play list
      private void mniPlayListSaveAs_Click(object sender, RoutedEventArgs e)
      {
         string fileName = null;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(
            StaticAccessor.Configuration.IsAirRemoteClient ? "AirRemote" : "Data", "PlayList"));

         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         if (!(sender is string))
         {
            System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
            dlg.Title = Properties.Resources.N_SavePlayList;
            dlg.DefaultExt = "pl";
            dlg.Filter = "Play List (*.pl)|*.pl";
            dlg.OverwritePrompt = false;

            dlg.InitialDirectory = initPath;

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
               if (!string.IsNullOrEmpty(dlg.FileName))
               {
                  fileName = dlg.FileName;
                  if (File.Exists(dlg.FileName))
                  {
                     MessageBoxResult result = MessageBox.Show(string.Format(Properties.Resources.P_FileExistWarning, dlg.FileName),
                        Properties.Resources.N_ConfirmSaveAs, MessageBoxButton.YesNo, MessageBoxImage.Question);

                     if (result == MessageBoxResult.No)
                        return;
                  }
               }
            }
         }
         else
         {
            fileName = System.IO.Path.Combine(initPath, System.IO.Path.GetFileName(sender.ToString()));
         }

         if (string.IsNullOrEmpty(fileName))
            return;

         try
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               AirRemoteClientWrapper.SaveCurrentPlayListAsync(System.IO.Path.GetFileName(fileName));
            }

            _playListManager.SaveCurrentListTo(fileName);

            LoadRecentPlayLists();
         }
         catch (Exception ex)
         {
            if (!(sender is string))
               MessageBox.Show(string.Format(Properties.Resources.E_SavePlayListFailed, ex.Message),
                           Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);
         }
      }

      private void OnLoadPlayList(object sender, ExecutedRoutedEventArgs e)
      {
         System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
         dlg.Title = Properties.Resources.N_LoadPlayList;
         dlg.DefaultExt = "pl";
         dlg.Filter = "Play List (*.pl)|*.pl";
         dlg.Multiselect = false;
         dlg.CheckFileExists = false;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         dlg.InitialDirectory = initPath;

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            LoadPlayList(dlg.FileName);
         }
      }

      public void LoadPlayList(string fileName)
      {
         try
         {
            int current;
            _playListManager.LoadPlayList(fileName, out current);

            if (_playListManager.PlayList.Count > 0 &&
               current >= 0 && current < _playListManager.PlayList.Count)
            {
               _playListManager.Current = current;
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.E_LoadPlayListFailed, ex.Message),
                        Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);

            _playListManager.PlayListLoadHistory.PlayListLoaded.Remove(System.IO.Path.GetFileNameWithoutExtension(fileName));
            _playListManager.SavePlayListLoadHistory();
         }
      }

      public void LoadRecentPlayLists()
      {
         StackPanel recentPlayListPanel = (btnPlayList.PopupContent as StackPanel).Children[0] as StackPanel;
         recentPlayListPanel.Children.Clear();
         foreach (KeyValuePair<string, DateTime> playlistLoaded in _playListManager.PlayListLoadHistory.PlayListLoaded.OrderByDescending(pair => pair.Value).Take(5))
         {
            if (string.Equals(playlistLoaded.Key, "LastPlayList", StringComparison.InvariantCultureIgnoreCase))
               continue;

            MenuItem item = new MenuItem();
            item.Header = playlistLoaded.Key;
            recentPlayListPanel.Children.Add(item);
            item.Click += new RoutedEventHandler(mniLoadPlayList_Click);
         }
      }

      private void btnPlayList_Click(object sender, RoutedEventArgs e)
      {
         System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
         dlg.Title = Properties.Resources.N_LoadPlayList;
         dlg.DefaultExt = "pl";
         dlg.Filter = "Play List (*.pl)|*.pl";
         dlg.Multiselect = false;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         dlg.InitialDirectory = initPath;

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            LoadPlayList(dlg.FileName);
         }
      }
      #endregion

      public void btnVolume_Click(object sender, RoutedEventArgs e)
      {
         ImageSourceConverter imgs = new ImageSourceConverter();

         if (StaticAccessor.IsPlayerMuted)
         {
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }
         else
         {
            StaticAccessor.MutePlayer(true);

            StaticAccessor.IsPlayerMuted = true;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/nosound.png"));
         }
      }

      void _mPlayer_OnCurrentReplayPositionChanged(object sender, EventArgs e)
      {
         Dispatcher.BeginInvoke(new Action(() =>
         {
            if (!(bool)playerProgressSlider.Tag)
               playerProgressSlider.Value = _mPlayer.CurrentReplayPosition;
         }));
      }

      private void playerProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         StaticAccessor.SeekPlayer(playerProgressSlider.Value);
         playerProgressSlider.Tag = false;
      }

      private void playerProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         playerProgressSlider.Tag = true;
      }

      private void playerProgressSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (playerProgressSlider.IsEnabled && playerProgressSlider.Maximum > 0)
         {
            Point point = e.GetPosition(playerProgressSlider);
            if (point.X > 0 && point.X < playerProgressSlider.ActualWidth)
            {
               double position = playerProgressSlider.Maximum * point.X / playerProgressSlider.ActualWidth;

               StaticAccessor.SeekPlayer(position);
            }
            //e.Handled = true;
         }
      }

      #region initialize volume
      private void volumeControlSlider_Loaded(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            (sender as Slider).Value = StaticAccessor.Configuration.SoundVolume;
         }
         else
         {
            if (_mPlayer != null)
               (sender as Slider).Value = _mPlayer.Volume;
         }

         volumeControlSlider = sender as Slider;
      }

      private void orgVolumeControlSlider_Loaded(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            (sender as Slider).Value = StaticAccessor.Configuration.OriginalAudioVolume;

         orgVolumeControlSlider = sender as Slider;
      }

      private void volumeControlSoundEffectSlider_Loaded(object sender, RoutedEventArgs e)
      {
         (sender as Slider).Value = StaticAccessor.Configuration.SoundEffectVolume;
         volumeControlSoundEffectsSlider = sender as Slider;
      }
      #endregion

      void _mPlayer_OnMuteOnChanged(object sender, EventArgs e)
      {
         ImageSourceConverter imgs = new ImageSourceConverter();
         if (_mPlayer.MuteOn)
         {
            StaticAccessor.IsPlayerMuted = true;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/nosound.png"));
         }
         else
         {
            StaticAccessor.IsPlayerMuted = false;

            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
         }
      }

      Storyboard _sbNotification = new Storyboard();
      private void GlassWindow_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         if (e.NewSize.Width < this.MinWidth)
            this.Width = this.MinWidth;

         if (e.NewSize.Height < this.MinHeight)
            this.Height = this.MinHeight;

         if (this.WindowState == System.Windows.WindowState.Normal)
         {
            double windowWidth = double.IsNaN(this.Width) ? this.ActualWidth : this.Width;
            if (mediaSelectionColumn.ActualWidth > windowWidth + gridPlayList.MinWidth + 8 &&
               windowWidth - gridPlayList.MinWidth - 8 > 0)
               mediaSelectionColumn.Width = new GridLength(windowWidth - gridPlayList.MinWidth - 8);
         }

         mediaSelectionColumn.MaxWidth = e.NewSize.Width - 30 -
             (StaticAccessor.Configuration.IntegratePlayerInMainUI || StaticAccessor.Configuration.UseIntegratedPlayerToPreview ? 145 : 50);

         if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
            StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
         {
            //gridPlayList.Height = grid1.ActualHeight;
            //playListPanel.MaxHeight = e.NewSize.Height - 145 - _mplayerPlacementTarget.MinHeight;

            //borderPlayList.MaxHeight = gridPlayList.ActualHeight - _mplayerPlacementTarget.MinHeight;
            if (grid1.ActualHeight - playListRow.ActualHeight - 6 < playerRow.ActualHeight &&
               grid1.ActualHeight - playListRow.ActualHeight - 6 >= 0)
               playerRow.Height = new GridLength(grid1.ActualHeight - playListRow.ActualHeight - 6);

            playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;
            playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
         }
                  
         ShowNotification(e.NewSize.Width);
      }

      private void ShowNotification(double windowWidth)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         double width = (windowWidth - pnlButtons.ActualWidth) / 2 - 10;

         txtNotification.Text = _playListManager.GetQueueHint();

         pnlNotification.Visibility = (width < 100) ? Visibility.Collapsed : Visibility.Visible;
         if (width > 0)
            pnlNotification.Width = width;

         if (string.IsNullOrEmpty(txtNotification.Text))
            pnlNotification.Visibility = System.Windows.Visibility.Collapsed;

         if (pnlNotification.Visibility == System.Windows.Visibility.Visible && 
            !string.IsNullOrEmpty(txtNotification.Text))
         {
            FormattedText formattedText = new FormattedText(
                txtNotification.Text, 
                CultureInfo.GetCultureInfo("en-us"),
                FlowDirection.LeftToRight,
                new Typeface(txtNotification.FontFamily.ToString()),
                 txtNotification.FontSize,
                Brushes.Black 
                );
            double txtWidth = formattedText.WidthIncludingTrailingWhitespace;
            txtNotification.Width = txtWidth + 10;

            _sbNotification.Stop();
            Duration durX = new Duration(TimeSpan.FromSeconds(5 * ((10 + width + txtWidth) / 400)));

            DoubleAnimation daX = new DoubleAnimation(width, -10 - txtWidth, durX);
            daX.RepeatBehavior = RepeatBehavior.Forever;

            daX.SetValue(Storyboard.TargetNameProperty, "txtNotification");
            daX.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Canvas.LeftProperty));
            _sbNotification.Children.Add(daX);
            _sbNotification.Begin(txtNotification);
         }
      }

      private void playListSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         if (grid1.ActualWidth > this.ActualWidth)
         {
           // e.can.Canceled = true;
            mediaSelectionColumn.Width = new GridLength(this.ActualWidth - 65);
         }
      }

      private void playerSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
      }

      private void BuildWinFormMPlayer(bool isPreviewPlayer)
      {
         try
         {
            WinFormMPlayer player = new WinFormMPlayer(StaticAccessor.Configuration.SelectedPlayer, AppDomain.CurrentDomain.BaseDirectory);
            player.IsPreviewPlayer = isPreviewPlayer;

            if (isPreviewPlayer)
            {
               player.IsIntegrated = true;
               player.ShowInTaskbar = false;
               StaticAccessor.PreviewPlayer = player;
               StaticAccessor.PreviewPlayer.IsKaraokeMode = false;

               StaticAccessor.PreviewPlayer.OnClosePreview += new EventHandler(PreviewPlayer_OnClosePreview);
            }
            else
            {
               if (StaticAccessor.Configuration.IntegratePlayerInMainUI)
               {
                  player.IsIntegrated = true;
                  player.ShowInTaskbar = false;
               }
               else
               {
                  player.OnKeyUp += new System.Windows.Forms.KeyEventHandler(_mPlayer_OnKeyUp);
               }
               player.OnCurrentReplayPositionChanged += new EventHandler(_mPlayer_OnCurrentReplayPositionChanged);
               player.OnMuteOnChanged += new EventHandler(_mPlayer_OnMuteOnChanged);
               player.OnLocaleWarning += new EventHandler(_mPlayer_OnLocaleWarning);
               player.OnDirect3dFailureWarning += new EventHandler(_mPlayer_OnDirect3dFailureWarning);
               player.OnNextPlayItemAlert += new EventHandler(_mPlayer_OnNextPlayItemAlert);
               player.OnPlayerStopped += new EventHandler(_mPlayer_OnPlayerStopped);
               player.OnPlayerStarted += new EventHandler(_mPlayer_OnPlayerStarted);
               player.OnPlayerPausedChanged += new EventHandler(_mPlayer_OnPlayerPausedChanged);
               player.OnMouseInUpperScreen += new EventHandler(player_OnMouseInUpperScreen);
               player.OnVolumeChanged += new EventHandler(player_OnVolumeChanged);

               player.OriginalAudioVolume = StaticAccessor.Configuration.OriginalAudioVolume;

               player.DisableSmoothAudioSwitch = StaticAccessor.Configuration.DisableSmoothAudioSwitch;

               _mPlayer = player;
               StaticAccessor.Player = _mPlayer;
               StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;
               playListPanel.Player = _mPlayer;
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.EP_InitMPlayerFailed, ex.Message),
                Properties.Resources.N_InitMPlayerFailed, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);
            return;
         }
      }

      void player_OnVolumeChanged(object sender, EventArgs e)
      {
         if (StaticAccessor.Player != null)
         {
            playerVolumeSlider.Value = StaticAccessor.Player.Volume;
            volumeControlSlider.Value = StaticAccessor.Player.Volume;
         }
      }

      void PreviewPlayer_OnClosePreview(object sender, EventArgs e)
      {
         StaticAccessor.Configuration.UseIntegratedPlayerToPreview = false;
         StaticAccessor.Configuration.Save();
         Configuration_EnablePreviewPlayerChanged(this, null);
      }

      private void playerHost_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         //_mPlayer.Width = Convert.ToInt32(playerHost.ActualWidth);
         //_mPlayer.Height = Convert.ToInt32(playerHost.ActualHeight);
         //_mPlayer.ResizeVideo();
      }

      void player_OnMouseInUpperScreen(object sender, EventArgs e)
      {
         try
         {
            if (_mPlayer.PlayerViewState == ViewState.FullScreen)
            {
               System.Windows.Forms.Screen playerScreen = System.Windows.Forms.Screen.FromControl(_mPlayer);
               System.Windows.Forms.Screen mainScreen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);

               if (playerScreen.WorkingArea == mainScreen.WorkingArea)
               {
                  if (_mPlayer.TopMost)
                     _mPlayer.TopMost = false;

                  this.Top = 0;
                  this.Left = mainScreen.WorkingArea.Width - this.ActualWidth;

                  this.Activate();
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void MainWindow_MouseLeave(object sender, MouseEventArgs e)
      {
         try
         {
            if (_mPlayer != null && _mPlayer.PlayerViewState == ViewState.FullScreen)
            {
               //check if main window is in the same screen
               System.Windows.Forms.Screen playerScreen = System.Windows.Forms.Screen.FromControl(_mPlayer);
               System.Windows.Forms.Screen mainScreen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);

               if (playerScreen.WorkingArea == mainScreen.WorkingArea)
                  _mPlayer.BringToFront();
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }      
   }
}
