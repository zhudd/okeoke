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
   public class KTVTypeContract
   {
      [DataMember] public  System.Guid ID { get; set; }

      [DataMember] public  string Name { get; set; }

      [DataMember] public  string Culture { get; set; }

      [DataMember] public  Guid? OkerID { get; set; }

      [DataMember] public  int Type { get; set; }

#if !SILVERLIGHT
      public KTVTypeContract(KTVType ktvType)
      {
         ID = ktvType.ID;
         Name = ktvType.Name;
      }
#endif
   }
}
