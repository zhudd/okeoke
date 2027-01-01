using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.Common;
using OkeOke.Net.Utilities;
using System.ServiceModel.Web;

namespace OkeOke.Net
{
   /// <summary>
   /// Service Contract for SmartRemote
   /// </summary>
   [ServiceContract]
   interface ISmartRemoteService
   {
      /// <summary>
      /// just a test to check if connection is OK
      /// </summary>
      /// <param name="name"></param>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "Ping",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      bool Ping();

      #region lock/unlock, post message
      [OperationContract]
      [WebGet(UriTemplate = "Lock?message={message}&?code={code}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void Lock(string message, string code);

      [OperationContract]
      [WebGet(UriTemplate = "Unlock",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void Unlock();

      [OperationContract]
      [WebGet(UriTemplate = "ShowMessage?message={message}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ShowMessage(string message);

      #endregion

      #region Play list related
      /// <summary>
      /// Get play list
      /// </summary>
      /// <param name="current"></param>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetPlayList",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<PlayItemContract> GetPlayList(out int current);

      /// <summary>
      /// Get play list
      /// </summary>
      /// <param name="current"></param>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetPlayListLite",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<PlayItemContractLite> GetPlayListLite();

      /// <summary>
      /// load items as play list
      /// </summary>
      /// <param name="items"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "ReloadPlayList",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ReloadPlayList(List<PlayItemContract> items);

      /// <summary>
      /// add to playlist
      /// </summary>
      /// <param name="items"></param>
      /// <param name="errorMessage"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "AddToPlayList",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void AddToPlayList(List<PlayItemContract> items, out string errorMessage);

      [OperationContract]
      [WebGet(
            UriTemplate = "AddKTVToPlayListLite?id={id}",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      string AddKTVToPlayListLite(string id);

      [OperationContract]
      [WebGet(
            UriTemplate = "AddMediaClipToPlayListLite?id={id}",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      string AddMediaClipToPlayListLite(string id);

      [OperationContract]
      [WebGet(
            UriTemplate = "AddMyPerformanceToPlayListLite?id={id}",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      string AddMyPerformanceToPlayListLite(string id);

      /// <summary>
      /// action on play list
      /// </summary>
      /// <param name="action"></param>
      /// <param name="PlayItemContract"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "PlayListAction",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void PlayListAction(ShortcutAction action, PlayItemContract playItemContract);

      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "PlayListActionLite?action={action}&?playItemID={playItemID}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void PlayListActionLite(string action, string playItemID);
      #endregion

      #region audio filter (pitch, eq)
      /// <summary>
      /// get audio filter, e.g., pitch and eq setting
      /// </summary>
      /// <param name="filterName">name of the setting if it's saved</param>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAudioFilter",
            BodyStyle = WebMessageBodyStyle.Wrapped,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      AudioFilterSetting GetAudioFilter(out string filterName);

      /// <summary>
      /// Get all existing audio filter settings, indexed by name
      /// </summary>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetExistingAudioFilters",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<string, AudioFilterSetting> GetExistingAudioFilters();

      /// <summary>
      /// Apply a audio filter setting, also save the setting if parameter save is set to true
      /// </summary>
      /// <param name="audioFilterSetting"></param>
      /// <param name="filterName"></param>
      /// <param name="save"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "ApplyAudioFilter",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save);

      /// <summary>
      /// save changes of an audio filter setting
      /// </summary>
      /// <param name="audioFilterSetting"></param>
      /// <param name="filterName"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "SaveAudioFilter",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName);
      #endregion

      #region player control
      /// <summary>
      /// Get control status
      /// </summary>
      /// <param name="systemID"></param>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetControlStatus",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      ControlStatus GetControlStatus();

      /// <summary>
      /// Seek to given position
      /// </summary>
      /// <param name="position"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SetReplayPosition?position={position}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetReplayPosition(double position);

      /// <summary>
      /// Set player volume
      /// </summary>
      /// <param name="volume"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SetVolume?volume={volume}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetVolume(double volume);

      /// <summary>
      /// Set volume of original audio, used for 伴唱
      /// </summary>
      /// <param name="volume"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SetOriginalAudioVolume?volume={volume}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetOriginalAudioVolume(double volume);

      /// <summary>
      /// Set volume of sound effects, like whistle
      /// </summary>
      /// <param name="position"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SetSoundEffectVolume?position={position}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetSoundEffectVolume(double position);

      /// <summary>
      /// Apply sound effect, e.g., whistle
      /// </summary>
      /// <param name="effectName"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "ApplySoundEffect?effectName={effectName}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ApplySoundEffect(string effectName);
      #endregion

      #region save/load play list
      /// <summary>
      /// Get existing play lists
      /// </summary>
      /// <returns></returns>
      //[OperationContract]
      //[WebGet(
      //      UriTemplate = "GetAllPlayLists",
      //      BodyStyle = WebMessageBodyStyle.WrappedRequest,
      //      ResponseFormat = WebMessageFormat.Json,
      //      RequestFormat = WebMessageFormat.Json)]
      //StreamData GetAllPlayLists();

      [OperationContract]
      [WebGet(
            UriTemplate = "GetPlayListLoadHistory",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      PlayListLoadHistory GetPlayListLoadHistory();

      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "LoadSavedPlayList?name={playListName}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void LoadSavedPlayList(string playListName);

      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SaveCurrentPlayList?name={playListName}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SaveCurrentPlayList(string playListName);
      #endregion

      #region play mode
      /// <summary>
      /// Get current play mode, karaoke or ordered replay, or random replay
      /// </summary>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetPlayMode",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      PlayMode GetPlayMode();

      /// <summary>
      /// Set play mode to 
      /// </summary>
      /// <param name="mode"></param>
      [OperationContract]
      [WebInvoke(
            Method = "Post",
            UriTemplate = "SetPlayMode",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetPlayMode(PlayMode mode);

      /// <summary>
      /// Set play mode to 
      /// </summary>
      /// <param name="mode"></param>
      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "SetPlayMode?mode={mode}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetPlayModeLite(string mode);
      #endregion

      #region settings
      /// <summary>
      /// Get application setting
      /// </summary>
      /// <returns></returns>
      [OperationContract]
      [WebGet(
           UriTemplate = "GetSettings",
           BodyStyle = WebMessageBodyStyle.WrappedRequest,
           ResponseFormat = WebMessageFormat.Json,
           RequestFormat = WebMessageFormat.Json)]
      Configuration GetSettings();

      /// <summary>
      /// Set application setting
      /// </summary>
      /// <param name="setting"></param>
      [OperationContract]
      [WebInvoke(
            Method = "POST",
            UriTemplate = "SetSettings",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void SetSettings(Configuration setting);
      #endregion

      #region events
      ///// <summary>
      ///// subscribe events from server
      ///// </summary>
      //[OperationContract]
      //void SubscribeEvents();

      ///// <summary>
      ///// unsubscribe events from server
      ///// </summary>
      //[OperationContract]
      //void UnsubscribeEvents();
      #endregion

      #region get search options
      /// <summary>
      /// Get all available languages
      /// </summary>
      /// <returns>Dictionary index by short name, e.g. (zh-hans, 国语)</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllLanguages",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<string, string> GetAllLanguages();

      /// <summary>
      /// Get all available ktv types
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllKTVTypes",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<Guid, string> GetAllKTVTypes();

      /// <summary>
      /// Get all available ktv tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllKTVTags",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<Guid, string> GetAllKTVTags();

      /// <summary>
      /// Get all available singer tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllSingerTags",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<Guid, string> GetAllSingerTags();

      /// <summary>
      /// Get all available MediaClip tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllMediaClipTags",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<Guid, string> GetAllMediaClipTags();

      /// <summary>
      /// Get all available MyPerformance tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      [OperationContract]
      [WebGet(
            UriTemplate = "GetAllMyPerformanceTags",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      Dictionary<Guid, string> GetAllMyPerformanceTags();

      #endregion

      #region search
      [OperationContract]
      [WebInvoke(UriTemplate = "FindKTVs",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<KTVContract> FindKTVs(KTVSearchSetting searchSetting);

      [OperationContract]
      [WebInvoke(UriTemplate = "FindSingers",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<SingerContract> FindSingers(SingerSearchSetting searchSetting);

      [OperationContract]
      [WebInvoke(UriTemplate = "FindMediaClips",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<MediaClipContract> FindMediaClips(MediaClipSearchSetting searchSetting);

      [OperationContract]
      [WebInvoke(UriTemplate = "FindMyPerformances",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<MyPerformanceContract> FindMyPerformances(MyPerformanceSearchSetting searchSetting);
      #endregion

      #region search - Lite
      /// <summary>
      /// return a list of song with singer name appended
      /// </summary>
      /// <param name="filterString">sample: filter=singerA&ResultStartIndex=10&MaxResultCount=20</param>
      /// <returns>array of SID::songname::singername</returns>
      [OperationContract]
      [WebGet(UriTemplate = "FindKTVsLite/{filterString}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<KTVContractLite> FindKTVsLite(string filterString);

      [OperationContract]
      [WebGet(UriTemplate = "FindSingersLite/{filterString}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<SingerContractLite> FindSingersLite(string filterString);

      [OperationContract]
      [WebGet(UriTemplate = "FindMediaClipsLite/{filterString}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<MediaClipContractLite> FindMediaClipsLite(string filterString);

      [OperationContract]
      [WebGet(UriTemplate = "FindMyPerformancesLite/{filterString}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      List<MyPerformanceContractLite> FindMyPerformancesLite(string filterString);
      #endregion

      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "ChangeRandomPlayEnabled?IsEnabled={isEnabled}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ChangeRandomPlayEnabled(bool isEnabled);

      [OperationContract]
      [WebInvoke(
            Method = "GET",
            UriTemplate = "ChangePlayAccAudio4RandomAddedSong?DefaultToAcc={defaultToAcc}",
            BodyStyle = WebMessageBodyStyle.WrappedRequest,
            ResponseFormat = WebMessageFormat.Json,
            RequestFormat = WebMessageFormat.Json)]
      void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc);
   }
}