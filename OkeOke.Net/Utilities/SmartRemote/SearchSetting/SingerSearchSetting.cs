using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class SingerSearchSetting : SearchSettingBase
   {  
      /// <summary>
      /// Selected singer type (ref to SingerType enum)
      /// </summary>
      [DataMember]
      public int? Type { get; set; }

      //TODO: singer will have a country setting in the future
      ///// <summary>
      ///// Selected language, short name, e.g., zh-hans
      ///// </summary>
      //[DataMember]
      //public string Language { get; set; }

      public SingerSearchSetting(SingerSearchOption option)
         : base(option as BaseSearchOption)
      {
         if (option.SelectedSingerType == null)
            Type = null;
         else
            Type = (int)(option.SelectedSingerType.Value.Value);
      }
   }
}
