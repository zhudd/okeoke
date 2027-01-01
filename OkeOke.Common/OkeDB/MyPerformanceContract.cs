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
   public class MyPerformanceContract
   {
      [DataMember] public  System.Guid ID { get; set; }

      [DataMember] public  System.Nullable<System.Guid> OkerID { get; set; }

      /// <summary>
      /// Name of user, the property is used for remote client, local process should be able to get the name from OkerID
      /// </summary>
      [DataMember] public string OkerName { get; set; }

      [DataMember] public  System.Guid KTVID { get; set; }

      /// <summary>
      /// Name of KTV, the property is used for remote client, local process should be able to get the name from KTVID
      /// </summary>
      [DataMember] public string KTVName { get; set; }

      [DataMember] public string OriginalSingerName { get; set; }

      [DataMember] public  System.Nullable<float> Length { get; set; }

      [DataMember] public  string Path { get; set; }

      [DataMember] public  System.DateTime DateRecorded { get; set; }

      [DataMember] public  bool Uploaded { get; set; }

      [DataMember] public  string Url { get; set; }

      [DataMember] public  System.Nullable<byte> Rating { get; set; }

      [DataMember] public  string Note { get; set; }

      [DataMember] public  System.Nullable<int> HitCount { get; set; }

      [DataMember] public  System.Nullable<System.DateTime> DateLastHit { get; set; }

      [DataMember] public string VideoPath { get; set; }

#if !SILVERLIGHT
      public MyPerformanceContract(MyPerformance myPerf)
      {
         ID = myPerf.ID;
         OkerID = myPerf.OkerID;
         KTVID = myPerf.KTVID;
         Length = myPerf.Length;
         Path = myPerf.Path;
         DateRecorded = myPerf.DateRecorded;
         Uploaded = myPerf.Uploaded;
         Url = myPerf.Url;
         Rating = myPerf.Rating;
         Note = myPerf.Note;
         HitCount = myPerf.HitCount;
         DateLastHit = myPerf.DateLastHit;
         VideoPath = myPerf.VideoPath;
      }
#endif
   }
}
