using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.DataModel
{
   class SearchOption
   {
      #region properties
      public SearchType SelectedSearchType;

      public string FilterString = null;

      public int? SelectedNameLetterCount = null;

      public Guid? SelectedTagID = null;

      public SelectedKTVSearchOption KTVSearchOption = null;

      public SelectedKTVNameSearchOption KTVNameSearchOption = null;

      public SelectedSingerSearchOption SingerSearchOption = null;

      //public SelectedMediaClipSearchOption MediaClipSearchOption = null;

      //public SelectedMyPerformanceSearchOption MyPerformanceSearchOption = null;

      public int ResultStartIndex = 0;

      public string Summary { get; set; }
      #endregion

      public SearchOption(Search search)
      {
         StringBuilder summaryBuilder = new StringBuilder();

         SelectedSearchType = search.SelectedSearchType.Key;
         summaryBuilder.AppendFormat("{0} ", search.SelectedSearchType.Value);
         FilterString = search.FilterString;
         if(!string.IsNullOrEmpty(FilterString))
            summaryBuilder.AppendFormat("'{0}' ", FilterString);

         SelectedNameLetterCount = search.SelectedNameLetterCount;
         if (SelectedNameLetterCount != null)
         {
            if(SelectedNameLetterCount > 8)
               summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_LetterCount, Properties.Resources.N_Letter8More);
            else
               summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_LetterCount, SelectedNameLetterCount);
         }

         switch (search.SelectedSearchType.Key)
         {
            case SearchType.KTVQuickSearch:
               if (search.KTVSearchOption.SelectedTag == null)
                  SelectedTagID = null;
               else
               {
                  SelectedTagID = search.KTVSearchOption.SelectedTag.ID;
                  summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Tag, search.KTVSearchOption.SelectedTag.Name);
               }
               string ktvSummary = null;
               KTVSearchOption = new SelectedKTVSearchOption(search.KTVSearchOption, out ktvSummary);
               if (ktvSummary != null)
                  summaryBuilder.Append(ktvSummary);
               break;
            case SearchType.KTVNameSearch:
               if (search.KTVSearchOption.SelectedTag == null)
                  SelectedTagID = null;
               else
               {
                  SelectedTagID = search.KTVSearchOption.SelectedTag.ID;
                  summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Tag, search.KTVSearchOption.SelectedTag.Name);
               }
               ktvSummary = null;
               KTVNameSearchOption = new SelectedKTVNameSearchOption(search.KTVSearchOption, out ktvSummary);
               if (ktvSummary != null)
                  summaryBuilder.Append(ktvSummary);
               break;
            case SearchType.Singer:
               if (search.SingerSearchOption.SelectedTag == null)
                  SelectedTagID = null;
               else
               {
                  SelectedTagID = search.SingerSearchOption.SelectedTag.ID;
                  summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Tag, search.SingerSearchOption.SelectedTag.Name);
               }
               string singerSummary = null;
               SingerSearchOption = new SelectedSingerSearchOption(search.SingerSearchOption, out singerSummary);
               if (singerSummary != null)
                  summaryBuilder.Append(singerSummary);
               break;
            case SearchType.MyPerformance:
               if (search.MyPerformanceSearchOption.SelectedTag == null)
                  SelectedTagID = null;
               else
               {
                  SelectedTagID = search.MyPerformanceSearchOption.SelectedTag.ID;
                  summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Tag, search.MyPerformanceSearchOption.SelectedTag.Name);
               }
               break;
            case SearchType.MediaClip:
               if (search.MediaClipSearchOption.SelectedTag == null)
                  SelectedTagID = null;
               else
               {
                  SelectedTagID = search.MediaClipSearchOption.SelectedTag.ID;
                  summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Tag, search.MediaClipSearchOption.SelectedTag.Name);
               }
               break;
         }

         Summary = summaryBuilder.ToString();
      }

      public void Restore(Search search)
      {
         search.CancelSearchOptionChangedEvent = true;

         search.SelectedSearchType = search.SearchTypes.First(t => t.Key == SelectedSearchType);

         search.FilterString = FilterString;
         search.SelectedNameLetterCount = SelectedNameLetterCount;

         switch (search.SelectedSearchType.Key)
         {
            case SearchType.KTVQuickSearch:
               search.KTVSearchOption.SelectedTag = SelectedTagID == null? null:
                   StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t=>t.ID == SelectedTagID.Value);
               KTVSearchOption.Restore(search.KTVSearchOption);
               break;
            case SearchType.KTVNameSearch:
               search.KTVSearchOption.SelectedTag = SelectedTagID == null ? null :
                   StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == SelectedTagID.Value);
               KTVNameSearchOption.Restore(search.KTVNameSearchOption);
               break;
            case SearchType.Singer:
               search.SingerSearchOption.SelectedTag = SelectedTagID == null ? null :
                   StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == SelectedTagID.Value);

               //force to trigger SelectedSinger2SearchTypeVisibilityConverter
               Singer s = search.KTVSearchOption.SelectedSinger;
               if (s == null)
                  search.KTVSearchOption.SelectedSinger = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault();
               else
                  search.KTVSearchOption.SelectedSinger = null;
               search.KTVSearchOption.SelectedSinger = s;

               SingerSearchOption.Restore(search.SingerSearchOption);
               break;
            case SearchType.MyPerformance:
               search.MyPerformanceSearchOption.SelectedTag = SelectedTagID == null ? null :
                   StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == SelectedTagID.Value);
               break;
            case SearchType.MediaClip:
               search.MediaClipSearchOption.SelectedTag = SelectedTagID == null ? null :
                   StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == SelectedTagID.Value);
               break;
         }

         search.CancelSearchOptionChangedEvent = false;

         //force to refresh list
         //hack
         Execute.OnUIThread(() =>
         {
            StaticAccessor.KTVRoom.searchOptionPanel.FilterString = FilterString;
         });
      }

      public override bool Equals(object obj)
      {
         SearchOption compared = obj as SearchOption;
         if (compared == null)
            return false;

         if (this.FilterString != compared.FilterString ||
             this.SelectedNameLetterCount != compared.SelectedNameLetterCount ||
            this.SelectedSearchType != compared.SelectedSearchType ||
            this.SelectedTagID != compared.SelectedTagID)
            return false;

         if ((this.KTVSearchOption == null) != (compared.KTVSearchOption == null))
            return false;

         if (this.KTVSearchOption != null && !this.KTVSearchOption.Equals(compared.KTVSearchOption))
            return false;

         if ((this.SingerSearchOption == null) != (compared.SingerSearchOption == null))
            return false;

         if (this.SingerSearchOption != null && !this.SingerSearchOption.Equals(compared.SingerSearchOption))
            return false;
            

         return true;
      }
   }
}
