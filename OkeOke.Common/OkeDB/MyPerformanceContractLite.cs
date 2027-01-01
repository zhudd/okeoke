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
   public class MyPerformanceContractLite
   {
      [DataMember] public  System.Guid ID { get; set; }

      /// <summary>
      /// Name of user, the property is used for remote client, local process should be able to get the name from OkerID
      /// </summary>
      [DataMember] public string OkerName { get; set; }

      /// <summary>
      /// Name of KTV, the property is used for remote client, local process should be able to get the name from KTVID
      /// </summary>
      [DataMember] public string KTVName { get; set; }

      [DataMember] public string OriginalSingerName { get; set; }

#if !SILVERLIGHT
      public MyPerformanceContractLite(MyPerformanceContract myPerf)
      {
         ID = myPerf.ID;
         OkerName = myPerf.OkerName;
         KTVName = myPerf.KTVName;
         OriginalSingerName = myPerf.OriginalSingerName;
      }
#endif
   }
}
