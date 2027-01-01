using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.ZMPlayer
{
   [DataContract]
   public class MediaInfo
   {
      [DataMember]
      public int? AidOrg { get; set; }

      [DataMember]
      public int? AidAcc { get; set; }

      [DataMember]
      public int? Height { get; set; }

      [DataMember]
      public int? Width { get; set; }

      [DataMember]
      public float? Duration { get; set; }

      [DataMember]
      public float? VolumeAdjust { get; set; }

      [DataMember]
      public float? FrameRate { get; set; }

      [DataMember]
      public List<int> AudioTracks { get; set; }

      [DataMember]
      public string Codec { get; set; }

      [DataMember]
      public string Path { get; set; }

      [DataMember]
      public int ChannelCount { get; set; }

      [DataMember]
      public string Note { get; set; }

      public MediaInfo()
      {
         Height = null;
         Width = null;
         Duration = null;
         AudioTracks = new List<int>();
         Path = null;
         Codec = null;
         VolumeAdjust = null;
         FrameRate = null;
      }

      public bool CanPlay()
      {
         if ((Width.HasValue &&
            Height.HasValue &&
            Width.Value > 0 &&
            Height.Value > 0) ||
            (Duration.HasValue &&
            Duration.Value > 0))
         {
            return true;
         }

         return false;
      }
   }
}
