using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.Net.Utilities;
using OkeOke.Common;

namespace OkeOke.Net
{
   [ServiceContract()]
   interface IAirRemoteService
   {
      [OperationContract]
      string HelloWorld(string name);

      [OperationContract]
      StreamData DownloadMyOkeDB();

      [OperationContract]
      List<PlayItem> GetPlayList(out int current);

      [OperationContract]
      void ReloadPlayList(List<PlayItem> items);

      [OperationContract]
      void AddToPlayList(List<PlayItem> items, out string errorMessage);

      [OperationContract]
      void PlayListAction(ShortcutAction action, PlayItem playItem);

      [OperationContract]
      AudioFilterSetting GetAudioFilter(out string filterName);

      [OperationContract]
      Dictionary<string, AudioFilterSetting> GetExistingAudioFilters();

      [OperationContract]
      void ApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save);

      [OperationContract]
      void SaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName);

      [OperationContract]
      void SetReplayPosition(double position);

      [OperationContract]
      void SetVolume(double volume);

      [OperationContract]
      void SetOriginalAudioVolume(double volume);

      [OperationContract]
      void SetSoundEffectVolume(double position);

      [OperationContract]
      void ApplySoundEffect(string effectName);

      [OperationContract]
      StreamData GetAllPlayLists();

      [OperationContract]
      PlayListLoadHistory GetPlayListLoadHistory();

      [OperationContract]
      void LoadSavedPlayList(string playListName);

      [OperationContract]
      void SaveCurrentPlayList(string playListName);

      [OperationContract]
      PlayMode GetPlayMode();

      [OperationContract]
      void SetPlayMode(PlayMode mode);

      [OperationContract]
      Configuration GetSettings();

      [OperationContract]
      void SetSettings(Configuration setting);

      [OperationContract]
      ControlStatus GetControlStatus(Guid systemID);

      [OperationContract]
      DBUpdate GetDBUpdate(Guid systemID);

      [OperationContract]
      void ShowMessage(string message);

      [OperationContract]
      void ChangeRandomPlayEnabled(bool isEnabled);

      [OperationContract]
      void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc);
   }
}
