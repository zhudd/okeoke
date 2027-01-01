using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   class LRCContract
   {
      [DataMember]
      public string SongName { get; set; }

      [DataMember]
      public string SingerName { get; set; }

      [DataMember]
      public string LRC { get; set; }
   }
}
