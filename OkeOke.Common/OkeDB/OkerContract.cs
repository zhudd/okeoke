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
   public class OkerContract
   {
      [DataMember] public  System.Guid ID { get; set; }

      [DataMember] public  string Name { get; set; }

      [DataMember]
      public string Email { get; set; }

      [DataMember]
      public bool Active { get; set; }

      [DataMember]
      public bool IsOnline { get; set; }

#if !SILVERLIGHT
      public OkerContract(Oker oker)
      {
         ID = oker.ID;
         Name = oker.Name;
         Email = oker.Email;
         Active = oker.Active;
         IsOnline = oker.IsOnline;
      }
#endif
   }
}
