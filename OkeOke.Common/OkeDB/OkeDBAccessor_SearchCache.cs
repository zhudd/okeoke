using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;

namespace OkeOke.Common
{
   public partial class OkeDBAccessor
   {
      public readonly List<SearchHistory> SearchHistoriesAll = new List<SearchHistory>();

      //public readonly List<SearchHistory> SearchHistoriesKTV = new List<SearchHistory>();

      //public readonly List<SearchHistory> SearchHistoriesSinger = new List<SearchHistory>();

      //public readonly List<SearchHistory> SearchHistoriesMC = new List<SearchHistory>();

      //public readonly List<SearchHistory> SearchHistoriesMP = new List<SearchHistory>();

      public Dictionary<List<string>, List<KTV>> KTVSearchCache = new Dictionary<List<string>, List<KTV>>();

      public void SaveKTVSearchCache(List<string> filters, List<KTV> results)
      {
         List<string> key = filters;
         foreach (var f in KTVSearchCache.Keys)
         { 
            if(MatchFilters(f, filters))
            {
               key = f;
               break;
            }
         }
         KTVSearchCache[key] = results;

         if (KTVSearchCache.Count > 20)
         {
            KTVSearchCache.Remove(KTVSearchCache.Keys.First());
         }
      }

      public bool TryFindKTVSearchCache(List<string> filters, out List<KTV> results)
      {
         results = null;
         foreach (var f in KTVSearchCache.Keys)
         {
            if (IsSubsetFilters(f, filters))
            {
               results = KTVSearchCache[f].ToList();
               return true;
            }
         }
         return false;
      }

      private bool MatchFilters(List<string> filters1, List<string> filters2)
      {
         return false;
      }

      private bool IsSubsetFilters(List<string> filters, List<string> subsetFilters)
      {
         if (filters.Count > subsetFilters.Count)
            return false;

         if (filters.Except(subsetFilters).Count() == 0)
            return true;

         List<string> fExceptSubset = filters.Except(subsetFilters).ToList();
         List<string> fExceptFilters = subsetFilters.Except(filters).ToList();

         foreach (string f in fExceptSubset)
         {
            bool matchFound = false;
            foreach (string sf in fExceptFilters)
            {
               if (sf.StartsWith(f) &&
                  sf.Contains('=') == f.Contains('='))
               {
                  matchFound = true;
                  break;
               }
            }
            if (!matchFound)
               return false;
         }

         return true;
      }

      public void RefreshSearchHistories()
      {
         SearchHistoriesAll.Clear();
         if (CurrentOker != null)
            SearchHistoriesAll.AddRange(Database.SearchHistory.Where(o => o.OkerID == CurrentOker.ID));
         else
            SearchHistoriesAll.AddRange(Database.SearchHistory);
      }

      bool _searchHistoryExceptionWarned = false;
      public void UpdateSearchHistory(string filter, int type)
      {
         try
         {
            if (filter == null)
               return;

            filter = filter.Trim();
            if (string.IsNullOrEmpty(filter))
               return;

            SearchHistory search = SearchHistoriesAll.FirstOrDefault(s => s.Type == type && string.Equals(s.Filter, filter, StringComparison.InvariantCultureIgnoreCase));
            if (search == null)
            {
               search = new SearchHistory() { Oker = CurrentOker, Count = 0, Filter = filter, Type = type, };
               Database.SearchHistory.InsertOnSubmit(search);
               Database.SubmitChanges();
               search = Database.SearchHistory.FirstOrDefault(s => s.Type == type && s.Filter == filter);
               SearchHistoriesAll.Add(search);
            }
            search.Count = search.Count + 1;
            search.DateLastSearch = DateTime.Now;
            Database.SubmitChanges();
         }
         catch (Exception ex)
         {
            if (!_searchHistoryExceptionWarned)
            {
               _searchHistoryExceptionWarned = true;
               ExceptionHandler.HandleException(ex);

               ReloadMyDB();
            }
         }
      }
   }
}
