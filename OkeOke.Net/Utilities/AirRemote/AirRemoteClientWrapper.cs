using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using Ionic.Zip;
using System.IO;
using OkeOke.Common;
using OkeOke.Net.Utilities;
using System.Windows;

namespace OkeOke.Net
{
   class AirRemoteClientWrapper
   {
      static RemoteServiceAccessor _serviceAccessor;

      static public bool Initialize(out string errorMessage)
      {
         errorMessage = null;
         try
         {
            _serviceAccessor = new RemoteServiceAccessor();

            //test
            string s = HelloWorld();

            if (_serviceAccessor != null &&
            _serviceAccessor.GetService() != null)
            {
               return true;
            }
            else
            {
               errorMessage = "Client not ready...";
               return false;
            }
         }
         catch (Exception ex)
         {
            errorMessage = ex.Message;
            return false;
         }         
      }

      #region public methods
      static public string HelloWorld()
      {
         IAirRemoteService service = _serviceAccessor.GetService();
         return service.HelloWorld("test");
      }

      static public bool DownloadMyOkeDB()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            StreamData streamData = service.DownloadMyOkeDB();

            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AirRemote");
            string file = Path.Combine(folder, Path.Combine("data", "myokedb.sdf"));
            if (!Directory.Exists(folder))
            {
               Directory.CreateDirectory(folder);
            }
            else if (File.Exists(file))
            {
               File.Delete(file);
            }

            MemoryStream mem = new MemoryStream(Convert.ToInt32(streamData.ZipLength));
            byte[] buffer = new byte[4096]; 
            int count = 0;
            do
            {
               count = streamData.Stream.Read(buffer, 0, 4096);
               if (count > 0)
               {
                  mem.Write(buffer, 0, count);
               }
            } while (count > 0);
            
            //streamData.Stream.Read(buffer, 0, Convert.ToInt32(streamData.ZipLength));
            
            mem.Seek(0, SeekOrigin.Begin);

            using (ZipFile zipfile = ZipFile.Read(mem))
            {
               zipfile.ExtractExistingFile = ExtractExistingFileAction.OverwriteSilently;
               zipfile.ExtractAll("AirRemote", ExtractExistingFileAction.OverwriteSilently);
            }

            
            //mem.Seek(0, SeekOrigin.Begin);
            //byte[] buffer2 = new byte[streamData.Length];
            //using (ZipInputStream zip = new ZipInputStream(mem))
            //{
            //   zip.GetNextEntry();
            //   zip.Read(buffer2, 0, Convert.ToInt32(streamData.Length));
            //}

            //using (FileStream fileStream = File.Create(file))
            //{
            //   fileStream.Write(buffer2, 0, Convert.ToInt32(streamData.Length));
            //}

            return true;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return false;
         }
      }

      static public List<PlayItem> GetPlayList(out int current)
      {
         current = 0;
         List<PlayItem> playItems = null;
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            playItems = service.GetPlayList(out current);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return playItems;
      }

      static public void ReloadPlayList(List<PlayItem> items)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.ReloadPlayList(items);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void AddToPlayListAsync(List<PlayItem> items)
      {
         Action<List<PlayItem>> action = AddToPlayList;
         action.BeginInvoke(items, null, null);
      }

      static private void AddToPlayList(List<PlayItem> items)
      {
         try
         {
            string errorMessage = null;
            IAirRemoteService service = _serviceAccessor.GetService();
            service.AddToPlayList(items, out errorMessage);

            if (!string.IsNullOrEmpty(errorMessage))
            {
               MessageBox.Show(string.Format(Properties.Resources.EP_CannotFindFiles, errorMessage),
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void PlayListActionAsync(ShortcutAction action, PlayItem playItem)
      {
         Action<object[]> action1 = PlayListAction;
         action1.BeginInvoke(new object[] 
         {
            action,
            playItem             
         }, null, null);
      }

      static private void PlayListAction(object[] args)
      {
         try
         {
            ShortcutAction action = (ShortcutAction)(args[0]);
            PlayItem playItem = (PlayItem)(args[1]);

            IAirRemoteService service = _serviceAccessor.GetService();
            service.PlayListAction(action, playItem);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public AudioFilterSetting GetAudioFilter()
      {
         try
         {
            string filterName;
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetAudioFilter(out filterName);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }

      static public Dictionary<string, AudioFilterSetting> GetExistingAudioFilters()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetExistingAudioFilters();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }

      static public void ApplyAudioFilterAsync(AudioFilterSetting audioFilterSetting, string filterName, bool save)
      {
         Action<object[]> action = ApplyAudioFilter;
         action.BeginInvoke(new object[] 
         { 
            audioFilterSetting,
            filterName,
            save,
         }, null, null);
      }

      static private void ApplyAudioFilter(object[] args)
      {
         try
         {
            AudioFilterSetting audioFilterSetting = (AudioFilterSetting)(args[0]);
            string filterName = (string)(args[1]);
            bool save = (bool)(args[2]);

            IAirRemoteService service = _serviceAccessor.GetService();
            service.ApplyAudioFilter(audioFilterSetting, filterName, save);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SaveAudioFilterAsync(AudioFilterSetting audioFilterSetting, string filterName)
      {
         Action<object[]> action = SaveAudioFilter;
         action.BeginInvoke(new object[] 
         { 
            audioFilterSetting, 
            filterName
         }, null, null);
      }

      static private void SaveAudioFilter(object[] args)
      {
         try
         {
            AudioFilterSetting audioFilterSetting = (AudioFilterSetting)(args[0]);
            string filterName = (string)(args[1]);

            IAirRemoteService service = _serviceAccessor.GetService();
            service.SaveAudioFilter(audioFilterSetting, filterName);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SetReplayPositionAsync(double position)
      {
         Action<double> action = SetReplayPosition;
         action.BeginInvoke(position, null, null);
      }

      static private void SetReplayPosition(double position)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetReplayPosition(position);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SetVolumeAsync(double volume)
      {
         Action<double> action = SetVolume;
         action.BeginInvoke(volume, null, null);
      }

      static private void SetVolume(double volume)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetVolume(volume);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SetOriginalAudioVolumeAsync(double volume)
      {
         Action<double> action = SetOriginalAudioVolume;
         action.BeginInvoke(volume, null, null);
      }

      static private void SetOriginalAudioVolume(double volume)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetOriginalAudioVolume(volume);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SetSoundEffectVolumeAsync(double volume)
      {
         Action<double> action = SetSoundEffectVolume;
         action.BeginInvoke(volume, null, null);
      }

      static private void SetSoundEffectVolume(double volume)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetSoundEffectVolume(volume);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void ApplySoundEffectAsync(string effectName)
      {
         Action<string> action = ApplySoundEffect;
         action.BeginInvoke(effectName, null, null);
      }

      static private void ApplySoundEffect(string effectName)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.ApplySoundEffect(effectName);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }
      
      static public void GetAllPlayLists()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            StreamData streamData = service.GetAllPlayLists();

            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("AirRemote", "PlayList"));

            if (!Directory.Exists(folder))
            {
               Directory.CreateDirectory(folder);
            }

            try
            {
               foreach (string file in Directory.GetFiles(folder))
               {
                  File.Delete(file);
               }
            }
            catch { }

            if (streamData.ZipLength == 0)
               return;

            MemoryStream mem = new MemoryStream(Convert.ToInt32(streamData.ZipLength));
            byte[] buffer = new byte[4096];
            int count = 0;
            do
            {
               count = streamData.Stream.Read(buffer, 0, 4096);
               if (count > 0)
               {
                  mem.Write(buffer, 0, count);
               }
            } while (count > 0);

            //streamData.Stream.Read(buffer, 0, Convert.ToInt32(streamData.ZipLength));

            mem.Seek(0, SeekOrigin.Begin);

            using (ZipFile zipfile = ZipFile.Read(mem))
            {
               zipfile.ExtractExistingFile = ExtractExistingFileAction.OverwriteSilently;
               zipfile.ExtractAll("AirRemote", ExtractExistingFileAction.OverwriteSilently);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void LoadSavedPlayList(string playListName)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.LoadSavedPlayList(playListName);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void SaveCurrentPlayListAsync(string playListName)
      {
         Action<string> action = SaveCurrentPlayList;
         action.BeginInvoke(playListName, null, null);
      }

      static private void SaveCurrentPlayList(string playListName)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SaveCurrentPlayList(playListName);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public PlayMode GetPlayMode()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetPlayMode();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         return PlayMode.Karaoke;
      }

      static public void SetPlayMode(PlayMode mode)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetPlayMode(mode);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public Configuration GetSettings()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetSettings();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         return null;
      }

      static public void SetSettingsAsync(Configuration setting)
      {
         Action<Configuration> action = SetSettings;
         action.BeginInvoke(setting, null, null);
      }

      static private void SetSettings(Configuration setting)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.SetSettings(setting);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void ChangeRandomPlayEnabled(bool isEnabled)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.ChangeRandomPlayEnabled(isEnabled);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.ChangePlayAccAudio4RandomAddedSong(defaultToAcc);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      } 

      #endregion   

      static public ControlStatus GetControlStatus()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetControlStatus(StaticAccessor.SystemID);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return null;
      }

      static public  DBUpdate GetDBUpdate()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetDBUpdate(StaticAccessor.SystemID);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return null;
      }

      static public PlayListLoadHistory GetPlayListLoadHistory()
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            return service.GetPlayListLoadHistory();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return null;
      }

      static public void ShowMessage(string message)
      {
         try
         {
            IAirRemoteService service = _serviceAccessor.GetService();
            service.ShowMessage(message);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static private bool ValidateService()
      {
         if (_serviceAccessor == null)
         {
            string errorMessage;
            if (!Initialize(out errorMessage))
            {
               LocalLog.WriteMessage(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage));
               MessageBox.Show(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage),
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

               return false;
            }
         }

         return true;
      }
   }
}
