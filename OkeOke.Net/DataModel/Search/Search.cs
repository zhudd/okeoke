using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common;
using System.Timers;
using System.Diagnostics;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   class Search : NotifyPropertyChangedBase
   {
      public event EventHandler<SearchTypeChangedEventArgs> SearchTypeChanged;

      private System.Timers.Timer _startSearchTimer;

      /// <summary>
      /// flag used to avoid search in case search option cache is being restored
      /// </summary>
      public bool CancelSearchOptionChangedEvent { get; set; }

      public string CachedFilterString { get; set; }

      private BaseSearchOption _currentSearchOption = null;

      public KeyValuePair<SearchType, string> SelectedSearchType 
      {
         get { return _selectedSearchType; }
         set
         {
            lock (this)
            {
               if (_selectedSearchType.Key != value.Key ||
                 _selectedSearchType.Value != value.Value)
               {
                  SearchType previousSearchType = _selectedSearchType.Key;

                  _selectedSearchType = value;
                  switch (value.Key)
                  {
                     case SearchType.KTVQuickSearch:
                        _currentSearchOption = KTVSearchOption;
                        break;
                     case SearchType.KTVNameSearch:
                        _currentSearchOption = KTVNameSearchOption;
                        break;
                     case SearchType.Singer:
                        _currentSearchOption = SingerSearchOption;
                        break;
                     case SearchType.MediaClip:
                        _currentSearchOption = MediaClipSearchOption;
                        break;
                     case SearchType.MyPerformance:
                        _currentSearchOption = MyPerformanceSearchOption;
                        break;
                  }

                  SelectedNameLetterCount = null;
                  _currentSearchOption.ClearOptions();

                  bool resetCancel = !CancelSearchOptionChangedEvent;
                  if (resetCancel)
                  {
                     CancelSearchOptionChangedEvent = true;
                     Debug.WriteLine("CancelSearchOptionChangedEvent == true");
                  }
                  NotifyOfPropertyChange("SelectedSearchType");

                  //this is disabled after version 2.4
                  //reset options
                  //SelectedNameLetterCount = _currentSearchOption.CachedSelectedNameLetterCount;
                  //Filters = _currentSearchOption.CachedFilters;
                  //CachedFilterString = _currentSearchOption.CachedFilterString;

                  if (resetCancel)
                  {
                     CancelSearchOptionChangedEvent = false;
                     Debug.WriteLine("CancelSearchOptionChangedEvent == false");
                  }

                  if (SearchTypeChanged != null &&
                     previousSearchType != _selectedSearchType.Key)
                     SearchTypeChanged(this, new SearchTypeChangedEventArgs()
                     {
                        PreviousSearchType = previousSearchType,
                        CurrentSearchType = _selectedSearchType.Key,
                     });

                  //reset filter
                  FilterString = string.Empty;
               }
            }
         }
      }
      private KeyValuePair<SearchType, string> _selectedSearchType;

      public ObservableCollection<KeyValuePair<SearchType, string>> SearchTypes {get; set;}

      public List<int> NameLetterCounts { get; set; }

      public ObservableCollection<Oker> Okers { get; set; }
      public Oker SelectedOker
      {
         get { return _selectedOker; }
         set 
         {
            _selectedOker = value;
            NotifyOfPropertyChange("SelectedOker");
         }
      }
      private Oker _selectedOker;

      public string FilterString
      {
         get { return _filterString ?? string.Empty; }
         set
         {
            _filterString = value;
            //NotifyOfPropertyChange("FilterString");
            if (_currentSearchOption != null)
               _currentSearchOption.CachedFilterString = value;
         }
      }
      private string _filterString;

      public List<string> Filters
      {
         get 
         {
            if (_filters == null)
               _filters = new List<string>();
            if (_filters.Count == 0)
               _filters.Add("*");

            return _filters; 
         }
         set
         {
            bool filtersChanged = false;
            if (Filters != null && value != null && Filters.Count == value.Count)
            {
               foreach (string filter in value)
               {
                  if (!Filters.Contains(filter))
                  {
                     filtersChanged = true;
                     break;
                  }
               }
            }
            else
            {
               filtersChanged = true;
            }

            if (filtersChanged)
            {
               _filters = value;

               if (_filters == null)
                  _filters = new List<string>();

               if (_filters.Count == 0)
                  _filters.Add("*");

               if (_startSearchTimer != null && 
                  !CancelSearchOptionChangedEvent)
               {
                  _startSearchTimer.Stop();
                  _startSearchTimer.Start();
               }
            }
            else if (CancelSearchOptionChangedEvent)
            {
               Debug.WriteLine("start search cancelled, CancelSearchOptionChangedEvent == true");
            }

            if (_currentSearchOption != null)
            {
               List<string> filters = new List<string>();
               if (Filters != null)
                  filters.AddRange(Filters.AsEnumerable());

               _currentSearchOption.CachedFilters = filters;
            }
         }
      }
      private List<string> _filters = new List<string>();

      public int? SelectedNameLetterCount
      {
         get { return _selectedNameLetterCount; }
         set
         {
            if (_selectedNameLetterCount != value)
            {
               _selectedNameLetterCount = value;

               if (_selectedNameLetterCount.HasValue)
               {
                  StringBuilder match = new StringBuilder();
                  for (int i = 0; i < _selectedNameLetterCount.Value; i++)
                     match.Append("_");
                  NameLetterCountMatchString = match.ToString();
               }
               else
                  NameLetterCountMatchString = "%";

               if (_currentSearchOption != null)
                  _currentSearchOption.CachedSelectedNameLetterCount = _selectedNameLetterCount;

               NotifyOfPropertyChange("SelectedNameLetterCount");
            }
         }
      }
      private int? _selectedNameLetterCount;

      public string NameLetterCountMatchString { get; private set; }

      public KTVSearchOption KTVSearchOption { get; set; }

      public KTVNameSearchOption KTVNameSearchOption { get; set; }

      public SingerSearchOption SingerSearchOption { get; set; }

      public MediaClipSearchOption MediaClipSearchOption { get; set; }

      public MyPerformanceSearchOption MyPerformanceSearchOption { get; set; }

      public static Search Instance
      {
         get 
         {
            if (_instance == null)
               _instance = new Search();

            return _instance;
         }
      }
      private static Search _instance;

      public Search()
      {
         CachedFilterString = string.Empty;

         SelectedNameLetterCount = null;

         SearchTypes = new ObservableCollection<KeyValuePair<SearchType, string>>();

         Okers = new ObservableCollection<Oker>();
         foreach(var oker in StaticAccessor.OkeDBAccessor.Database.Oker.Where(o=>o.Active).OrderBy(o=>o.Name))
            Okers.Add(oker);
         SelectedOker = Okers[0];
         
         KTVSearchOption = new KTVSearchOption();
         KTVNameSearchOption = new KTVNameSearchOption();
         SingerSearchOption = new SingerSearchOption();
         MediaClipSearchOption = new MediaClipSearchOption();
         MyPerformanceSearchOption = new MyPerformanceSearchOption();
         NameLetterCounts = new List<int>(new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }); //9 is for any more than 8

         this.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);
         KTVSearchOption.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);
         KTVNameSearchOption.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);
         SingerSearchOption.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);
         MediaClipSearchOption.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);
         MyPerformanceSearchOption.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(Search_PropertyChanged);

         if (StaticAccessor.OkeDBAccessor != null)
            StaticAccessor.OkeDBAccessor.TagChanged += new EventHandler(OkeDBAccessor_TagChanged);

         _startSearchTimer = new System.Timers.Timer(250);
         _startSearchTimer.Elapsed += new ElapsedEventHandler(_startSearchTimer_Elapsed);

         RefreshSearchTypes();
         SelectedSearchType = SearchTypes.First();
      }

      void _startSearchTimer_Elapsed(object sender, ElapsedEventArgs e)
      {
         _startSearchTimer.Stop();
         Execute.OnUIThreadAsync(new Action(() =>
            {
               NotifyOfPropertyChange("Filters");
            }));
      }


      void OkeDBAccessor_TagChanged(object sender, EventArgs e)
      {
         KTVSearchOption.RefreshTag();
         KTVSearchOption.RefreshSingerTag();
         SingerSearchOption.RefreshSingerTag();
         MyPerformanceSearchOption.RefreshTag();
         MediaClipSearchOption.RefreshTag();
      }

      void Search_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
      {
         if (!CancelSearchOptionChangedEvent)
            AppCommands.SearchSettingChanged.Execute(null, null);
      }

      public bool IsEmptyOption()
      {
         if (SelectedNameLetterCount != null)
            return false;

         if (Filters != null && Filters.Count > 1)
            return false;
         else if (Filters != null && Filters.Count == 1 && Filters[0] != "*")
            return false;

         return true;
           
      }

      public void RefreshOptions()
      {
         KTVSearchOption.RefreshOptions();
         KTVNameSearchOption.RefreshOptions();
         SingerSearchOption.RefreshOptions();
         MyPerformanceSearchOption.RefreshOptions();
         MediaClipSearchOption.RefreshOptions();
      }

      public void RefreshSearchTypes()
      {
         SearchType selectedSearchType = _selectedSearchType.Key;

         SearchTypes.Clear();
         SearchTypes.Add(new KeyValuePair<SearchType, string>(SearchType.KTVNameSearch, Properties.Resources.N_SongName));         
         SearchTypes.Add(new KeyValuePair<SearchType, string>(SearchType.Singer, Properties.Resources.N_Singer));
         SearchTypes.Add(new KeyValuePair<SearchType, string>(SearchType.KTVQuickSearch, Properties.Resources.N_KTVQuickSearch));
         if (!AdminSetting.Instance.IsCommercialMode)
         {
            SearchTypes.Add(new KeyValuePair<SearchType, string>(SearchType.MediaClip, Properties.Resources.N_MediaClip));
            SearchTypes.Add(new KeyValuePair<SearchType, string>(SearchType.MyPerformance, Properties.Resources.N_MyPerformance));
         }
         SelectedSearchType = SearchTypes.FirstOrDefault(p => p.Key == selectedSearchType);
      }

      public void TriggerOptionChanges()
      {
         NotifyOfPropertyChange("SelectedNameLetterCount");

         KTVSearchOption.TriggerOptionChanges();
         SingerSearchOption.TriggerOptionChanges();
         KTVNameSearchOption.TriggerOptionChanges();
         MediaClipSearchOption.TriggerOptionChanges();
         MyPerformanceSearchOption.TriggerOptionChanges();
      }
   }
}
