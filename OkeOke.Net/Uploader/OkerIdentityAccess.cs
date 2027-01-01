using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Net
{
   public class OkerIdentityAccess
   {
      public static Dictionary<Guid, OkerIdentity> Identities { get; set; }

      static OkerIdentityAccess()
      {
         Identities = new Dictionary<Guid, OkerIdentity>();
      }
   }

}
