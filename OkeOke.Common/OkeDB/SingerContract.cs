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
   public class SingerContract
   {
      [DataMember] public  System.Guid ID { get; set; }

      [DataMember] public  string Name { get; set; }

      [DataMember] public  string Alias { get; set; }

      [DataMember] public  System.Nullable<byte> Type { get; set; }

      [DataMember] public  string Acronym { get; set; }

      [DataMember] public  string Note { get; set; }

      [DataMember] public  System.Nullable<bool> Modified { get; set; }

      [DataMember] public  System.Nullable<int> Version { get; set; }

#if !SILVERLIGHT
      public SingerContract(Singer singer)
      {
         ID = singer.ID;
         Name = singer.Name;
         Alias = singer.Alias;
         Type = singer.Type;
         Acronym = singer.Acronym;
         Note = singer.Note;
         Modified = singer.Modified;
         Version = singer.Version;
      }
#endif
   }
}
