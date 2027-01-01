using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.IO;
using Ionic.Zip;
using OkeOke.Net.Utilities;
using OkeOke.Common;

namespace OkeOke.Net
{
   [ServiceBehavior(
    ConcurrencyMode = ConcurrencyMode.Single,
    InstanceContextMode = InstanceContextMode.Single,
    ReleaseServiceInstanceOnTransactionComplete = true
   )]
   class AirRemoteService : IAirRemoteService
   {
      /*
    * The following operation-level behaviors are specified:
    *   -- The executing transaction is committed when
    *        the operation completes without an 
    *        unhandled exception
    *   -- Always executes under a flowed transaction.
    */
      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      //[TransactionFlow(TransactionFlowOption.Mandatory)]
      public string HelloWorld(string name)
      {
         return string.Format("Hello {0}", name);
      }

      [OperationBehavior(
       TransactionAutoComplete = true,
       TransactionScopeRequired = true
     )]
      //[TransactionFlow(TransactionFlowOption.Mandatory)]
      public StreamData DownloadMyOkeDB()
      {
         try
         {
            MemoryStream mem = new MemoryStream();

            using (ZipFile zipfile = new ZipFile("out.zip"))
            {
               zipfile.AddFile(StaticAccessor.Configuration.MyDatabasePath, "");
               zipfile.Save(mem);
            }
            mem.Seek(0, SeekOrigin.Begin);

            byte[] buffer = new byte[mem.Length];
            mem.Read(buffer, 0, Convert.ToInt32(mem.Length));

            mem = new MemoryStream(buffer, false);
            mem.Seek(0, SeekOrigin.Begin);

            return new StreamData()
            {
               FileName = "myokedb.sdf",
               ZipLength = Convert.ToInt32(mem.Length),
               Stream = mem,
            };
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }

      #region playlist operations
      
      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      public List<PlayItem> GetPlayList(out int current)
      {
         int tempCurrent = 0;
         List<PlayItem> playItems = new List<PlayItem>();
         StaticAccessor.PlayListManager.Dispatcher.Invoke(new Action(() =>
         {
            foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
            {
               playItems.Add(item.Clone() as PlayItem);
            }
            tempCurrent = StaticAccessor.PlayListManager.Current;
         }));
         current = tempCurrent;
         return playItems;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ReloadPlayList(List<PlayItem> items)
      {
         StaticAccessor.PlayListManager.Dispatcher.Invoke(new Action(() =>
         {
            StaticAccessor.PlayListManager.PlayList.Clear();
            items.ForEach(item => StaticAccessor.PlayListManager.PlayList.Add(item));
            StaticAccessor.PlayListManager.Current = 0;
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void AddToPlayList(List<PlayItem> items, out string errorMessage)
      {
         errorMessage = string.Empty;
         StringBuilder errors = new StringBuilder();
         List<PlayItem> itemsTobeRemoved = new List<PlayItem>();
         foreach (PlayItem item in items)
         {
            string path;
            if (!PlayListManager.ValidatePlayItem(item, out path))
            {
               errors.AppendLine(path);
               itemsTobeRemoved.Add(item);
            }
         }
         itemsTobeRemoved.ForEach(item => items.Remove(item));
         errorMessage = errors.ToString();

         StaticAccessor.PlayListManager.Dispatcher.Invoke(new Action(() =>
         { 
            StaticAccessor.PlayListManager.AddPendingPlayItems(items);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void PlayListAction(ShortcutAction action, PlayItem playItem)
      {
         Execute.OnUIThreadAsync(new Action(() =>
           {
              if (playItem != null)
              {
                 foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
                 {
                    if (item.ID == playItem.ID)
                    {
                       if (action == ShortcutAction.SwitchAudio)
                       {
                          item.SelectedAudioTrack = playItem.SelectedAudioTrack;
                          item.SelectedAudioChannel = playItem.SelectedAudioChannel;
                          item.VoiceRemoval = playItem.VoiceRemoval;
                       }

                       playItem = item;
                       break;
                    }
                 }
              }

              if (StaticAccessor.KTVRoom != null)
              {
                 switch (action)
                 {
                    case ShortcutAction.SkipCurrent:
                       StaticAccessor.KTVRoom.SkipCurrent();
                       break;

                    case ShortcutAction.ReplayCurrent:
                       StaticAccessor.KTVRoom.ReplayCurrent();
                       break;

                    case ShortcutAction.SwitchAudio:
                       StaticAccessor.KTVRoom.SwitchAudio(playItem);
                       break;

                    case ShortcutAction.PausePlayCurrent:
                       StaticAccessor.KTVRoom.PausePlayCurrent();
                       break;

                    case ShortcutAction.MuteOnOff:
                       StaticAccessor.KTVRoom.MuteOnOff();
                       break;

                    case ShortcutAction.PlayItem_MoveUp:
                       StaticAccessor.KTVRoom.PlayItem_MoveUp(playItem);
                       break;

                    case ShortcutAction.PlayItem_MoveDown:
                       StaticAccessor.KTVRoom.PlayItem_MoveDown(playItem);
                       break;

                    case ShortcutAction.PlayItem_MoveToTop:
                       StaticAccessor.KTVRoom.PlayItem_MoveToTop(playItem);
                       break;

                    case ShortcutAction.PlayItem_Remove:
                       StaticAccessor.KTVRoom.PlayItem_Remove(playItem);
                       break;

                    case ShortcutAction.LockPlayList:
                       StaticAccessor.KTVRoom.LockPlayList();
                       break;

                    case ShortcutAction.UnlockPlayList:
                       StaticAccessor.KTVRoom.UnlockPlayList();
                       break;

                    case ShortcutAction.EnableRecorder:
                       StaticAccessor.KTVRoom.EnableRecorder();
                       break;

                    case ShortcutAction.DisableRecorder:
                       StaticAccessor.KTVRoom.DisableRecorder();
                       break;
                 }
              }
           }));
      }

      #endregion

      #region Audio filter
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public AudioFilterSetting GetAudioFilter(out string filterName)
      {
         filterName = StaticAccessor.Configuration.SelectedAudioFilterSettingName;
         return StaticAccessor.Configuration.SelectedAudioFilterSetting;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public Dictionary<string, AudioFilterSetting> GetExistingAudioFilters()
      {         
         return StaticAccessor.Configuration.AudioFilterSettings;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save)
      {
         Execute.OnUIThreadAsync(new Action(() =>
            {
               StaticAccessor.Configuration.SelectedAudioFilterSetting = audioFilterSetting;
               StaticAccessor.Configuration.SelectedAudioFilterSettingName = filterName;
               if (save)
               {
                  StaticAccessor.Configuration.AudioFilterSettings[filterName] = audioFilterSetting;
                  StaticAccessor.Configuration.Save();
               }
               if (StaticAccessor.KTVRoom != null)
                  StaticAccessor.KTVRoom.AdjustAudioFilter();
            }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName)
      {
         ApplyAudioFilter(audioFilterSetting, filterName, true);
      }

      #endregion

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetReplayPosition(double position)
      {
         Execute.OnUIThreadAsync(new Action(() =>
           {
              if (StaticAccessor.Player.MaxReplayPosition < position)
                 StaticAccessor.Player.CurrentReplayPosition = StaticAccessor.Player.MaxReplayPosition;
              else
                 StaticAccessor.Player.CurrentReplayPosition = position;
           }));
      }

      #region Volume
      
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume <= 100)
               StaticAccessor.Player.SetVolume(volume);
            else
               StaticAccessor.Player.SetVolume(100);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetOriginalAudioVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume > 100)
               volume = 100;

            StaticAccessor.Configuration.OriginalAudioVolume = volume;
            StaticAccessor.Player.OriginalAudioVolume = volume;
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetSoundEffectVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume <= 100)
               StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(Math.Floor(volume));
            else
               StaticAccessor.Configuration.SoundEffectVolume = 100;
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ApplySoundEffect(string effectName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.PlaySoundEffect(effectName);
         }));
      }

      #endregion

      #region save/load play list
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public StreamData GetAllPlayLists()
      {
         try
         {
            MemoryStream mem = new MemoryStream();
            List<string> files = new List<string>();
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "playlist"));
            if (Directory.Exists(folder))
            {
               foreach (string file in Directory.GetFiles(folder, "*.pl", SearchOption.TopDirectoryOnly))
               {
                  files.Add(file);
               }
            }

            if (files.Count == 0)
               return new StreamData()
               {
                  FileName = "all playlist",
                  ZipLength = 0,
                  Stream = mem,
               };

            using (ZipFile zipfile = new ZipFile("out.zip"))
            {
               foreach (string file in files)
               {
                  zipfile.AddFile(file, "PlayList");
               }
               zipfile.Save(mem);
            }
            mem.Seek(0, SeekOrigin.Begin);

            byte[] buffer = new byte[mem.Length];
            mem.Read(buffer, 0, Convert.ToInt32(mem.Length));

            mem = new MemoryStream(buffer, false);
            mem.Seek(0, SeekOrigin.Begin);

            return new StreamData()
            {
               FileName = "all playlist",
               ZipLength = Convert.ToInt32(mem.Length),
               Stream = mem,
            };
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return new StreamData()
            {
               FileName = "all playlist",
               ZipLength = 0,
               Stream = new MemoryStream()
            };
         }
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void LoadSavedPlayList(string playListName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.LoadSavedPlayList(playListName);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SaveCurrentPlayList(string playListName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.SaveCurrentPlayList(playListName);
         }));
      }
      #endregion

      #region play mode
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public PlayMode GetPlayMode()
      {
         return StaticAccessor.Configuration.PlayMode;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetPlayMode(PlayMode mode)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {            
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.ChangePlayMode(mode);
         }));
      }
      #endregion

      #region play settings
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public Configuration GetSettings()
      {
         return StaticAccessor.Configuration;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetSettings(Configuration setting)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            StaticAccessor.Configuration = setting;
            StaticAccessor.Configuration.Save();
            //TODO: reload settings
         }));
      }
      #endregion

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public ControlStatus GetControlStatus(Guid systemID)
      {
         ControlStatus status = new ControlStatus();
         Execute.OnUIThread(new Action(() =>
         {

            StaticAccessor.OkeDBAccessor.Signup4DBUpdate(systemID);
            
            status.IsPaused = StaticAccessor.Player.Status == OkeOke.ZMPlayer.PlayerStatus.Paused;
            if (StaticAccessor.KTVRoom != null)
            {
               status.IsPlayPauseEnabled = StaticAccessor.KTVRoom.btnPausePlay.IsEnabled;
               status.IsReplayEnabled = StaticAccessor.KTVRoom.btnReplay.IsEnabled;
               status.IsSkipEnabled = StaticAccessor.KTVRoom.btnSkip.IsEnabled;
               status.IsSwitchAudioEnabled = StaticAccessor.KTVRoom.btnSwitchAudio.IsEnabled;
               status.ReplayDuration = StaticAccessor.KTVRoom.playerProgressSlider.Maximum;
            }

            status.IsRecorderEnabled = StaticAccessor.IsRecorderEnabled;
            status.IsMuted = StaticAccessor.IsPlayerMuted;
            try
            {
               status.ReplayPosition = StaticAccessor.Player.CachedCurrentReplayPosition;
            }
            catch { }
            
            status.HasDBUpdate = StaticAccessor.OkeDBAccessor.HasDBUpdate(systemID);

            status.SoundVolume = StaticAccessor.Player != null ? StaticAccessor.Player.Volume : 0;
            status.SoundEffectVolume = StaticAccessor.Configuration.SoundEffectVolume;
            status.OriginalAudioVolume = StaticAccessor.Configuration.OriginalAudioVolume;
            if (StaticAccessor.Player != null)
            {
               status.IsPlayingOriginal = StaticAccessor.Player.IsPlayingOriginal;
            }
         }));

         return status;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public DBUpdate GetDBUpdate(Guid systemID)
      {
         DBUpdate update = null;
         Execute.OnUIThread(new Action(() =>
         {
            update = StaticAccessor.OkeDBAccessor.GetDBUpdate(systemID);
            StaticAccessor.OkeDBAccessor.ClearDBUpdates(systemID);
         }));

         return update;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public PlayListLoadHistory GetPlayListLoadHistory()
      {
         PlayListLoadHistory history = null;
         Execute.OnUIThread(new Action(() =>
         {
            history = StaticAccessor.PlayListManager.PlayListLoadHistory;
         }));

         return history; 
      }

      [OperationBehavior(
     TransactionAutoComplete = true,
     TransactionScopeRequired = true
   )]
      public void ShowMessage(string message)
      {
         if (StaticAccessor.Player != null)
         {
            StaticAccessor.Player.ShowMessage(message, true, false);
         }
      }

      [OperationBehavior(
    TransactionAutoComplete = true,
    TransactionScopeRequired = true
  )]
      public void ChangeRandomPlayEnabled(bool isEnabled)
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.Configuration.RandomPlayEnabled = isEnabled;
            if (isEnabled)
            {
               if (!StaticAccessor.Configuration.IsAirRemoteClient &&
                  StaticAccessor.PlayListManager.PlayList.Count == 0)
               {
                  StaticAccessor.KTVRoom._mPlayer_OnPlayerStopped(null, null);
               }
            }
         });
      }

      [OperationBehavior(
    TransactionAutoComplete = true,
    TransactionScopeRequired = true
  )]
      public void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc)
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong = defaultToAcc;
         });
      }
   }
}
