using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.Runtime.Serialization;

namespace OkeOke.Common
{
   [DataContract]
   public class DBUpdate
   {
      [DataMember]
      public List<KTVContract> UpdatedKTVs { get; private set; }

      [DataMember]
      public List<MyPerformanceContract> UpdatedMyPerformances { get; private set; }

      [DataMember]
      public List<MediaClipContract> UpdatedMediaClips { get; private set; }

      [DataMember]
      public List<SingerContract> UpdatedSingers { get; private set; }

      public DBUpdate()
      {
         UpdatedKTVs = new List<KTVContract>();
         UpdatedMediaClips = new List<MediaClipContract>();
         UpdatedMyPerformances = new List<MyPerformanceContract>();
         UpdatedSingers = new List<SingerContract>();
      }

      public void ClearAll()
      {
         UpdatedKTVs.Clear();
         UpdatedMediaClips.Clear();
         UpdatedMyPerformances.Clear();
         UpdatedSingers.Clear();
      }

      public bool HasUpdate()
      {
         return UpdatedKTVs.Count > 0 ||
            UpdatedMediaClips.Count > 0 ||
            UpdatedMyPerformances.Count > 0 ||
            UpdatedSingers.Count > 0;
      }
   }
}
