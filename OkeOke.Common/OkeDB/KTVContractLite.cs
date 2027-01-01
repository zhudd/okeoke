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
   public class KTVContractLite
   {
      [DataMember] public  int SID { get; set; }

      [DataMember] public string SongName  { get; set; } 

      /// <summary>
      /// Name of singer, the property is used for remote client, local process should be able to get the name from SingerID
      /// </summary>
      [DataMember] public  string SingerName { get; set; }

      [DataMember] public  System.Nullable<float> Length { get; set; }
       

#if !SILVERLIGHT
      public KTVContractLite(KTVContract ktv)
      {
         SID = ktv.SID;
         SongName = ktv.SongName;
         Length = ktv.Length;
         SingerName = ktv.SingerName;
      }
#endif
   }
}
