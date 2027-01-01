using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   /// <summary>
   /// base class for remote search setting
   /// </summary>
   [DataContract]
   public class SearchSettingBase
   {
      [DataMember]
      public string FilterString { get; set; }

      /// <summary>
      /// Selected number of words in singer name
      /// </summary>
      [DataMember]
      public int? WordCount { get; set; }


      /// <summary>
      /// Selected tag's ID
      /// </summary>
      [DataMember]
      public Guid? Tag { get; set; }

      /// <summary>
      /// Start index of search results, used for paging
      /// </summary>
      [DataMember]
      public int ResultStartIndex { get; set; }

      /// <summary>
      /// maximum number of return results, default to 20
      /// </summary>
      [DataMember]
      public int MaxResultCount { get; set; }

      public SearchSettingBase()
      {
         ResultStartIndex = 0;

         //default to 20
         MaxResultCount = 20;
      }

      public SearchSettingBase(BaseSearchOption option) : this()
      {
         this.FilterString = option.CachedFilterString;
         if (option.SelectedTag == null)
            this.Tag = null;
         else
            this.Tag = option.SelectedTag.ID;
         if (option.CachedSelectedNameLetterCount == null)
            this.WordCount = null;
         else
            this.WordCount = option.CachedSelectedNameLetterCount.Value;
      }
   }
}
