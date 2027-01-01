using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using OkeOke.Common;
using System.Windows.Media;
using System.Windows.Controls;
using System.ComponentModel;

namespace OkeOke.Net
{
   public partial class KTVRoom
   {
      BackgroundWorker _initRemoteWorker;
      int _fastTimerLock = 0;
      int _slowTimerLock = 0;

      private Timer _airRemoteFastTimer;
      private Timer _airRemoteSlowTimer;

      void InitRemote()
      {
         try
         {
            _initRemoteWorker = new BackgroundWorker();
            _initRemoteWorker.DoWork += new DoWorkEventHandler(_initRemoteWorker_DoWork);
            _initRemoteWorker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_initRemoteWorker_RunWorkerCompleted);

            _busyModel.IsBusy = true;
            //busyIndicatorPanel.Visibility = System.Windows.Visibility.Visible;
            _initRemoteWorker.RunWorkerAsync();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void _initRemoteWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         _busyModel.IsBusy = false;
         //Dispatcher.BeginInvoke(new Action(() =>
         //{
         //   busyIndicatorPanel.Visibility = System.Windows.Visibility.Collapsed;
         //}));

         if (StaticAccessor.Configuration.IsAirRemoteClient)
            LuceneSearchHelper.RebuildIndex();
      }

      void _initRemoteWorker_DoWork(object sender, DoWorkEventArgs e)
      {
         try
         {
            AirRemoteServiceHost.Stop();
         }
         catch { }
         try
         {
            SmartRemoteServiceHost.Stop();
         }
         catch { }
         
         try 
         {
            if(StaticAccessor.Configuration.IsSmartRemoteEnabled)
               SmartRemoteServiceHost.Start();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }

         try
         {
            if (!StaticAccessor.Configuration.IsAirRemoteClient &&
               StaticAccessor.Configuration.IsAirRemoteSetting)
            {
               StaticAccessor.Configuration.IsAirRemoteSetting = false;
               StaticAccessor.Configuration.Save();
            }

            if (!StaticAccessor.Configuration.DisableAirRemote &&
              !StaticAccessor.Configuration.IsAirRemoteClient)
            {               
               ShowBusyMessage(Properties.Resources.N_StartingAirRemoteServer);
               AirRemoteServiceHost.Start();
               //string errorMessage;
               //if (!AirRemoteServiceHost.Initialize(out errorMessage))
               //{
               //   MessageBox.Show(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage),
               //      Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               //}
            }
            else
            {
               if (StaticAccessor.Configuration.IsAirRemoteClient)
               {
#if DEBUG
                  //if (System.IO.File.Exists(@"..\binremote\okeoke.net.exe"))
                  //{
                  //   System.Diagnostics.Process.Start(@"..\binremote\okeoke.net.exe");
                  //   System.Threading.Thread.Sleep(10000);
                  //}
#endif

#if DEBUG
                  LocalLog.WriteMessage("Starting Air Remote client...");
#endif
                  ShowBusyMessage(string.Format(Properties.Resources.P_StartingAirRemoteClient, StaticAccessor.Configuration.AirRemoteHost));
                  string errorMessage;
                  if (!AirRemoteClientWrapper.Initialize(out errorMessage))
                  {
                     LocalLog.WriteMessage(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage));
                     MessageBox.Show(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage),
                        Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

                     return;
                  }

                  //
                  //setting is for local only for now. 
                  //
                  //StaticAccessor.Configuration = AirRemoteClientWrapper.GetSettings();
                  ////so it saved to AirRemote folder
                  //StaticAccessor.Configuration.IsAirRemoteSetting = true;
                  //StaticAccessor.Configuration.DisableAirRemote = true;
                  //StaticAccessor.Configuration.IsAirRemoteClient = true;

                  //string s = AirRemoteClientWrapper.HelloWorld();

                  ShowBusyMessage(string.Format(Properties.Resources.P_DownloadingDatabase, StaticAccessor.Configuration.AirRemoteHost));

                  //release handle on myokedb.sdf
                  Dispatcher.Invoke(new Action(() =>
                  {
                     try
                     {
                        StaticAccessor.OkeDBAccessor.Database.Connection.Close();
                        StaticAccessor.OkeDBAccessor.Database.Dispose();
                        StaticAccessor.OkeDBAccessor.Database = null;
                     }
                     catch { }
                  }));
                  bool success = AirRemoteClientWrapper.DownloadMyOkeDB();
                  if (!success)
                  {
                     string message = string.Format(Properties.Resources.P_DownloadDatabaseFailed, StaticAccessor.Configuration.AirRemoteHost);
                     ShowBusyMessage(message);
                     MessageBox.Show(message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  }

                  StaticAccessor.Configuration.MyDatabaseLocation = System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AirRemote"), "myokedb.sdf");
                  Dispatcher.Invoke(new Action(() =>
                  {
                     StaticAccessor.OkeDBAccessor = new Common.OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);

                     StaticAccessor.OkeDBAccessor.DatabaseRebuilt += new EventHandler(OkeDBAccessor_DatabaseRebuilt);
                     StaticAccessor.OkeDBAccessor.KTVAddedRemoved += new EventHandler(OkeDBAccessor_KTVAddedRemoved);
                     StaticAccessor.OkeDBAccessor.MyPerformanceAddedRemoved += new EventHandler(OkeDBAccessor_MyPerformanceAddedRemoved);
                     StaticAccessor.OkeDBAccessor.MediaClipAddedRemoved += new EventHandler(OkeDBAccessor_MediaClipAddedRemoved);

                     StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();

                     StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault();
                  }));

                  ShowBusyMessage(string.Format(Properties.Resources.P_GettingSavedPlayList, StaticAccessor.Configuration.AirRemoteHost));
                  AirRemoteClientWrapper.GetAllPlayLists();
                  StaticAccessor.Configuration.AudioFilterSettings = AirRemoteClientWrapper.GetExistingAudioFilters();

                  ShowBusyMessage(string.Format(Properties.Resources.P_GettingPlayMode, StaticAccessor.Configuration.AirRemoteHost));
                  PlayMode playMode = AirRemoteClientWrapper.GetPlayMode();
                  Dispatcher.BeginInvoke(new Action(() =>
                     {
                        this.ChangePlayMode(playMode);
                     }));

                  ShowBusyMessage(string.Format(Properties.Resources.P_GettingPlayListLoadHistory, StaticAccessor.Configuration.AirRemoteHost));
                  PlayListLoadHistory plHistory = AirRemoteClientWrapper.GetPlayListLoadHistory();
                  Dispatcher.BeginInvoke(new Action(() =>
                     {
                        StaticAccessor.PlayListManager.PlayListLoadHistory = plHistory;                        
                     }));
                                    
                  Configuration config = AirRemoteClientWrapper.GetSettings();
                  StaticAccessor.Configuration.DisableSmoothAudioSwitch  = config.DisableSmoothAudioSwitch;
                  StaticAccessor.Configuration.IsAirRemoteSetting = true;

                  //TODO more init


                  _airRemoteFastTimer = new Timer(_airRemoteFastTimer_Elapsed, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
                  //(TimeSpan.FromSeconds(2), DispatcherPriority.Normal, _airRemoteFastTimer_Elapsed, this.Dispatcher);
                  //_airRemoteFastTimer.Start();

                  _airRemoteSlowTimer = new Timer(_airRemoteSlowTimer_Elapsed, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10));
                  //TimeSpan.FromSeconds(10), DispatcherPriority.Normal, _airRemoteSlowTimer_Elapsed, this.Dispatcher);
                  //_airRemoteSlowTimer.Start();
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _airRemoteFastTimer_Elapsed(object state)//(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _fastTimerLock, 1, 0))
            {
               try
               {
                  _airRemoteFastTimer_Elapsed_DoWork();
               }
               finally
               {
                  _fastTimerLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _airRemoteFastTimer_Elapsed_DoWork()
      {
         try
         {
            ControlStatus status = AirRemoteClientWrapper.GetControlStatus();
            if(status == null)
               return;

            Execute.OnUIThread(new Action(() =>
            {
               if (StaticAccessor.AudioSelection.IsPlayingOriginal != status.IsPlayingOriginal)
                  StaticAccessor.AudioSelection.IsPlayingOriginal = status.IsPlayingOriginal;

               ImageSourceConverter imgs = new ImageSourceConverter();
               if (StaticAccessor.IsRecorderEnabled != status.IsRecorderEnabled)
               {
                  StaticAccessor.IsRecorderEnabled = status.IsRecorderEnabled;
                  if (!status.IsRecorderEnabled)
                  {
                     btnRecord.ToolTip = Properties.Resources.N_EnableRecord;
                     (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/record.png"));
                  }
                  else
                  {
                     btnRecord.ToolTip = Properties.Resources.N_DisableRecord;
                     (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/norecord.png"));
                  }
               }

               if (StaticAccessor.IsPlayerMuted != status.IsMuted)
               {
                  StaticAccessor.IsPlayerMuted = status.IsMuted;
                  if (StaticAccessor.IsPlayerMuted)
                  {
                     UpdateVolumeImage(true);
                  }
                  else
                  {
                     UpdateVolumeImage(false);
                  }
               }

               if (StaticAccessor.IsRemotePlayerPaused != status.IsPaused)
               {
                  StaticAccessor.IsRemotePlayerPaused = status.IsPaused;
                  if (StaticAccessor.IsRemotePlayerPaused)
                  {
                     (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
                     btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePlay;
                  }
                  else
                  {
                     (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
                     btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePause;
                  }
               }

               btnPausePlay.IsEnabled = status.IsPlayPauseEnabled;
               btnReplay.IsEnabled = status.IsReplayEnabled;
               btnSkip.IsEnabled = status.IsSkipEnabled;
               btnSwitchAudio.IsEnabled = status.IsSwitchAudioEnabled;

               if (StaticAccessor.Configuration.OriginalAudioVolume != status.OriginalAudioVolume)
               {
                  StaticAccessor.Configuration.OriginalAudioVolume = status.OriginalAudioVolume;
                  if (orgVolumeControlSlider != null)
                     orgVolumeControlSlider.Value = StaticAccessor.Configuration.OriginalAudioVolume;
               }

               if (StaticAccessor.Configuration.SoundVolume != Convert.ToInt32(status.SoundVolume))
               {
                  StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(status.SoundVolume);
                  if (volumeControlSlider != null)
                     volumeControlSlider.Value = StaticAccessor.Configuration.SoundVolume;
               }

               if (StaticAccessor.Configuration.SoundEffectVolume != Convert.ToInt32(status.SoundEffectVolume))
               {
                  StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(status.SoundEffectVolume);
                  if (volumeControlSoundEffectsSlider != null)
                     volumeControlSoundEffectsSlider.Value = StaticAccessor.Configuration.SoundEffectVolume;
               }

               if (playerProgressSlider.Maximum != status.ReplayDuration)
                  playerProgressSlider.Maximum = status.ReplayDuration;

               playerProgressSlider.Value = status.ReplayPosition;
               if (status.ReplayPosition > 0 &&
                  !playerProgressSlider.IsEnabled)
               {
                  playerProgressSlider.IsEnabled = true;
               }

            }));

            if (status.HasDBUpdate)
            {
               DBUpdate dbUpdate = AirRemoteClientWrapper.GetDBUpdate();
               Execute.OnUIThread(new Action(() =>
               {
                  if (dbUpdate != null)
                  {
                     foreach (KTVContract k in dbUpdate.UpdatedKTVs)
                     {
                        StaticAccessor.OkeDBAccessor.UpdateKTVWithContract(k);
                     }

                     foreach (MediaClipContract m in dbUpdate.UpdatedMediaClips)
                     {
                        StaticAccessor.OkeDBAccessor.UpdateMediaClipWithContract(m);
                     }

                     foreach (SingerContract s in dbUpdate.UpdatedSingers)
                     {
                        StaticAccessor.OkeDBAccessor.UpdateSingerWithContract(s);
                     }

                     foreach (MyPerformanceContract k in dbUpdate.UpdatedMyPerformances)
                     {
                        StaticAccessor.OkeDBAccessor.UpdateMyPerformanceWithContract(k);
                     }

                     //a bit overkill, disabled after user complain
                     //StaticAccessor.OkeDBAccessor.TriggerDatabaseRebuiltdEvent();
                  }
               }));
            }
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#else
            LocalLog.WriteMessage(ex);
#endif
         }
      }

      void _airRemoteSlowTimer_Elapsed(object state)//(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _slowTimerLock, 1, 0))
            {
               try
               {
                  _airRemoteSlowTimer_Elapsed_DoWork();
               }
               finally
               {
                  _slowTimerLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _airRemoteSlowTimer_Elapsed_DoWork()
      {
         try
         {
            int current;
            List<PlayItem> items = AirRemoteClientWrapper.GetPlayList(out current);
            if (items != null)
            {
               Execute.OnUIThread(new Action(() =>
                  {
                     StaticAccessor.PlayListManager.UpdatePlayList(items, current);
                  }));
            }
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#else
            LocalLog.WriteMessage(ex);
#endif
         }
      }

      void ShowBusyMessage(string message)
      {
         _busyModel.BusyMessage = message;
         //Dispatcher.BeginInvoke(new Action(() =>
         //{
         //   txtBusyMessage.Text = message;
         //}));
      }

      #region event handler accessor
      public void AdjustAudioFilter()
      {
         AdjustAudioFilterControl_AudioSettingChanged(null, null);

         StaticAccessor.AdjustAudioFilterControl.RefreshDataContext();
      }

      public void PlaySoundEffect(string effectName)
      {
         SoundEffectButton_Click(effectName, null);
      }

      public void ChangePlayMode(PlayMode mode)
      {
         PlayModeMenuItem_Click(mode, null);
      }

      public void LoadSavedPlayList(string playListName)
      {
         mniLoadPlayList_Click(playListName, null);
      }

      public void SaveCurrentPlayList(string playListName)
      {
         mniPlayListSaveAs_Click(playListName, null);
      }

      public void SkipCurrent()
      {
         btnSkip_Click(this, null);
      }

      public void ReplayCurrent()
      {
         btnReplay_Click(this, null);
      }

      public void SwitchAudio()
      {
         btnSwitchAudio_Click(this, null);
      }

      public void SwitchAudio(PlayItem item)
      {
         if (item == null)
         {
            if (btnSwitchAudio.IsEnabled)
               btnSwitchAudio_Click(this, null);
         }
         else if (item.ID == StaticAccessor.PlayListManager.CurrentItem.ID)
         {
            StaticAccessor.PlayListManager.UpdateCurrentItemAudioSelection(item);
            UpdatebtnSwitchAudioPopupContent();
            SwitchToSelectedAudio();
         }
      }

      public void PausePlayCurrent()
      {
         btnPausePlay_Click(this, null);         
      }

      public void MuteOnOff()
      {
         btnMute_Click(this, null);         
      }

      public void PlayItem_MoveUp(PlayItem item)
      {
         playListPanel.OnMoveUp(item, null);
      }

      public void PlayItem_MoveDown(PlayItem item)
      {
         playListPanel.OnMoveDown(item, null);
      }

      public void PlayItem_MoveToTop(PlayItem item)
      {
         playListPanel.OnMoveToTop(item, null);
      }

      public void PlayItem_Remove(PlayItem item)
      {
         playListPanel.OnDeletePlayItem(item, null);
      }

      public void LockPlayList()
      {
         playListPanel.OnLockPlayList(this, null);
      }

      public void UnlockPlayList()
      {
         playListPanel.OnUnlockPlayList(this, null);
      }

      public void EnableRecorder()
      {
         //for air remote
         if (StaticAccessor.IsRecorderEnabled)
            return;

         btnRecord_Click(null, null);
      }

      public void DisableRecorder()
      {
         //for air remote
         if (!StaticAccessor.IsRecorderEnabled)
            return;

         btnRecord_Click(null, null);
      }
      #endregion
   }
}
