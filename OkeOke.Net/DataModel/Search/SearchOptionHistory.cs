using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common;

namespace OkeOke.Net.DataModel
{
   class SearchOptionHistory : NotifyPropertyChangedBase
   {
      const int MaxHistoryLength = 20;
      //public Stack<SearchOption> PreviousSearches;
      //public Stack<SearchOption> NextSearches;

      public ObservableCollection<SearchOption> PreviousSearchList { get; set; }
      public ObservableCollection<SearchOption> NextSearchList { get; set; }

      private List<SearchOption> _previousSearchListBuffer;
      private List<SearchOption> _nextSearchListBuffer;

      public SearchOption CurrentSearch;

      public bool CanGoBack
      {
         get
         {
            return PreviousSearchList.Count > 0;
         }
      }

      public bool CanGoNext
      {
         get
         {
            return NextSearchList.Count > 0;
         }
      }

      public static SearchOptionHistory Instance = new SearchOptionHistory();

      public SearchOptionHistory()
      {
         //PreviousSearches = new Stack<SearchOption>();
         //NextSearches = new Stack<SearchOption>();

         PreviousSearchList = new ObservableCollection<SearchOption>();
         NextSearchList = new ObservableCollection<SearchOption>();

         _previousSearchListBuffer = new List<SearchOption>();
         _nextSearchListBuffer = new List<SearchOption>();

         CurrentSearch = null;
      }

      public void GoBack()
      {
         if (PreviousSearchList.Count == 0)
         {
            throw new Exception("No previous search found.");
         }

         UpdateStartIndex();

         //NextSearches.Push(CurrentSearch);
         //CurrentSearch = PreviousSearches.Pop();

         NextSearchList.Insert(0, CurrentSearch);
         CurrentSearch = PreviousSearchList[0];
         PreviousSearchList.RemoveAt(0);

         UpdateBuffer();

         CurrentSearch.Restore(Search.Instance);
         
         NotifyOfPropertyChange("CanGoBack");
         NotifyOfPropertyChange("CanGoNext");
      }

      public void GoNext()
      {
         if (NextSearchList.Count == 0)
         {
            throw new Exception("No next search found.");
         }

         //PreviousSearches.Push(CurrentSearch);
         //CurrentSearch = NextSearches.Pop();

         UpdateStartIndex();

         PreviousSearchList.Insert(0, CurrentSearch);
         CurrentSearch = NextSearchList[0];
         NextSearchList.RemoveAt(0);

         UpdateBuffer();

         CurrentSearch.Restore(Search.Instance);
         
         NotifyOfPropertyChange("CanGoBack");
         NotifyOfPropertyChange("CanGoNext");
      }

      public void GoTo(SearchOption option)
      {
         if (CurrentSearch != null)
         {
            UpdateStartIndex();
            NextSearchList.Insert(0, CurrentSearch);
         }

         int index = GetIndex(NextSearchList, option);

         if (index >= 0)
         {
            while (NextSearchList[0] != option)
            {
               PreviousSearchList.Insert(0, NextSearchList[0]);
               NextSearchList.RemoveAt(0);
            }
            CurrentSearch = NextSearchList[0];
            NextSearchList.RemoveAt(0);
         }
         else
         {
            index = GetIndex(PreviousSearchList, option);
            if (index >= 0)
            {
               while (PreviousSearchList[0] != option)
               {
                  NextSearchList.Insert(0, PreviousSearchList[0]);
                  PreviousSearchList.RemoveAt(0);
               }
               CurrentSearch = PreviousSearchList[0];
               PreviousSearchList.RemoveAt(0);
            }
            else
            {
               throw new Exception("No search found.");
            }
         }

         UpdateBuffer();

         CurrentSearch.Restore(Search.Instance);

         NotifyOfPropertyChange("CanGoBack");
         NotifyOfPropertyChange("CanGoNext");
      }

      public void UpdateCurrent()
      {
         if (CurrentSearch != null)
         {
            UpdateStartIndex();
            PreviousSearchList.Insert(0, CurrentSearch);
            // PreviousSearches.Push(CurrentSearch);
         }

         //if (NextSearches.Count > 0)
         //   NextSearches.Clear();
         NextSearchList.Clear();
         _nextSearchListBuffer.Clear();

         UpdateBuffer();

         CurrentSearch = new SearchOption(Search.Instance);

         NotifyOfPropertyChange("CanGoBack");
         NotifyOfPropertyChange("CanGoNext");
      }

      private void UpdateStartIndex()
      {
         if (CurrentSearch != null)
         {
            switch (CurrentSearch.SelectedSearchType)
            {
               case SearchType.KTVQuickSearch:
                  CurrentSearch.ResultStartIndex = KTVSearchResult.Instance.ShowRecordStart;
                  break;
               case SearchType.KTVNameSearch:
                  CurrentSearch.ResultStartIndex = KTVNameSearchResult.Instance.ShowRecordStart;
                  break;
               case SearchType.Singer:
                  CurrentSearch.ResultStartIndex = SingerSearchResult.Instance.ShowRecordStart;
                  break;
               case SearchType.MediaClip:
                  CurrentSearch.ResultStartIndex = MediaClipSearchResult.Instance.ShowRecordStart;
                  break;
               case SearchType.MyPerformance:
                  CurrentSearch.ResultStartIndex = MyPerformanceSearchResult.Instance.ShowRecordStart;
                  break;
            }
         }
      }

      private void UpdateBuffer()
      {
         if (PreviousSearchList.Count > MaxHistoryLength)
         {
            List<SearchOption> overflows = PreviousSearchList.Skip(MaxHistoryLength).ToList();
            for (int i = 0; i < overflows.Count; i++)
               PreviousSearchList.RemoveAt(MaxHistoryLength) ;
            overflows.ForEach(o => _previousSearchListBuffer.Insert(0, o));
         }

         if (PreviousSearchList.Count < MaxHistoryLength && _previousSearchListBuffer.Count > 0)
         {
            int count = Math.Min(MaxHistoryLength - PreviousSearchList.Count, _previousSearchListBuffer.Count);

            List<SearchOption> overflows = _previousSearchListBuffer.Take(count).ToList();
            _previousSearchListBuffer.RemoveRange(0, count);
            overflows.ForEach(o => PreviousSearchList.Add(o));
         }

         if (NextSearchList.Count > MaxHistoryLength)
         {
            List<SearchOption> overflows = NextSearchList.Skip(MaxHistoryLength).ToList();
            for (int i = 0; i < overflows.Count; i++)
               NextSearchList.RemoveAt(MaxHistoryLength);
            overflows.ForEach(o => _nextSearchListBuffer.Insert(0, o));
         }

         if (NextSearchList.Count < MaxHistoryLength && _nextSearchListBuffer.Count > 0)
         {
            int count = Math.Min(MaxHistoryLength - NextSearchList.Count, _nextSearchListBuffer.Count);

            List<SearchOption> overflows = _nextSearchListBuffer.Take(count).ToList();
            _nextSearchListBuffer.RemoveRange(0, count);
            overflows.ForEach(o => NextSearchList.Add(o));
         }
      }

      private int GetIndex(ObservableCollection<SearchOption> list, SearchOption option)
      {
         int hash = option.GetHashCode();

         for (int i = 0; i < list.Count; i++)
         {
            if (list[i].GetHashCode() == hash)
               return i;
         }

         return -1;
      }
   }
}
