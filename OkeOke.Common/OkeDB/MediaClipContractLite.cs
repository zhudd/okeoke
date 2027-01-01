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
   public class MediaClipContractLite
   {
      [DataMember] public  int SID { get; set; }
       
      [DataMember] public  string Name { get; set; }
       
      [DataMember] public  System.Nullable<float> Length { get; set; }

#if !SILVERLIGHT
      public MediaClipContractLite(MediaClipContract mediaClip)
      {
         SID = mediaClip.SID;
         Name = mediaClip.Name;
         Length = mediaClip.Length;
      }
#endif
   }
}
