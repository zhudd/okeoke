using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class PlayListLoadHistory
   {
      [DataMember]
      public Dictionary<string, DateTime> PlayListLoaded { get; set; }

      public PlayListLoadHistory()
      {
         PlayListLoaded = new Dictionary<string, DateTime>();
      }
   }
}
