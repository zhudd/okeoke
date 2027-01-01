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
   public class SingerContractLite
   {
      [DataMember] public  System.Guid ID { get; set; }

      [DataMember] public  string Name { get; set; }
   
      [DataMember] public  System.Nullable<byte> Type { get; set; }

#if !SILVERLIGHT
      public SingerContractLite(SingerContract singer)
      {
         ID = singer.ID;
         Name = singer.Name;
         Type = singer.Type;
      }
#endif
   }
}
