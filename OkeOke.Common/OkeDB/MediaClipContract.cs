using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
#if !SILVERLIGHT
using OkeOke.Common.Data;
#endif

namespace OkeOke.Common
{
   [DataContract]
   public class MediaClipContract
   {
      [DataMember] public  int SID { get; set; }

      [DataMember] public  System.Nullable<System.Guid> ID { get; set; }

      [DataMember] public  System.Nullable<System.Guid> GUID { get; set; }

      [DataMember] public  string Name { get; set; }

      [DataMember] public  string Alias { get; set; }

      [DataMember] public  System.Nullable<System.DateTime> DateRecorded { get; set; }

      [DataMember] public  string Acronym { get; set; }

      [DataMember] public  System.Nullable<System.Guid> Type { get; set; }

      [DataMember] public  string Language { get; set; }

      [DataMember] public  string Codec { get; set; }

      [DataMember] public  System.Nullable<float> Length { get; set; }

      [DataMember] public  System.Nullable<int> Width { get; set; }

      [DataMember] public  System.Nullable<int> Height { get; set; }

      [DataMember] public  System.Nullable<float> VolumeAdjust { get; set; }

      [DataMember] public  System.Nullable<float> AudioDelay { get; set; }

      [DataMember] public  string Path { get; set; }

      [DataMember] public  string Note { get; set; }

      [DataMember] public  System.Nullable<bool> Modified { get; set; }

      [DataMember] public  System.Nullable<byte> Rating { get; set; }

      [DataMember] public  System.Nullable<int> Version { get; set; }

      [DataMember] public  System.Nullable<int> HitCount { get; set; }

      [DataMember] public  System.Nullable<System.DateTime> DateLastHit { get; set; }

      [DataMember] public  string AudioTracks { get; set; }

#if !SILVERLIGHT
      public MediaClipContract(MediaClip mediaClip)
      {
         SID = mediaClip.SID;
         ID = mediaClip.ID;
         GUID = mediaClip.GUID;
         Name = mediaClip.Name;
         Alias = mediaClip.Alias;
         DateRecorded = mediaClip.DateRecorded;
         Acronym = mediaClip.Acronym;
         Type = mediaClip.Type;
         Language = mediaClip.Language;
         Codec = mediaClip.Codec;
         Length = mediaClip.Length;
         Width = mediaClip.Width;
         Height = mediaClip.Height;
         VolumeAdjust = mediaClip.VolumeAdjust;
         AudioDelay = mediaClip.AudioDelay;
         Path = mediaClip.Path;
         Note = mediaClip.Note;
         Modified = mediaClip.Modified;
         Rating = mediaClip.Rating;
         Version = mediaClip.Version;
         HitCount = mediaClip.HitCount;
         DateLastHit = mediaClip.DateLastHit;
         AudioTracks = mediaClip.AudioTracks;
      }
#endif
   }
}
