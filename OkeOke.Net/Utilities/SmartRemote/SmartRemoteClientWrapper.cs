using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
#if !SILVERLIGHT
using Ionic.Zip;
#endif
using System.IO;
using OkeOke.Common;
using OkeOke.Net.Utilities;
using System.Windows;

namespace OkeOke.Net
{
   /// <summary>
   /// wrapper class for SmartRemote client, implement functions etc
   /// </summary>
   class SmartRemoteClientWrapper
   {
      static SmartRemoteServiceAccessor _serviceAccessor;
      //static SmartRemoteEventHandler _eventHandler;

      static public bool Initialize(out string errorMessage)
      {
         errorMessage = null;
         try
         {
            _serviceAccessor = new SmartRemoteServiceAccessor();

            //test
            BeginPing();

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
      static public void BeginPing()
      {
         ISmartRemoteService service = _serviceAccessor.GetService();

         AsyncCallback asyncCallBack = delegate(IAsyncResult result)
         {
            bool succeeded = ((ISmartRemoteService)result.AsyncState).EndPing(result);
            Execute.OnUIThread(delegate
            {
               if(succeeded)
                  MessageBox.Show("Connected!");
               else
                  MessageBox.Show("Server not connected!");
            });
         };
         service.BeginPing("test", asyncCallBack, service);         
      }

      //static public List<PlayItemContract> GetPlayList(out int current)
      //{
      //   current = 0;
      //   List<PlayItemContract> playItems = null;
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      playItems = service.BeginGetPlayList();
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //   return playItems;
      //}

      //static public void ReloadPlayList(List<PlayItemContract> items)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginReloadPlayList(items);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void AddToPlayListAsync(List<PlayItemContract> items)
      //{
      //   Action<List<PlayItemContract>> action = AddToPlayList;
      //   action.BeginInvoke(items, null, null);
      //}

      //static private void AddToPlayList(List<PlayItemContract> items)
      //{
      //   try
      //   {
      //      string errorMessage = null;
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginAddToPlayList(items, out errorMessage);

      //      if (!string.IsNullOrEmpty(errorMessage))
      //      {
      //         //MessageBox.Show(string.Format(Properties.Resources.EP_CannotFindFiles, errorMessage),
      //         //   Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //      }
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void PlayListActionAsync(ShortcutAction action, PlayItemContract playItem)
      //{
      //   Action<object[]> action1 = PlayListAction;
      //   action1.BeginInvoke(new object[] 
      //   {
      //      action,
      //      playItem             
      //   }, null, null);
      //}

      //static private void PlayListAction(object[] args)
      //{
      //   try
      //   {
      //      ShortcutAction action = (ShortcutAction)(args[0]);
      //      PlayItemContract playItem = (PlayItemContract)(args[1]);

      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginPlayListAction(action, playItem);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public AudioFilterSetting GetAudioFilter()
      //{
      //   try
      //   {
      //      string filterName;
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetAudioFilter(out filterName);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //      return null;
      //   }
      //}

      //static public Dictionary<string, AudioFilterSetting> GetExistingAudioFilters()
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetExistingAudioFilters();
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //      return null;
      //   }
      //}

      //static public void ApplyAudioFilterAsync(AudioFilterSetting audioFilterSetting, string filterName, bool save)
      //{
      //   Action<object[]> action = ApplyAudioFilter;
      //   action.BeginInvoke(new object[] 
      //   { 
      //      audioFilterSetting,
      //      filterName,
      //      save,
      //   }, null, null);
      //}

      //static private void ApplyAudioFilter(object[] args)
      //{
      //   try
      //   {
      //      AudioFilterSetting audioFilterSetting = (AudioFilterSetting)(args[0]);
      //      string filterName = (string)(args[1]);
      //      bool save = (bool)(args[2]);

      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginApplyAudioFilter(audioFilterSetting, filterName, save);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SaveAudioFilterAsync(AudioFilterSetting audioFilterSetting, string filterName)
      //{
      //   Action<object[]> action = SaveAudioFilter;
      //   action.BeginInvoke(new object[] 
      //   { 
      //      audioFilterSetting, 
      //      filterName
      //   }, null, null);
      //}

      //static private void SaveAudioFilter(object[] args)
      //{
      //   try
      //   {
      //      AudioFilterSetting audioFilterSetting = (AudioFilterSetting)(args[0]);
      //      string filterName = (string)(args[1]);

      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSaveAudioFilter(audioFilterSetting, filterName);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SetReplayPositionAsync(double position)
      //{
      //   Action<double> action = SetReplayPosition;
      //   action.BeginInvoke(position, null, null);
      //}

      //static private void SetReplayPosition(double position)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetReplayPosition(position);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SetVolumeAsync(double volume)
      //{
      //   Action<double> action = SetVolume;
      //   action.BeginInvoke(volume, null, null);
      //}

      //static private void SetVolume(double volume)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetVolume(volume);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SetOriginalAudioVolumeAsync(double volume)
      //{
      //   Action<double> action = SetOriginalAudioVolume;
      //   action.BeginInvoke(volume, null, null);
      //}

      //static private void SetOriginalAudioVolume(double volume)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetOriginalAudioVolume(volume);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SetSoundEffectVolumeAsync(double volume)
      //{
      //   Action<double> action = SetSoundEffectVolume;
      //   action.BeginInvoke(volume, null, null);
      //}

      //static private void SetSoundEffectVolume(double volume)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetSoundEffectVolume(volume);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void ApplySoundEffectAsync(string effectName)
      //{
      //   Action<string> action = ApplySoundEffect;
      //   action.BeginInvoke(effectName, null, null);
      //}

      //static private void ApplySoundEffect(string effectName)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginApplySoundEffect(effectName);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}
      
      //static public void GetAllPlayLists()
      //{
      //   throw new NotImplementedException();
      //}

      //static public void LoadSavedPlayList(string playListName)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginLoadSavedPlayList(playListName);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public void SaveCurrentPlayListAsync(string playListName)
      //{
      //   Action<string> action = SaveCurrentPlayList;
      //   action.BeginInvoke(playListName, null, null);
      //}

      //static private void SaveCurrentPlayList(string playListName)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSaveCurrentPlayList(playListName);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public PlayMode GetPlayMode()
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetPlayMode();
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }

      //   return PlayMode.Karaoke;
      //}

      //static public void SetPlayMode(PlayMode mode)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetPlayMode(mode);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //}

      //static public Configuration GetSettings()
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetSettings();
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }

      //   return null;
      //}

      //static public void SetSettingsAsync(Configuration setting)
      //{
      //   Action<Configuration> action = SetSettings;
      //   action.BeginInvoke(setting, null, null);
      //}

      //static private void SetSettings(Configuration setting)
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      service.BeginSetSettings(setting);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //} 

      #endregion   

      //static public ControlStatus GetControlStatus()
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetControlStatus(StaticAccessor.SystemID);
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //   return null;
      //}

      //static public PlayListLoadHistory GetPlayListLoadHistory()
      //{
      //   try
      //   {
      //      ISmartRemoteService service = _serviceAccessor.GetService();
      //      return service.BeginGetPlayListLoadHistory();
      //   }
      //   catch (Exception ex)
      //   {
      //      LocalLog.WriteMessage(ex);
      //   }
      //   return null;
      //}
   }
}
