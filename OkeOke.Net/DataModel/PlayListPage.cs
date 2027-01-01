using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;

namespace OkeOke.Net
{
   public class PlayListPage : NotifyPropertyChangedBase
   {
      public PlayListPage Self
      {
         get { return this; }
      }

      public int ShowItemStart
      {
         get { return _showItemStart; }
         set
         {
            if (value > TotalItemCount)
               return;

            if (value <= 0 && _showItemStart == 1 && TotalItemCount > 0)
               return;

            _showItemStart = value;
            if (_showItemStart < 1)
               _showItemStart = 1;
            if (TotalItemCount == 0)
            {
               _showItemStart = 0;
               _showItemEnd = 0;
            }
            else
            {
               if (_showItemStart > TotalItemCount)
                  _showItemStart = TotalItemCount - 1;
               int newEnd = _showItemStart + _maxItemsInPageCount - 1;
               if (newEnd > TotalItemCount)
                  newEnd = TotalItemCount;
               _showItemEnd = newEnd;
            }

            NotifyOfPropertyChange("ShowItemStart");
            NotifyOfPropertyChange("ShowItemEnd");
            ReloadShowResult();
         }
      }
      private int _showItemStart;

      public int ShowItemEnd
      {
         get { return _showItemEnd; }
         set
         {
            if (_showItemEnd != value)
            {
               _showItemEnd = value;
               if (_showItemEnd > TotalItemCount)
                  _showItemEnd = TotalItemCount;
               NotifyOfPropertyChange("ShowItemEnd");

               ReloadShowResult();
            }
         }
      }
      private int _showItemEnd;

      public int TotalItemCount
      {
         get 
         {
            return _allItems.Count;
         }
      }
      private int _totalItemCount;

      public int MaxItemsInPageCount
      {
         get { return _maxItemsInPageCount; }
         set
         {
            if (_maxItemsInPageCount != value)
            {
               _maxItemsInPageCount = value;
               NotifyOfPropertyChange("MaxItemsInPageCount");

               int newEnd = _showItemStart + _maxItemsInPageCount - 1;
               if (newEnd > TotalItemCount)
                  newEnd = TotalItemCount;
               if (_showItemEnd != newEnd)
               {
                  _showItemEnd = newEnd;
                  NotifyOfPropertyChange("ShowItemEnd");
                  ReloadShowResult();
               }
            }
         }
      }
      private int _maxItemsInPageCount = 20;

      public ObservableCollection<PlayItem> Items { get; set; }
      
      public ObservableCollection<PlayItem> AllItems 
      {
         get { return _allItems; }
         set
         {
            _allItems = value;
            _allItems.CollectionChanged += new System.Collections.Specialized.NotifyCollectionChangedEventHandler(_allItems_CollectionChanged);
         }
      }     
      private ObservableCollection<PlayItem> _allItems;

      public static PlayListPage Instance
      {
         get
         {
            if (_instance == null)
            {
               _instance = new PlayListPage();
            }

            return _instance;
         }
      }
      private static PlayListPage _instance;

      static PlayListPage()
      {
         _instance = new PlayListPage();
         
         _instance.Items = new ObservableCollection<PlayItem>();
      }

      public PlayListPage()
      {
         Items = new ObservableCollection<PlayItem>();
      }

      private void ReloadShowResult()
      {
         try
         {
            //validate start, end
            if (TotalItemCount == 0)
            {
               Items.Clear();
               _showItemStart = 0;
               _showItemEnd = 0;
               return;
            }

            if (_showItemStart < 1 || _showItemStart > TotalItemCount)
               _showItemStart = 1;

            if (_showItemEnd < 1 || _showItemEnd > TotalItemCount || (_showItemEnd - _showItemStart + 1) < _maxItemsInPageCount)
            {
               _showItemEnd = _showItemStart + _maxItemsInPageCount - 1;
               if (_showItemEnd > TotalItemCount)
                  _showItemEnd = TotalItemCount;
            }

            List<PlayItem> subset = AllItems.Skip(_showItemStart - 1).Take(_showItemEnd - _showItemStart + 1).ToList();

            bool rebuild = Items.Count != subset.Count;
            if (!rebuild)
            {
               foreach (PlayItem item in subset)
               {
                  if (!Items.Contains(item) || subset.IndexOf(item) != Items.IndexOf(item))
                  {
                     rebuild = true;
                     break;
                  }
               }
            }

            if (rebuild)
            {
               Items.Clear();
               foreach (PlayItem item in subset)
               {
                  Items.Add(item);
               }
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
         finally 
         {
            NotifyOfPropertyChange("TotalItemCount");
            NotifyOfPropertyChange("ShowItemStart");
            NotifyOfPropertyChange("ShowItemEnd");
         }
      }

      void _allItems_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
      {
         ReloadShowResult();
      }
   }
}
