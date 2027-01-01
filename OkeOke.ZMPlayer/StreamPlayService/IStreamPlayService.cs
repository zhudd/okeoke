using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.ServiceModel;
using OkeOke.ZMPlayer;

namespace OkeOke.ZMPlayer
{
   [ServiceContract()]
   public interface IStreamPlayService
   {
      /// <summary>
      /// play item with id
      /// </summary>
      /// <param name="id"></param>
      [OperationContract]
      void Play(
         Guid id,
         string hostName, 
         int port, 
         string playerArgs,
         MediaInfo mediaInfo, 
         double position,
         int? selectedChannel,
         int? selectedTrack,
         AudioFilters filters,
         bool removeVocal);

      [OperationContract]
      void PausePlay(bool paused);

      [OperationContract]
      void Stop();

      [OperationContract]
      void Mute(bool muteOn);

      [OperationContract]
      void SetVolume(double volume);

      [OperationContract]
      void Seek(double position);

      [OperationContract]
      void Replay(AudioFilters audioFilters, double? position);

      [OperationContract]
      double GetPosition();

      [OperationContract]
      void Shutdown();

      [OperationContract]
      PlayerCondition GetPlayerCondition();

      [OperationContract]
      void ShowMessage(string message, bool autoHide, bool isShort);

      [OperationContract]
      void TestConnection(string httpHost, int httpPort, out int code, out string errorMessage);
   }
}
