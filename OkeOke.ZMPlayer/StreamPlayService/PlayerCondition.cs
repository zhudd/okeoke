using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.ZMPlayer
{
   [DataContract]
   public class PlayerCondition
   {      
      [DataMember]
      public bool IsPaused { get; set; }

      [DataMember]
      public bool IsMuted { get; set; }

      [DataMember]
      public double CurrentPosition { get; set; }

      [DataMember]
      public double Duration { get; set; }

      [DataMember]
      public double SoundVolume { get; set; }

      [DataMember]
      public bool IsStopped { get; set; }
   }
}
