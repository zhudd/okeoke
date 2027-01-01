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
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.Net.Cultures;
using OkeOke.Net.Properties;
using OkeOke.Net.Controls;
using OkeOke.Net.Converters;
using OkeOke.Net.Utilities;
using System.IO;
using OkeOke.ZMPlayer;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Media.Animation;
using System.Threading;
using DirectX.Capture;

namespace OkeOke.Net
{
   public partial class KTVRoom : Window
   {
      #region System Settings
      private void ReadConfigs()
      {
         Stopwatch watch = new Stopwatch();
         watch.Start();
         //string configFile = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), System.IO.Path.Combine("data", "settings.xml"));// + OkeOke.SDK.Properties.Resources.N_ConfigFile
         string configFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("data", "settings.xml"));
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
               ExceptionHandler.HandleException(ex);
               //MessageBox.Show(Properties.Resources.E_GetConfigFailed);
            }
            
            StaticAccessor.Configuration = new Configuration();
            StaticAccessor.Configuration.LoadDefaultSetting();
            StaticAccessor.Configuration.Save();
            StaticAccessor.Configuration = Configuration.InitDefault(StaticAccessor.Configuration);

            //if (!File.Exists(configFile))
            //   System.Threading.Thread.Sleep(3000);
            //if (File.Exists(configFile))
            //{
            //   StaticAccessor.Configuration = Configuration.GetConfigs(configFile);
            //}
            //else
            //{
            //   throw new Exception(string.Format("Failed to create default setting files {0}", configFile));
            //}
         }

         //try
         //{
         //   if (StaticAccessor.Configuration.LastPhotoUpdateID == 0)
         //   {
         //      string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("data", "MasterOkeDBUpdateID.txt"));
         //      if (File.Exists(file))
         //      {
         //         using (StreamReader reader = new StreamReader(file))
         //         {
         //            string line = reader.ReadLine();
         //            StaticAccessor.Configuration.LastMasterDBUpdateID = Convert.ToInt32(line);
         //            line = reader.ReadLine();
         //            StaticAccessor.Configuration.LastPhotoUpdateID = Convert.ToInt32(line);
         //         }
         //      }
         //   }
         //}
         //catch (Exception ex)
         //{
         //   LocalLog.WriteMessage(ex);
         //}

         bool settingChanged = false;

         #region init CaptureSettings
         if (StaticAccessor.Configuration.CaptureSettings == null)
            StaticAccessor.Configuration.CaptureSettings = new CaptureSettings();
         if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice))
         {
            int index = StaticAccessor.Filters.AudioInputDevices.Count > 1 ? 1 : 0;
            StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice = StaticAccessor.Filters.AudioInputDevices[index].Name;
            settingChanged = true;
         }

         if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice))
         {
            //int index = StaticAccessor.Filters.VideoInputDevices.Count > 1 ? 1 : 0;
            //StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice = StaticAccessor.Filters.VideoInputDevices[index].Name;

            //foreach (Filter filter in StaticAccessor.Filters.VideoInputDevices)
            //{
            //   if (filter.Name.ToUpperInvariant().Contains("CAM"))
            //   {
            //      StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice = filter.Name;
            //      break;
            //   }
            //}

            StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice = "<None>";

            settingChanged = true;
         }

         if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor))
         {
            foreach (Filter filter in StaticAccessor.Filters.AudioCompressors)
            {
               if (filter.Name.ToUpperInvariant().Contains("WMAudio Encoder".ToUpperInvariant()))
               {
                  StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor = filter.Name;
                  break;
               }
            }
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor) &&
               StaticAccessor.Filters.AudioCompressors.Count > 0)
            {
               StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor = StaticAccessor.Filters.AudioCompressors[0].Name;
            } 
            settingChanged = true;
         }

         if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor))
         {
            foreach (Filter filter in StaticAccessor.Filters.VideoCompressors)
            {
               if (filter.Name.ToUpperInvariant().Contains("Microsoft Video 1".ToUpperInvariant()))
               {
                  StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor = filter.Name;
                  break;
               }
            }
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor) &&
               StaticAccessor.Filters.VideoCompressors.Count > 0)
            {
               StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor = StaticAccessor.Filters.VideoCompressors[0].Name;
            }
            settingChanged = true;
         }
         #endregion

         if (settingChanged)
            StaticAccessor.Configuration.Save();

         long time = watch.ElapsedMilliseconds;
         Debug.WriteLine(time);
      }
      #endregion System Settings

      private void UpgradeDatabase()
      {
         if (File.Exists(StaticAccessor.Configuration.MyDatabasePath))
         {
            try
            {
               OkeDBHelper.AddNewIndexes(StaticAccessor.Configuration.MyDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217868)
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

            try
            {
               OkeDBHelper.AddNewColumnKTVAudioTracks(StaticAccessor.Configuration.MyDatabasePath);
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
               OkeDBHelper.AddNewColumnMyPerformanceVideoPath(StaticAccessor.Configuration.MyDatabasePath);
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
               OkeDBHelper.AddNewTableSearch(StaticAccessor.Configuration.MyDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217857)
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
            //   OkeDBHelper.ModifyOnDeleteOption(StaticAccessor.Configuration.MyDatabasePath);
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

            try
            {
               OkeDBHelper.AddNewColumnKTVAudioTracks(StaticAccessor.Configuration.MasterDatabasePath);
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
               OkeDBHelper.AddNewColumnMyPerformanceVideoPath(StaticAccessor.Configuration.MasterDatabasePath);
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
               OkeDBHelper.AddNewTableSearch(StaticAccessor.Configuration.MasterDatabasePath);
            }
            catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
            {
               if (sqlceEx != null && sqlceEx.HResult != -2147217857)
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

      public void HandleShortcut(ShortcutAction action)
      {
         ButtonAutomationPeer btnpeer;
         IInvokeProvider invokeProvider;

         switch (action)
         {
            #region window control
            case ShortcutAction.ShowShortCutConfig:
               ConfigShortcutWindow window = new ConfigShortcutWindow();
               window.ShowDialog();
               break;
            case ShortcutAction.ShowHideMainWindow:
               if (this.IsActive)
                  _mPlayer.BringToFrontAsync();
               else
               {
                  if (_mPlayer.PlayerViewState == ViewState.FullScreen)
                  {
                     _mPlayer.SetTopMost(false);
                  }
                  this.Activate();
               }
               break;
            case ShortcutAction.MaximizePlayer:
               if (_mPlayer.PlayerViewState != ViewState.FullScreen)
               {
                  _mPlayer.PlayerViewState = ViewState.FullScreen;
                  if (_mPlayer.IsIntegrated)
                  {
                     _mPlayer.OnKeyUp += new System.Windows.Forms.KeyEventHandler(_mPlayer_OnKeyUp);
                  }
               }
               else
               {
                  if (_mPlayer.IsIntegrated)
                  {
                     Configuration_IntegratedPlayerVisibilityChanged(this, null);
                  }
                  else
                  {
                     _mPlayer.PlayerViewState = ViewState.Normal;
                  }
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

            //TODO
            #region search panel selection
            case ShortcutAction.QuickSearchKTV:
               Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.KTVQuickSearch);
               Search.Instance.KTVSearchOption.SelectedSinger = null;
               FocusSearchFilterBox();
               break;

            case ShortcutAction.AdvancedSearchKTV_Singer:
               Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.Singer);
               FocusSearchFilterBox();
               break;
            case ShortcutAction.AdvancedSearchKTV_Song:
               //TODO
               break;
            case ShortcutAction.QuickSearchMediaClip:
               Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.MediaClip);
               FocusSearchFilterBox();
               break;
            case ShortcutAction.QuickSearchMyPerformance:
               Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.MyPerformance);
               FocusSearchFilterBox();
               break;

            #endregion

            #region play control
            case ShortcutAction.SkipCurrent:
               if (btnSkip.IsEnabled)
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
               btnMute_Click(this, null);
               break;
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
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null)
               {
                  if (StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset >= 9)
                     StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset = 10;
                  else
                     StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset += 1;
                  StaticAccessor.Configuration.Save();
                  StaticAccessor.AdjustAudioFilterControl.AudioFilterSetting.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;

                  AdjustAudioFilterControl_AudioSettingChanged(this, null);
               }
               break;
            case ShortcutAction.PitchDown:
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null)
               {
                  if (StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset <= -9)
                     StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset = -10;
                  else
                     StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset -= 1;
                  StaticAccessor.Configuration.Save();
                  StaticAccessor.AdjustAudioFilterControl.AudioFilterSetting.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;

                  AdjustAudioFilterControl_AudioSettingChanged(this, null);
               }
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
                     _sbShow.Begin();
                  }
               })); 
               break;
            case ShortcutAction.AddSelectedItemToPlayList:
               switch(Search.Instance.SelectedSearchType.Key)
               {
                  case SearchType.KTVQuickSearch:
                     btnpeer = new ButtonAutomationPeer(ktvSearchControl.browserControl.btnAddSelected);
                     invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                     invokeProvider.Invoke();
                     break;
                  case SearchType.KTVNameSearch:
                     btnpeer = new ButtonAutomationPeer(ktvNameSearchControl.browserControl.btnAddSelected);
                     invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                     invokeProvider.Invoke();
                     break;
                  case SearchType.MediaClip:
                     btnpeer = new ButtonAutomationPeer(mediaClipSearchControl.browserControl.btnAddSelected);
                     invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                     invokeProvider.Invoke();
                     break;
                  case SearchType.MyPerformance:
                     btnpeer = new ButtonAutomationPeer(myperfSearchControl.browserControl.btnAddSelected);
                     invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                     invokeProvider.Invoke();
                     break;
                  case SearchType.Singer:
                     if (singerSearchControl.SelectedSingers.Count() > 0)
                     {
                        Singer singer = singerSearchControl.SelectedSingers.First();
                        if (singer != null)
                        {
                           Search.Instance.KTVSearchOption.SelectedSinger = singer;
                           Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.First(t => t.Key == SearchType.KTVQuickSearch);
                        }
                     }
                     break;
               }
               break;
            case ShortcutAction.PlayItem_MoveUp:
               if (playListPanel.btnMoveUp.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.btnMoveUp);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            case ShortcutAction.PlayItem_MoveDown:
               if (playListPanel.btnMoveDown.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.btnMoveDown);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            case ShortcutAction.PlayItem_MoveToTop:
               if (playListPanel.btnMoveToTop.IsEnabled)
               {
                  btnpeer = new ButtonAutomationPeer(playListPanel.btnMoveToTop);
                  invokeProvider = btnpeer.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                  invokeProvider.Invoke();
               }
               break;
            #endregion

         }

      }

      #region Auto update
      void _RunAutoUpdate()
      {
         //if (!SystemInformation.IsDotNet45Installed())
         //{
         //   MessageBox.Show(Properties.Resources.N_InstallDotNet45, Properties.Resources.N_AutoUpgrade, MessageBoxButton.OK, MessageBoxImage.Warning);
         //   return;
         //}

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
               catch (Exception ex)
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
         if (_firstTimeUser)
         {
            try
            {
               //rebuild cache
               Stopwatch watch = new Stopwatch();
               watch.Start();
               PhotoNamesCache.Instance.Clear();
               string photoFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos");
               if (!Directory.Exists(photoFolder))
                  Directory.CreateDirectory(photoFolder);
               string[] files = Directory.GetFiles(photoFolder);
               PhotoNamesCache.Instance.Add(new List<string>(files));
               PhotoNamesCache.Instance.Save();
               watch.Stop();
               Debug.WriteLine(watch.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
#if DEBUG
               ExceptionHandler.HandleException(ex);
#endif
            }
         }

         if (OkeOke.Net.Utilities.CheckUpgrade.UpgradeTried())
            e.Result = false;
         else
         {
            string error;
            e.Result = OkeOke.Net.Utilities.CheckUpgrade.IsUpgradeAvailable(out error);
         }
      }
      #endregion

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

      public void SetUILanguage(CultureInfo selectedCulture, bool refreshResults = true)
      { 
         //if not current language
         //could check here whether the culture we want to change to is available in order to provide feedback / action
         if (Properties.Resources.Culture != null &&
             (!Properties.Resources.Culture.Equals(selectedCulture) || OkeDBHelper.SingerTypesWithAll.Count == 0))
         {
            Debug.WriteLine(string.Format("Change Current Culture to [{0}]", selectedCulture));

            //change resources to new culture
            CultureResources.ChangeCulture(selectedCulture);

            if (StaticAccessor.Configuration.CultureInfo != selectedCulture.Name)
            {
               StaticAccessor.Configuration.CultureInfo = selectedCulture.Name;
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

            #region update OkeDBHelper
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
               OkeDBHelper.RebuildKTVLanguageMap(selectedCulture, StaticAccessor.OkeDBAccessor.Database);
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
            #endregion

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
            AppCommands.About.ToolTipDescription = Properties.Resources.N_AboutOkeOkeNet;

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

            AppCommands.Close.LabelTitle = Properties.Resources.N_Close;
            AppCommands.Close.ToolTipTitle = Properties.Resources.N_CloseApplication;
            AppCommands.Close.ToolTipDescription = Properties.Resources.N_CloseApplication;

            AppCommands.Feedback.LabelTitle = Properties.Resources.N_Feedback;
            AppCommands.Feedback.ToolTipTitle = Properties.Resources.N_Feedback;
            AppCommands.Feedback.ToolTipDescription = Properties.Resources.N_Feedback;

            AppCommands.ConfigureApp.LabelTitle = Properties.Resources.N_ConfigAppSetting;
            AppCommands.ConfigureApp.ToolTipTitle = Properties.Resources.N_ConfigAppSetting;
            AppCommands.ConfigureApp.ToolTipDescription = Properties.Resources.N_ConfigAppSetting;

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

            playListPanel.RebindCommands();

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
               StaticAccessor.SubmitMyDBChanges();

               Oker guest = StaticAccessor.OkeDBAccessor.Database.Oker.Single(oker => oker.ID == Guid.Empty);
               if (guest != null && !string.Equals(guest.Name, Properties.Resources.N_Guest))
               {
                  string oldName = guest.Name;
                  guest.Name = Properties.Resources.N_Guest;
                  try
                  {
                     StaticAccessor.SubmitMyDBChanges();
                  }
                  catch (Exception ex2)
                  {
                     Exception ex3 = new Exception(string.Format("Failed to update guest name: {0} to {1}, error {2}",
                        oldName, Properties.Resources.N_Guest, ex2.Message), ex2);
                     ExceptionHandler.HandleException(ex3);
                  }
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            //force to change back to simplified DB
            if (StaticAccessor.Configuration.MasterDatabaseLocation.Equals(@"data\MasterOkeDB_zh-hant.sdf", StringComparison.InvariantCultureIgnoreCase))
            {
               StaticAccessor.Configuration.MasterDatabaseLocation = System.IO.Path.Combine(@"data", "MasterOkeDB.sdf");
               StaticAccessor.Configuration.Save();
               StaticAccessor.OkeDBAccessor.ChangeMasterOkeDB(StaticAccessor.Configuration.MasterDatabasePath);
            }

            if (refreshResults &&
               StaticAccessor.Configuration.CultureInfo.StartsWith("zh-", StringComparison.InvariantCultureIgnoreCase))
            {
               UpdateKTVSearchResults();
               UpdateMediaClipSearchResults();
               UpdateMyPerformanceSearchResults();
               UpdateSingerSearchResults();
            }

            //force databinding
            playListPanel.BindPlayList();

            //update unknown singer name
            try
            {
               Singer unknownSinger = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == OkeDBHelper.UnknowSingerID);
               if (unknownSinger != null &&
                  unknownSinger.Name != Properties.Resources.N_Unknown)
               {
                  unknownSinger.Name = Properties.Resources.N_Unknown;
                  try
                  {
                     StaticAccessor.SubmitMyDBChanges();
                  }
                  catch (Exception ex2)
                  {
                     Exception ex3 = new Exception(string.Format("Failed to update unknown singer name: {0} to {1}, error {2}",
                        unknownSinger.Name, Properties.Resources.N_Unknown, ex2.Message), ex2);
                     ExceptionHandler.HandleException(ex3);
                  }
               }
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            //update UI theme name
            StaticAccessor.ThemeNames.Clear();
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeBlueDefault);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeExpressionDark);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeRainierOrange);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeRainierPurple);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeRainierRadialBlue);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeShinyBlue);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeShinyRed);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeShinyDarkTeal);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeShinyDarkGreen);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeShinyDarkPurple);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeWhistlerBlue);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeBureauBlack);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeBureauBlue);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeBubbleCreme);
            StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeTwilightBlue);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeUXMusingsRoughRed);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeUXMusingsRoughGreen);
            //StaticAccessor.ThemeNames.Add(Properties.Resources.N_ThemeUXMusingsBubblyBlue);

            Search.Instance.RefreshSearchTypes();
            Search.Instance.TriggerOptionChanges();

            if (StaticAccessor.Player != null)
               StaticAccessor.Player.N_ScanningFontPleaseWait = Properties.Resources.N_ScanningFontPleaseWait;
         }
      }

      object _playerSyncObject = "";
      bool _isPlayerThreadRead = false;
      private void BuildWinFormMPlayer(object isPreviewPlayerObject)
      {
         try
         {
            bool isPreviewPlayer = (bool)isPreviewPlayerObject;

            BuildWinFormMPlayerInternal(isPreviewPlayer);

            lock (_playerSyncObject)
            {
               _isPlayerThreadRead = true;
            }

            System.Windows.Threading.Dispatcher.Run();
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.EP_InitMPlayerFailed, ex.Message),
                Properties.Resources.N_InitMPlayerFailed, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);
            return;
         }
      }

      private void BuildWinFormMPlayerInternal(bool isPreviewPlayer)
      {
         try
         {
            WinFormMPlayer player = new WinFormMPlayer(StaticAccessor.Configuration.SelectedPlayerPath, AppDomain.CurrentDomain.BaseDirectory);
            player.IsPreviewPlayer = isPreviewPlayer;

            if (isPreviewPlayer)
            {
               player.IsIntegrated = true;
               player.ShowInTaskbar = false;
               player.Show();
               player.Visible = false;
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
               player.OnCurrentReplayPositionChanged += new EventHandler<PositionEventArgs>(_mPlayer_OnCurrentReplayPositionChanged);
               player.OnMuteOnChanged += new EventHandler(_mPlayer_OnMuteOnChanged);
               player.OnLocaleWarning += new EventHandler(_mPlayer_OnLocaleWarning);
               player.OnDirect3dFailureWarning += new EventHandler(_mPlayer_OnDirect3dFailureWarning);
               player.OnNextPlayItemAlert += new EventHandler(_mPlayer_OnNextPlayItemAlert);
               player.OnPlayerStopped += new EventHandler(_mPlayer_OnPlayerStopped);
               player.OnPlayerStarted += new EventHandler(_mPlayer_OnPlayerStarted);
               player.OnPlayerPausedChanged += new EventHandler(_mPlayer_OnPlayerPausedChanged);
               player.OnMouseInUpperScreen += new EventHandler(player_OnMouseInUpperScreen);
               player.OnVolumeChanged += new EventHandler(player_OnVolumeChanged);
               player.OnAudioTrackMismatchWarning += new EventHandler<AudioTrackEventArg>(_mPlayer_OnAudioTrackMismatchWarning);

               player.OriginalAudioVolume = StaticAccessor.Configuration.OriginalAudioVolume;

               player.DisableSmoothAudioSwitch = StaticAccessor.Configuration.DisableSmoothAudioSwitch;

               _mPlayer = player;
               _mPlayer.Show();
               _mPlayer.Visible = false;
               StaticAccessor.Player = _mPlayer;
               StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;
               playListPanel.Player = _mPlayer;

               StaticAccessor.Player.N_ScanningFontPleaseWait = Properties.Resources.N_ScanningFontPleaseWait;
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

      private void BuildWinFormMPlayerInNewThread(bool isPreviewPlayer)
      {
         //BuildWinFormMPlayer(isPreviewPlayer);
         //return;
         Thread newWindowThread = new Thread(new ParameterizedThreadStart(BuildWinFormMPlayer));
         newWindowThread.SetApartmentState(ApartmentState.STA);
         newWindowThread.IsBackground = true;
         newWindowThread.Start(isPreviewPlayer);
         newWindowThread.Name = "PlayerThread";

         int maxCount = 50;
         int count = 0;
         bool ready = false;
         while (!ready && count < maxCount)
         {
            lock (_playerSyncObject)
            {
               ready = _isPlayerThreadRead;
            }
            count++;
            System.Threading.Thread.Sleep(100);
         }

         if (!ready)
         {
            LocalLog.WriteMessage("BuildWinFormMPlayer thread timed out");
         }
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

      public void PreviewFile(string file)
      {
         if (StaticAccessor.PreviewPlayer == null)
            BuildWinFormMPlayerInternal(true);

         if (!System.IO.File.Exists(file))
         {
            MessageBox.Show(Properties.Resources.N_FileNotFound, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         bool delay = false;
         bool needToTriggerEvent = false;
         if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
         {
            if (StaticAccessor.Configuration.IsPlayListHidden)
               delay = true;

            if (!StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview = true;
               StaticAccessor.Configuration.Save();

               needToTriggerEvent = true;

            }
            if (delay)
            {
               Execute.OnUIThreadAsync(new Action(() =>
               {
                  ShowPlayList();
                  StaticAccessor.Configuration.IsPlayListVisible = true;
                  StaticAccessor.Configuration.Save();
               }));
               Execute.OnUIThreadAsync(new Action(() =>
               {
                  System.Threading.Thread.Sleep(1500);
                  if (needToTriggerEvent)
                  {
                     Configuration_EnablePreviewPlayerChanged(this, null);
                  }
                  StaticAccessor.PreviewPlayer.Play(file);
               }));
            }
            else
            {
               if (needToTriggerEvent)
               {
                  Configuration_EnablePreviewPlayerChanged(this, null);
               }
               StaticAccessor.PreviewPlayer.Play(file);
            }
         }
      }

      private void UpdateUIBasedonAdminSetting()
      {
         if (!AdminSetting.Instance.IsCommercialMode)
            return;

         headerBar.Visibility = System.Windows.Visibility.Collapsed;
         windowControlPanel.Visibility = System.Windows.Visibility.Collapsed;
         ResizerGrid.Visibility = System.Windows.Visibility.Collapsed;
         applicationButtonPanel.Visibility = System.Windows.Visibility.Collapsed;
         shortcutButtonPanel.Visibility = System.Windows.Visibility.Collapsed;
         searchOptionPanel.Margin = new Thickness(2);
         resizeGrip.Visibility = System.Windows.Visibility.Collapsed;

         //(modeSelection.PopupContent as StackPanel).Children.Clear();
         modeSelection.PopupContent = null;

         //this.WindowState = System.Windows.WindowState.Maximized;
         this.Topmost = true;

         StaticAccessor.Configuration.ClickOpenPopupMenu = true;
         StaticAccessor.Configuration.DonotAskSaveCurrentPlayList = true;
         StaticAccessor.Configuration.NotSaveCurrentPlayList = true;
         StaticAccessor.Configuration.AutoMaxPlayer = AdminSetting.Instance.PlayerScreen == 0 ? DisplayOption.Primary : DisplayOption.Secondary;
         StaticAccessor.Configuration.IntegratePlayerInMainUI = false;
         StaticAccessor.Configuration.EnablePostingPlayerMessage = false;
         StaticAccessor.Configuration.LastMasterDBUpdateID = int.MaxValue;
         OkeOke.ZMPlayer.SettingAccessor.Setting.DisableOSD = true;
         OkeOke.ZMPlayer.SettingAccessor.Setting.IsCommercialMode = true;

         panelPlayList.Visibility = System.Windows.Visibility.Collapsed;
         panelRecord.Visibility = System.Windows.Visibility.Collapsed;
         panelPlayerMessage.Visibility = System.Windows.Visibility.Collapsed;

         this.pnlHeader.MouseMove -= new System.Windows.Input.MouseEventHandler(this.pnlHeader_MouseMove);
         this.headerBar.MouseMove -= new System.Windows.Input.MouseEventHandler(this.pnlHeader_MouseMove);

         try
         {
            StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.First(o => o.ID == Guid.Empty);
         }
         catch { }

         mainGrid.Margin = new Thickness(8);

         //TODO show dynamic title 
         if (AdminSetting.Instance.TitleStrings != null && AdminSetting.Instance.TitleStrings.Count > 0)
         {
            headerText.Text = AdminSetting.Instance.TitleStrings.First();
         }

      }

      private Dictionary<string, double> GetListColumnWidths()
      {
         Dictionary<string, double> widths = new Dictionary<string, double>();
         foreach (SortListViewColumn col in ((GridView)ktvSearchControl.lvResultFound.View).Columns)
         {
            widths[col.Tag] = col.Width;
         }

         foreach (SortListViewColumn col in ((GridView)ktvNameSearchControl.lvResultFound.View).Columns)
         {
            widths[col.Tag] = col.Width;
         }

         foreach (SortListViewColumn col in ((GridView)mediaClipSearchControl.lbxResultFound.View).Columns)
         {
            widths[col.Tag] = col.Width;
         }

         foreach (SortListViewColumn col in ((GridView)myperfSearchControl.lvResultFound.View).Columns)
         {
            widths[col.Tag] = col.Width;
         }

         foreach (GridViewColumn col in ((GridView)playListPanel.lvPlayList.View).Columns)
         {
            widths[col.GetValue(TagUtil.TagProperty).ToString()] = col.Width;
         }

         return widths;
      }

      private void SetListColumnWidths(Dictionary<string, double> widths)
      {
         if (widths == null)
            return;

         double width;

         foreach (SortListViewColumn col in ((GridView)ktvSearchControl.lvResultFound.View).Columns)
         {
            if (widths.TryGetValue(col.Tag, out width) &&
               width != double.NaN)
               col.Width = width;
         }

         foreach (SortListViewColumn col in ((GridView)ktvNameSearchControl.lvResultFound.View).Columns)
         {
            if (widths.TryGetValue(col.Tag, out width) &&
               width != double.NaN)
               col.Width = width;
         }

         foreach (SortListViewColumn col in ((GridView)mediaClipSearchControl.lbxResultFound.View).Columns)
         {
            if (widths.TryGetValue(col.Tag, out width) && width != double.NaN)
               col.Width = width;
         }

         foreach (SortListViewColumn col in ((GridView)myperfSearchControl.lvResultFound.View).Columns)
         {
            if (widths.TryGetValue(col.Tag, out width) && width != double.NaN)
               col.Width = width;
         }

         foreach (GridViewColumn col in ((GridView)playListPanel.lvPlayList.View).Columns)
         {
            if (widths.TryGetValue(col.GetValue(TagUtil.TagProperty).ToString(), out width) && width != double.NaN)
               col.Width = width;
         }
      }

      public bool CheckAppStatus()
      {
         if (_isEnabled == null)
         {
            try
            {
               if (_cachedIDs.ToLookup((k) => k).Contains(StaticAccessor.SystemID.ToString()))
                  _isEnabled = true;
               else
               {
                  string regSalt = Environment.GetEnvironmentVariable("OKEOKE_REG_SALT") ?? string.Empty;
                  _isEnabled = !string.IsNullOrEmpty(regSalt) && AdminSetting.Instance.RegistrationCode == new Guid(MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString() + regSalt));
                  LocalLog.WriteMessage(string.Format("Reg code is invalid: {0}, system ID is {1}", AdminSetting.Instance.RegistrationCode, StaticAccessor.SystemID));
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
               return false;
            }
         }

         return _isEnabled.Value;
      }
      private bool? _isEnabled = null;
      private string[] _cachedIDs = new string[] 
      {        
         "",
      };

      public void ClearRegCodeStatus()
      {
         _isEnabled = null;
      }
   }
}
