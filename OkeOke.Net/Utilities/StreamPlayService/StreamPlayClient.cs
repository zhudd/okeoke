using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.Net.Utilities;
using OkeOke.Common;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   [System.Diagnostics.DebuggerStepThroughAttribute()]
   [System.CodeDom.Compiler.GeneratedCodeAttribute("System.ServiceModel", "3.0.0.0")]
   partial class StreamPlayClient : System.ServiceModel.ClientBase<IStreamPlayService>, IStreamPlayService
   {

      public StreamPlayClient()
      {
      }

      public StreamPlayClient(string endpointConfigurationName) :
         base(endpointConfigurationName)
      {
      }

      public StreamPlayClient(string endpointConfigurationName, string remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public StreamPlayClient(string endpointConfigurationName, System.ServiceModel.EndpointAddress remoteAddress) :
         base(endpointConfigurationName, remoteAddress)
      {
      }

      public StreamPlayClient(System.ServiceModel.Channels.Binding binding, System.ServiceModel.EndpointAddress remoteAddress) :
         base(binding, remoteAddress)
      {
      }

      public void Play(
         Guid id,
         string hostName,
         int port,
         string playerArgs,
         MediaInfo mediaInfo,
         double position,
         int? selectedChannel,
         int? selectedTrack,
         AudioFilters filters,
         bool removeVocal)
      {
         base.Channel.Play(id, hostName, port, playerArgs, mediaInfo, position, selectedChannel, selectedTrack, filters, removeVocal);
      }

      public void PausePlay(bool paused)
      {
         base.Channel.PausePlay(paused);
      }

      public void Mute(bool muteOn)
      {
         base.Channel.Mute(muteOn);
      }

      public void SetVolume(double volume)
      {
         base.Channel.SetVolume(volume);
      }

      public void Seek(double position)
      {
         base.Channel.Seek(position);
      }

      public void Replay(AudioFilters audioFilters, double? position)
      {
         base.Channel.Replay(audioFilters, position);
      }

      public double GetPosition()
      {
         return base.Channel.GetPosition();
      }

      public void Shutdown()
      {
         base.Channel.Shutdown();
      }

      public PlayerCondition GetPlayerCondition()
      {
         return base.Channel.GetPlayerCondition();
      }

      public void Stop()
      {
         base.Channel.Stop();
      }

      public void TestConnection(string httpHost, int httpPort, out int code, out string errorMessage)
      {
         base.Channel.TestConnection(httpHost, httpPort, out code, out errorMessage);
      }

      public void ShowMessage(string message, bool autoHide, bool isShort)
      {
         base.Channel.ShowMessage(message, autoHide, isShort);
      }

   }
}
