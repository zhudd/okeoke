using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Net
{
   public class OkerIdentity
   {
      public string Name { get; set; }

      public string Email { get; set; }

      public Guid SaltedPassword { get; set; }

      public bool IsRemainLogin { get; set; }
   }
}
