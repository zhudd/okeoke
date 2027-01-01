using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class KTVSearchSetting : SearchSettingBase
   {      
      /// <summary>
      /// Selected singer tag's ID
      /// </summary>
      [DataMember]
      public Guid? SingerTag { get; set; }

      /// <summary>
      /// Selected singer's ID
      /// </summary>
      [DataMember]
      public Guid? Singer { get; set; }

      /// <summary>
      /// Selected KTV type's ID
      /// </summary>
      [DataMember]
      public Guid? Type { get; set; }

      /// <summary>
      /// Selected Singer type, refer to SingerType enum
      /// </summary>
      [DataMember]
      public int? SingerType { get; set; }

      /// <summary>
      /// Selected language, short name, e.g., zh-hans
      /// </summary>
      [DataMember]
      public string Language { get; set; }

      public KTVSearchSetting(KTVSearchOption option)
         : base(option as BaseSearchOption)
      {
         if (option.SelectedSingerType == null)
            SingerType = null;
         else
            SingerType = (int)(option.SelectedSingerType.Value.Value);

         if (option.SelectedSinger == null)
            Singer = null;
         else
            Singer = option.SelectedSinger.ID;

         if (option.SelectedSingerTag == null)
            SingerTag = null;
         else
            SingerTag = option.SelectedSingerTag.ID;

         if (option.SelectedKTVType == null)
            Type = null;
         else
            Type = option.SelectedKTVType.ID;

         if (option.SelectedLanguage == null)
            Language = null;
         else
            Language = option.SelectedLanguage.Value.Key;
      }
   }
}
