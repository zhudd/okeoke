using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.Net.Utilities;
using OkeOke.Common;

namespace OkeOke.Net
{
   [System.Diagnostics.DebuggerStepThroughAttribute()]
   [System.CodeDom.Compiler.GeneratedCodeAttribute("System.ServiceModel", "3.0.0.0")]
   partial class SmartRemoteClient : System.ServiceModel.ClientBase<ISmartRemoteService>, ISmartRemoteService
   {

      public SmartRemoteClient()
      {
      }

      public SmartRemoteClient(string endpointConfigurationName) :
         base(endpointConfigurationName)
      {
      }

      public SmartRemoteClient(string endpointConfigurationName, string remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public SmartRemoteClient(string endpointConfigurationName, System.ServiceModel.EndpointAddress remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public SmartRemoteClient(System.ServiceModel.Channels.Binding binding, System.ServiceModel.EndpointAddress remoteAddress) :
         base(binding, remoteAddress)
      {
      }

      public IAsyncResult BeginPing(string name, AsyncCallback callback, object state)
      {
         return base.Channel.BeginPing(name, callback, state);
      }

      public bool EndPing(IAsyncResult result)
      {
         return base.Channel.EndPing(result);
      }

      //public IAsyncResult BeginGetPlayList(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetPlayList(callback, state);
      //}

      //public List<PlayItemContract> EndGetPlayList(IAsyncResult result)
      //{
      //   return base.Channel.EndGetPlayList(result);
      //}

      //public IAsyncResult BeginReloadPlayList(List<PlayItemContract> items, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginReloadPlayList(items, callback, state);
      //}

      //public void EndReloadPlayList(IAsyncResult result)
      //{
      //   base.Channel.EndReloadPlayList(result);
      //}

      //public IAsyncResult BeginAddToPlayList(List<PlayItemContract> items, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginAddToPlayList(items, callback, state);
      //}

      //public string EndAddToPlayList(IAsyncResult result)
      //{
      //   return base.Channel.EndAddToPlayList(result);
      //}

      //public IAsyncResult BeginPlayListAction(ShortcutAction action, PlayItemContract playItem, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginPlayListAction(action, playItem, callback, state);
      //}

      //public void EndPlayListAction(IAsyncResult result)
      //{
      //   base.Channel.EndPlayListAction(result);
      //}

      //public IAsyncResult BeginGetAudioFilter(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAudioFilter(callback, state);
      //}

      //public AudioFilterSetting EndGetAudioFilter(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAudioFilter(result);
      //}

      //public IAsyncResult BeginGetExistingAudioFilters(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetExistingAudioFilters(callback, state);
      //}

      //public Dictionary<string, AudioFilterSetting> EndGetExistingAudioFilters(IAsyncResult result)
      //{
      //   return base.Channel.EndGetExistingAudioFilters(result);
      //}

      //public IAsyncResult BeginApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginApplyAudioFilter(audioFilterSetting, filterName, save, callback, state);
      //}

      //public void EndApplyAudioFilter(IAsyncResult result)
      //{
      //   base.Channel.EndApplyAudioFilter(result);
      //}

      //public IAsyncResult BeginSaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSaveAudioFilter(audioFilterSetting, filterName, callback, state);
      //}

      //public void EndSaveAudioFilter(IAsyncResult result)
      //{
      //   base.Channel.EndSaveAudioFilter(result);
      //}

      //public IAsyncResult BeginSetReplayPosition(double position, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetReplayPosition(position, callback, state);
      //}

      //public void EndSetReplayPosition(IAsyncResult result)
      //{
      //   base.Channel.EndSetReplayPosition(result);
      //}
      
      //public IAsyncResult BeginSetVolume(double volume, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetVolume(volume, callback, state);
      //}

      //public void EndSetVolume(IAsyncResult result)
      //{
      //   base.Channel.EndSetVolume(result);
      //}

      //public IAsyncResult BeginSetOriginalAudioVolume(double volume, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetOriginalAudioVolume(volume, callback, state);
      //}

      //public void EndSetOriginalAudioVolume(IAsyncResult result)
      //{
      //   base.Channel.EndSetOriginalAudioVolume(result);
      //}

      //public IAsyncResult BeginSetSoundEffectVolume(double position, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetSoundEffectVolume(position, callback, state);
      //}

      //public void EndSetSoundEffectVolume(IAsyncResult result)
      //{
      //   base.Channel.EndSetSoundEffectVolume(result);
      //}

      //public IAsyncResult BeginApplySoundEffect(string effectName, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginApplySoundEffect(effectName, callback, state);
      //}

      //public void EndApplySoundEffect(IAsyncResult result)
      //{
      //   base.Channel.EndApplySoundEffect(result);
      //}

      //public IAsyncResult BeginGetAllPlayLists(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllPlayLists(callback, state);
      //}

      //public List<SavedPlayList> EndGetAllPlayLists(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllPlayLists(result);
      //}

      //public IAsyncResult BeginLoadSavedPlayList(string playListName, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginLoadSavedPlayList(playListName, callback, state);
      //}

      //public void EndLoadSavedPlayList(IAsyncResult result)
      //{
      //   base.Channel.EndLoadSavedPlayList(result);
      //}

      //public IAsyncResult BeginSaveCurrentPlayList(string playListName, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSaveCurrentPlayList(playListName, callback, state);
      //}

      //public void EndSaveCurrentPlayList(IAsyncResult result)
      //{
      //   base.Channel.EndSaveCurrentPlayList(result);
      //}

      //public IAsyncResult BeginGetPlayMode(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetPlayMode(callback, state);
      //}

      //public PlayMode EndGetPlayMode(IAsyncResult result)
      //{
      //   return base.Channel.EndGetPlayMode(result);
      //}

      //public IAsyncResult BeginSetPlayMode(PlayMode mode, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetPlayMode(mode, callback, state);
      //}

      //public void EndSetPlayMode(IAsyncResult result)
      //{
      //   base.Channel.EndSetPlayMode(result);
      //}

      //public IAsyncResult BeginGetSettings(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetSettings(callback, state);
      //}

      //public Configuration EndGetSettings(IAsyncResult result)
      //{
      //   return base.Channel.EndGetSettings(result);
      //}

      //public IAsyncResult BeginSetSettings(Configuration setting, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginSetSettings(setting, callback, state);
      //}

      //public void EndSetSettings(IAsyncResult result)
      //{
      //   base.Channel.EndSetSettings(result);
      //}

      //public IAsyncResult BeginGetControlStatus(Guid systemID, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetControlStatus(systemID, callback, state);
      //}

      //public ControlStatus EndGetControlStatus(IAsyncResult result)
      //{
      //   return base.Channel.EndGetControlStatus(result);
      //}

      //public IAsyncResult BeginGetPlayListLoadHistory(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetPlayListLoadHistory(callback, state);
      //}

      //public PlayListLoadHistory EndGetPlayListLoadHistory(IAsyncResult result)
      //{
      //   return base.Channel.EndGetPlayListLoadHistory(result);
      //}

      //#region get search options
      ///// <summary>
      ///// Get all available languages
      ///// </summary>
      ///// <returns>Dictionary index by short name, e.g. (zh-hans, 国语)</returns>
      //public IAsyncResult BeginGetAllLanguages(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllLanguages(callback, state);
      //}

      //public Dictionary<string, string> EndGetAllLanguages(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllLanguages(result);
      //}

      ///// <summary>
      ///// Get all available ktv types
      ///// </summary>
      ///// <returns>Dictionary index by ID</returns>
      //public IAsyncResult BeginGetAllKTVTypes(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllKTVTypes(callback, state);
      //}

      //public Dictionary<Guid, string> EndGetAllKTVTypes(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllKTVTypes(result);
      //}

      ///// <summary>
      ///// Get all available ktv tags
      ///// </summary>
      ///// <returns>Dictionary index by ID</returns>
      //public IAsyncResult BeginGetAllKTVTags(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllKTVTags(callback, state);
      //}

      //public Dictionary<Guid, string> EndGetAllKTVTags(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllKTVTags(result);
      //}

      ///// <summary>
      ///// Get all available singer tags
      ///// </summary>
      ///// <returns>Dictionary index by ID</returns>
      //public IAsyncResult BeginGetAllSingerTags(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllSingerTags(callback, state);
      //}

      //public Dictionary<Guid, string> EndGetAllSingerTags(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllSingerTags(result);
      //}

      ///// <summary>
      ///// Get all available MediaClip tags
      ///// </summary>
      ///// <returns>Dictionary index by ID</returns>
      //public IAsyncResult BeginGetAllMediaClipTags(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllMediaClipTags(callback, state);
      //}

      //public Dictionary<Guid, string> EndGetAllMediaClipTags(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllMediaClipTags(result);
      //}

      ///// <summary>
      ///// Get all available MyPerformance tags
      ///// </summary>
      ///// <returns>Dictionary index by ID</returns>
      //public IAsyncResult BeginGetAllMyPerformanceTags(AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginGetAllMyPerformanceTags(callback, state);
      //}

      //public Dictionary<Guid, string> EndGetAllMyPerformanceTags(IAsyncResult result)
      //{
      //   return base.Channel.EndGetAllMyPerformanceTags(result);
      //}

      //#endregion

      //#region search
      //public IAsyncResult BeginFindKTVs(KTVSearchSetting searchSetting, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginFindKTVs(searchSetting, callback, state);
      //}

      //public List<KTVContract> EndFindKTVs(IAsyncResult result)
      //{
      //   return base.Channel.EndFindKTVs(result);
      //}

      //public IAsyncResult BeginFindSingers(SingerSearchSetting searchSetting, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginFindSingers(searchSetting, callback, state);
      //}

      //public List<SingerContract> EndFindSingers(IAsyncResult result)
      //{
      //   return base.Channel.EndFindSingers(result);
      //}


      //public IAsyncResult BeginFindMediaClips(MediaClipSearchSetting searchSetting, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginFindMediaClips(searchSetting, callback, state);
      //}

      //public List<MediaClipContract> EndFindMediaClips(IAsyncResult result)
      //{
      //   return base.Channel.EndFindMediaClips(result);
      //}

      //public IAsyncResult BeginFindMyPerformances(MyPerformanceSearchSetting searchSetting, AsyncCallback callback, object state)
      //{
      //   return base.Channel.BeginFindMyPerformances(searchSetting, callback, state);
      //}

      //public List<MyPerformanceContract> EndFindMyPerformances(IAsyncResult result)
      //{
      //   return base.Channel.EndFindMyPerformances(result);
      //}
      //#endregion
   }
}
