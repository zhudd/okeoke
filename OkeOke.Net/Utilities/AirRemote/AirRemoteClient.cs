using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.Net.Utilities;
using OkeOke.Common;

namespace OkeOke.Net
{
   //class AirRemoteClient : IDisposable
   //{
   //   public static IAirRemoteService Service { get { return _client; } }

   //   static IAirRemoteService _client;

   //   static RemoteServiceAccessor _serviceAccessor;

   //   public static bool Initialize(out string errorMessage)
   //   {
   //      errorMessage = null;
   //      try
   //      {
   //         // Create a channel factory.
   //         EndpointAddress myEndpoint = new EndpointAddress(StaticAccessor.AirRemoteEndPoint);
   //         ChannelFactory<IAirRemoteService> myChannelFactory = new ChannelFactory<IAirRemoteService>(new NetTcpBinding(), myEndpoint);

   //         // Create a channel.
   //         _client = myChannelFactory.CreateChannel();

   //         _serviceAccessor = new RemoteServiceAccessor();

   //         //test
   //         string s = Test();
   //      }
   //      catch (Exception ex)
   //      {
   //         errorMessage = ex.Message;
   //         return false;
   //      }

   //      if (_client != null)
   //      {
   //         return true;
   //      }
   //      else
   //      {
   //         errorMessage = "Client not ready...";
   //         return false;
   //      }
   //   }

   //   #region IDisposable Members

   //   public void Dispose()
   //   {
   //      if (_client != null)
   //      {
   //         ((IClientChannel)_client).Close();
   //      }
   //   }

   //   static public string Test()
   //   {
   //      return _serviceAccessor.GetService().HelloWorld("");
   //   }

   //   #endregion
   //}

   [System.Diagnostics.DebuggerStepThroughAttribute()]
   [System.CodeDom.Compiler.GeneratedCodeAttribute("System.ServiceModel", "3.0.0.0")]
   partial class AirRemoteClient : System.ServiceModel.ClientBase<IAirRemoteService>, IAirRemoteService
   {

      public AirRemoteClient()
      {
      }

      public AirRemoteClient(string endpointConfigurationName) :
         base(endpointConfigurationName)
      {
      }

      public AirRemoteClient(string endpointConfigurationName, string remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public AirRemoteClient(string endpointConfigurationName, System.ServiceModel.EndpointAddress remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public AirRemoteClient(System.ServiceModel.Channels.Binding binding, System.ServiceModel.EndpointAddress remoteAddress) :
         base(binding, remoteAddress)
      {
      }

      public string HelloWorld(string name)
      {
         return base.Channel.HelloWorld(name);
      }

      public StreamData DownloadMyOkeDB()
      {
         return base.Channel.DownloadMyOkeDB();
      }

      public List<PlayItem> GetPlayList(out int current)
      {
         return base.Channel.GetPlayList(out current);
      }

      public void ReloadPlayList(List<PlayItem> items)
      {
         base.Channel.ReloadPlayList(items);
      }

      public void AddToPlayList(List<PlayItem> items, out string errorMessage)
      {
         base.Channel.AddToPlayList(items, out errorMessage);
      }

      public void PlayListAction(ShortcutAction action, PlayItem playItem)
      {
         base.Channel.PlayListAction(action, playItem);
      }

      public AudioFilterSetting GetAudioFilter(out string filterName)
      {
         return base.Channel.GetAudioFilter(out filterName);
      }

      public Dictionary<string, AudioFilterSetting> GetExistingAudioFilters()
      {
         return base.Channel.GetExistingAudioFilters();
      }

      public void ApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save)
      {
         base.Channel.ApplyAudioFilter(audioFilterSetting, filterName, save);
      }

      public void SaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName)
      {
         base.Channel.SaveAudioFilter(audioFilterSetting, filterName);
      }

      public void SetReplayPosition(double position)
      {
         base.Channel.SetReplayPosition(position);
      }

      public void SetVolume(double volume)
      {
         base.Channel.SetVolume(volume);
      }

      public void SetOriginalAudioVolume(double volume)
      {
         base.Channel.SetOriginalAudioVolume(volume);
      }

      public void SetSoundEffectVolume(double position)
      {
         base.Channel.SetSoundEffectVolume(position);
      }

      public void ApplySoundEffect(string effectName)
      {
         base.Channel.ApplySoundEffect(effectName);
      }

      public StreamData GetAllPlayLists()
      {
         return base.Channel.GetAllPlayLists();
      }

      public void LoadSavedPlayList(string playListName)
      {
         base.Channel.LoadSavedPlayList(playListName);
      }

      public void SaveCurrentPlayList(string playListName)
      {
         base.Channel.SaveCurrentPlayList(playListName);
      }

      public PlayMode GetPlayMode()
      {
         return base.Channel.GetPlayMode();
      }

      public void SetPlayMode(PlayMode mode)
      {
         base.Channel.SetPlayMode(mode);
      }

      public Configuration GetSettings()
      {
         return base.Channel.GetSettings();
      }

      public void SetSettings(Configuration setting)
      {
         base.Channel.SetSettings(setting);
      }

      public ControlStatus GetControlStatus(Guid systemID)
      {
         return base.Channel.GetControlStatus(systemID);
      }

      public DBUpdate GetDBUpdate(Guid systemID)
      {
         return base.Channel.GetDBUpdate(systemID);
      }

      public PlayListLoadHistory GetPlayListLoadHistory()
      {
         return base.Channel.GetPlayListLoadHistory();
      }

      public void ShowMessage(string message)
      {
         base.Channel.ShowMessage(message);
      }

      public void ChangeRandomPlayEnabled(bool isEnabled)
      {
         base.Channel.ChangeRandomPlayEnabled(isEnabled);
      }

      public void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc)
      {
         base.Channel.ChangePlayAccAudio4RandomAddedSong(defaultToAcc);
      }
   }
}
