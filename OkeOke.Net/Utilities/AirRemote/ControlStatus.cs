using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class ControlStatus
   {
      [DataMember]
      public bool IsPlayPauseEnabled { get; set; }
      
      [DataMember]
      public bool IsPaused { get; set; }

      [DataMember]
      public bool IsRecorderEnabled { get; set; }

      [DataMember]
      public bool IsSkipEnabled { get; set; }

      [DataMember]
      public bool IsReplayEnabled { get; set; }

      [DataMember]
      public bool IsSwitchAudioEnabled { get; set; }

      [DataMember]
      public bool IsMuted { get; set; }

      [DataMember]
      public double ReplayPosition { get; set; }

      [DataMember]
      public double ReplayDuration { get; set; }

      [DataMember]
      public bool HasDBUpdate { get; set; }

      [DataMember]
      public double SoundVolume { get; set; }

      [DataMember]
      public double SoundEffectVolume { get; set; }

      [DataMember]
      public double OriginalAudioVolume { get; set; }

      [DataMember]
      public bool IsPlayingOriginal { get; set; }
   }
}
