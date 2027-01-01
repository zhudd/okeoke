using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class MediaClipSearchSetting : SearchSettingBase
   {
      public MediaClipSearchSetting(MediaClipSearchOption option)
         : base(option as BaseSearchOption)
      {
      }
   }
}
