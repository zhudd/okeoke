using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;

namespace OkeOke.Net
{
   class SearchResult<T> : NotifyPropertyChangedBase
   {
      public int MaxSearchResults = 200;
      public int DefaultMaxSearchResults = 200;

      public SearchResult<T> Self
      {
         get { return this; }
      }

      public int ShowRecordStart
      {
         get { return _showRecordStart; }
         set
         {
            if (value > TotalResultCount)
               return;

            if (value <= 0 && _showRecordStart == 1 && TotalResultCount > 0)
               return;

            _showRecordStart = value;
            if (_showRecordStart < 1)
               _showRecordStart = 1;
            if (TotalResultCount == 0)
            {
               _showRecordStart = 0;
               _showRecordEnd = 0;
            }
            else
            {
               if (_showRecordStart > TotalResultCount)
                  _showRecordStart = TotalResultCount - 1;
               int newEnd = _showRecordStart + _maxResultInPageCount - 1;
               if (newEnd > TotalResultCount)
                  newEnd = TotalResultCount;
               _showRecordEnd = newEnd;
            }

            NotifyOfPropertyChange("ShowRecordStart");
            NotifyOfPropertyChange("ShowRecordEnd");
            ReloadShowResult();
         }
      }
      private int _showRecordStart;

      public int ShowRecordEnd
      {
         get { return _showRecordEnd; }
         set
         {
            if (_showRecordEnd != value)
            {
               _showRecordEnd = value;
               if (_showRecordEnd > TotalResultCount)
                  _showRecordEnd = TotalResultCount;
               NotifyOfPropertyChange("ShowRecordEnd");

               ReloadShowResult();
            }
         }
      }
      private int _showRecordEnd;

      /// <summary>
      /// Flag to indicate there are more results not loaded
      /// </summary>
      public bool MaxResultFound
      {
         get { return _maxResultFound; }
         set
         {
            _maxResultFound = value;
            NotifyOfPropertyChange("MaxResultFound");
         }
      }
      private bool _maxResultFound;

      /// <summary>
      /// Number of all results loaded, capped by MaxSearchResults
      /// </summary>
      public int TotalResultCount
      {
         get { return _totalResultCount; }
         set
         {
            if (_totalResultCount != value)
            {
               _totalResultCount = value;
               NotifyOfPropertyChange("TotalResultCount");
               NotifyOfPropertyChange("MaxResultFound");
            }
         }
      }
      private int _totalResultCount;

      /// <summary>
      /// Number of all possible results
      /// </summary>
      public int AllResultCount
      {
         get { return _allResultCount; }
         set
         {
            if (_allResultCount != value)
            {
               _allResultCount = value;
               NotifyOfPropertyChange("AllResultCount");
               NotifyOfPropertyChange("MaxResultFound");
            }
         }
      }
      private int _allResultCount;

      public int MaxResultInPageCount
      {
         get { return _maxResultInPageCount; }
         set
         {
            if (_maxResultInPageCount != value)
            {
               _maxResultInPageCount = value;
               NotifyOfPropertyChange("MaxResultInPageCount");

               int newEnd = _showRecordStart + _maxResultInPageCount - 1;
               if (newEnd > TotalResultCount)
                  newEnd = TotalResultCount;
               if (_showRecordEnd != newEnd)
               {
                  _showRecordEnd = newEnd;
                  NotifyOfPropertyChange("ShowRecordEnd");
                  ReloadShowResult();
               }
            }
         }
      }
      private int _maxResultInPageCount = 20;

      public ObservableCollection<T> ShowResults { get; set; }

      public IEnumerable<T> Results { get; set; }

      public static SearchResult<T> Instance
      {
         get
         {
            if (_instance == null)
            {
               _instance = new SearchResult<T>();
            }

            return _instance;
         }
      }
      private static SearchResult<T> _instance;

      static SearchResult()
      {
         _instance = new SearchResult<T>();
         _instance.Results = new List<T>();
         _instance.ShowResults = new ObservableCollection<T>();
      }

      private void ReloadShowResult()
      {
         try
         {
            ShowResults.Clear();

            //validate start, end
            if (TotalResultCount == 0)
            {
               _showRecordStart = 0;
               _showRecordEnd = 0;
               return;
            }

            if (_showRecordStart < 1 || _showRecordStart > TotalResultCount)
               _showRecordStart = 1;

            if (_showRecordEnd < 1 || _showRecordEnd > TotalResultCount)
            {
               _showRecordEnd = _showRecordStart + _maxResultInPageCount - 1;
               if (_showRecordEnd > TotalResultCount)
                  _showRecordEnd = TotalResultCount;
            }

            List<T> subset = Results.Skip(_showRecordStart - 1).Take(_showRecordEnd - _showRecordStart + 1).ToList();
            
            for (int i = 0; i < subset.Count; i++)
            {
               ShowResults.Add(subset[i]);
            }            
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#else
            LocalLog.WriteMessage(ex);
#endif
         }
      }
   }
}
