using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
#if !SILVERLIGHT
using OkeOke.Common.Data;
#endif

namespace OkeOke.Net
{
   [DataContract]
   public class SavedPlayList
   {     

      [DataMember]
      public DateTime SavedDate { get; set; }

#if !SILVERLIGHT
      [DataMember]
      public List<PlayItem> PlayList { get; set; }

      [DataMember]
      public Oker Oker { get; set; }
#else
      [DataMember]
      public List<PlayItemContract> PlayList { get; set; }
#endif

      [DataMember]
      public int Current { get; set; }

      public SavedPlayList()
      {
#if !SILVERLIGHT
         PlayList = new List<PlayItem>();
#else
         PlayList = new List<PlayItemContract>();
#endif
         SavedDate = DateTime.Now;
         Current = -1;
      }
   }
}
