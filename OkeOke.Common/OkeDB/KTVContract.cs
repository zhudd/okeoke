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
   public class KTVContract
   {
      [DataMember] public  int SID { get; set; }

      [DataMember] public  System.Nullable<System.Guid> ID { get; set; }

      [DataMember] public  System.Nullable<System.Guid> GUID { get; set; }

      [DataMember]
      public string SongName  { get; set; } 

      [DataMember] public  string SongAcronym { get; set; }

      [DataMember] public  System.Nullable<System.Guid> SingerID { get; set; }

      /// <summary>
      /// Name of singer, the property is used for remote client, local process should be able to get the name from SingerID
      /// </summary>
      [DataMember] public  string SingerName { get; set; }

      [DataMember] public  System.Nullable<System.Guid> Type { get; set; }

      [DataMember] public  string Language { get; set; }

      [DataMember] public  string Codec { get; set; }

      [DataMember] public  System.Nullable<float> Length { get; set; }

      [DataMember] public  System.Nullable<int> Width { get; set; }

      [DataMember] public  System.Nullable<int> Height { get; set; }

      [DataMember] public  System.Nullable<int> AudioTrackNum { get; set; }

      [DataMember] public  System.Nullable<int> AidOrg { get; set; }

      [DataMember] public  System.Nullable<int> AidAcc { get; set; }

      [DataMember] public  System.Nullable<float> VolumeAdjust { get; set; }

      [DataMember] public  System.Nullable<float> AudioDelay { get; set; }

      [DataMember] public  string Path { get; set; }

      [DataMember] public  string Note { get; set; }

      [DataMember] public  System.Nullable<bool> Modified { get; set; }

      [DataMember] public  System.Nullable<byte> Rating { get; set; }

      [DataMember] public  System.Nullable<int> Version { get; set; }

      [DataMember] public  System.Nullable<int> HitCount { get; set; }

      [DataMember] public  System.Nullable<System.DateTime> DateCreated { get; set; }

      [DataMember] public  System.Nullable<System.DateTime> DateLastHit { get; set; }

      [DataMember] public  System.Nullable<float> FPS { get; set; }

      [DataMember] public  string AudioTracks { get; set; }

#if !SILVERLIGHT
      public KTVContract(KTV ktv, bool delaySingerName = false)
      {
         SID = ktv.SID;
         ID = ktv.ID;
         GUID = ktv.GUID;
         SongName = ktv.SongName;
         SongAcronym = ktv.SongAcronym;
         SingerID = ktv.SingerID;
         Type = ktv.Type;
         Language = ktv.Language;
         Codec = ktv.Codec;
         Length = ktv.Length;
         Width = ktv.Width;
         Height = ktv.Height;
         AudioTrackNum = ktv.AudioTrackNum;
         AidOrg = ktv.AidOrg;
         AidAcc = ktv.AidAcc;
         VolumeAdjust = ktv.VolumeAdjust;
         AudioDelay = ktv.AudioDelay;
         Path = ktv.Path;
         Note = ktv.Note;
         Modified = ktv.Modified;
         Rating = ktv.Rating;
         Version = ktv.Version;
         HitCount = ktv.HitCount;
         DateCreated = ktv.DateCreated;
         DateLastHit = ktv.DateLastHit;
         FPS = ktv.FPS;
         AudioTracks = ktv.AudioTracks;
         if (!delaySingerName)
            SingerName = ktv.Singer != null ? ktv.Singer.Name : null;
      }
#endif
   }
}
