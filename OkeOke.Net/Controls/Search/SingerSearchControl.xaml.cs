using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Collections.ObjectModel;
using System.Timers;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.Net.Converters;
using System.ComponentModel;
using System.Data.Linq.SqlClient;
using System.Windows.Controls.Primitives;
using System.Diagnostics;
using System.Windows.Media.Animation;
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for KTVSearchControl.xaml
    /// </summary>
   public partial class SingerSearchControl : UserControl
   {
      ObservableCollection<ImageHolder> _holders = new ObservableCollection<ImageHolder>();
      int _rows;
      int _cols;

      public IEnumerable<Singer> SelectedSingers
      {
         get
         {
            List<Singer> selectedSingers = new List<Singer>();
            foreach (ImageHolder holder in singerContainer.SelectedItems)
            {
               Singer singer = holder.DataContext as Singer;
               if (singer != null)
                  selectedSingers.Add(singer);
            }
            return selectedSingers.AsEnumerable();
         }
      }

      public SingerSearchControl()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         BuildDataBinding();
                 
         this.SizeChanged += new SizeChangedEventHandler(SingerSearchControl_SizeChanged);
         this.Loaded += new RoutedEventHandler(SingerSearchControl_Loaded);
         this.IsVisibleChanged += new DependencyPropertyChangedEventHandler(SingerSearchControl_IsVisibleChanged);
         this.LayoutUpdated += new EventHandler(SingerSearchControl_LayoutUpdated);

         if (!AdminSetting.Instance.IsCommercialMode)
            browserControl.btnAddSelected.Visibility = System.Windows.Visibility.Collapsed;

         browserControl.ShowPreviousPageResults += new EventHandler(browserControl_ShowPreviousPageResults);
         browserControl.ShowNextPageResults += new EventHandler(browserControl_ShowNextPageResults);

         SingerSearchResult.Instance.MaxResultInPageCount = StaticAccessor.Configuration.MaxSearchResultsNum;
         this.IsVisibleChanged += new DependencyPropertyChangedEventHandler(SearchControl_IsVisibleChanged);

         SingerSearchResult.Instance.ShowResults.CollectionChanged += new System.Collections.Specialized.NotifyCollectionChangedEventHandler(ShowResults_CollectionChanged);

         singerContainer.MouseDoubleClick += new MouseButtonEventHandler(singerContainer_MouseDoubleClick);

         singerContainer.PreviewMouseLeftButtonDown += new MouseButtonEventHandler(singerContainer_PreviewMouseLeftButtonDown);

         singerContainer.PreviewMouseDown += new MouseButtonEventHandler(listView_PreviewMouseDown);
         singerContainer.PreviewMouseUp += new MouseButtonEventHandler(listView_PreviewMouseUp);
      }

      #region touch related
      private bool isMouseDown = false;
      private Point mouseDownPoint;

      /// <summary>
      /// Handles Mouse.PreviewMouseDown event
      /// </summary>
      /// <param name="e"></param>
      private void listView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
      {
         isMouseDown = false;

         if (!IsMouseActualOver(e.GetPosition(singerContainer)))
            return;

         // Set isMouseDown to true
         isMouseDown = true;

         mouseDownPoint = e.GetPosition(this);
      }

      /// <summary>
      /// Handles Mouse.PreviewMouseUp event
      /// </summary>
      /// <param name="e"></param>
      private void listView_PreviewMouseUp(object sender, MouseButtonEventArgs e)
      {
         if (!isMouseDown)
            return;

         // Set isMouseDown to false
         isMouseDown = false;

         if (!IsMouseActualOver(e.GetPosition(singerContainer)))
            return;

         Vector delta = mouseDownPoint - e.GetPosition(this);

         Direction? direction = GetPageDirection(delta);

         if (direction != null)
         {
            int currentStart = SingerSearchResult.Instance.ShowRecordStart;
            BuildPage(false);
            switch (direction.Value)
            {

               case Direction.Up:
               case Direction.Left:
                  if (SingerSearchResult.Instance.MaxResultFound && 
                     (SingerSearchResult.Instance.ShowRecordEnd == SingerSearchResult.Instance.TotalResultCount ||
                     SingerSearchResult.Instance.ShowRecordEnd + SingerSearchResult.Instance.MaxResultInPageCount >= SingerSearchResult.Instance.TotalResultCount))
                  {
                     SingerSearchResult.Instance.MaxSearchResults += 100;
                     RefreshList(true);
                     SingerSearchResult.Instance.ShowRecordStart = SingerSearchResult.Instance.MaxSearchResults - 99;
                  }
                  else
                  {
                     SingerSearchResult.Instance.ShowRecordStart += SingerSearchResult.Instance.MaxResultInPageCount;
                  }
                  break;
               case Direction.Down:
               case Direction.Right:
                  SingerSearchResult.Instance.ShowRecordStart -= SingerSearchResult.Instance.MaxResultInPageCount;
                  break;
            }
            if (currentStart != SingerSearchResult.Instance.ShowRecordStart)
               MovePage(direction.Value);
            else
               pnlMask.Children.Clear();
         }         
      }

      private Direction? GetPageDirection(Vector delta)
      {
         if (Math.Abs(delta.X) < 30 && Math.Abs(delta.Y) < 30)
            return null;

         if (delta.X == 0)
            return delta.Y > 0 ? Direction.Left : Direction.Right;

         double tan = delta.Y / delta.X;

         if (Math.Abs(tan) > 2)
            return delta.Y > 0 ? Direction.Up : Direction.Down;

         if (Math.Abs(tan) < .5)
            return delta.X > 0 ? Direction.Left : Direction.Right;

         return 0;
      }

      /// <summary>
      /// Search for the first visual child of T found
      /// </summary>
      /// <typeparam name="T"></typeparam>
      /// <param name="element"></param>
      /// <returns></returns>
      private T GetVisualChild<T>(DependencyObject element) where T : Visual
      {
         if (element == null) return null;

         T foundElement = element as T;

         if (foundElement != null) return foundElement;

         for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
         {
            DependencyObject childElement = VisualTreeHelper.GetChild(element, i);
            foundElement = GetVisualChild<T>(childElement);
            if (foundElement != null)
               break;
         }

         return foundElement;
      }

      /// <summary>
      /// While mouse button is pressed, the default behavior is mouse capture set.
      /// Need this function to figure out whether mouse is actually over or not
      /// </summary>
      /// <param name="p"></param>
      /// <returns></returns>
      private bool IsMouseActualOver(Point p)
      {
         if (p.X >= 0 && p.X < singerContainer.ActualWidth && p.Y >= 0 && p.Y < singerContainer.ActualHeight)
            return true;
         else
            return false;
      }
      #endregion touch related

      void SingerSearchControl_LayoutUpdated(object sender, EventArgs e)
      {
         SingerSearchControl_SizeChanged(this, null);
      }

      void SingerSearchControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         SingerSearchControl_SizeChanged(this, null);
         singerContainer.SelectedItem = null;
      }

      void SingerSearchControl_Loaded(object sender, RoutedEventArgs e)
      {
         SingerSearchControl_SizeChanged(this, null);
      }

      public void SelectSinger(Singer singer)
      {
         try
         {
            if (singer == null)
               return;

            //clear cache
            Search.Instance.KTVSearchOption.CachedFilters = new List<string>();
            Search.Instance.KTVSearchOption.CachedFilterString = string.Empty;
            Search.Instance.KTVSearchOption.CachedSelectedNameLetterCount = null;

            bool resetCancel = !Search.Instance.CancelSearchOptionChangedEvent;
            if (resetCancel)
            {
               Search.Instance.CancelSearchOptionChangedEvent = true;
            }

            //clear ktv search options
            Search.Instance.KTVSearchOption.CachedFilters = new List<string>();
            Search.Instance.KTVSearchOption.CachedFilterString = string.Empty;
            Search.Instance.KTVSearchOption.CachedSelectedNameLetterCount = null;
            Search.Instance.KTVSearchOption.SelectedKTVType = null;
            Search.Instance.KTVSearchOption.SelectedLanguage = null;
            Search.Instance.KTVSearchOption.SelectedSingerTag = null;
            Search.Instance.KTVSearchOption.SelectedSingerTags = new List<Tag>();
            Search.Instance.KTVSearchOption.SelectedSingerType = null;
            Search.Instance.KTVSearchOption.SelectedTag = null;

            Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.First(t => t.Key == SearchType.KTVQuickSearch);
            if (resetCancel)
               Search.Instance.CancelSearchOptionChangedEvent = false;

            Search.Instance.KTVSearchOption.SelectedSinger = singer;

            //update search history
            Execute.OnUIThread(() =>
            {
               if (!string.IsNullOrEmpty(Search.Instance.FilterString.Trim()))
               {
                  try
                  {
                     StaticAccessor.OkeDBAccessor.UpdateSearchHistory(Search.Instance.FilterString, (int)SearchType.Singer);
                  }
                  catch (Exception ex)
                  {
                     ExceptionHandler.HandleException(ex);
                  }
               }
            });
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void singerContainer_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         try
         {
            if (e.ChangedButton != MouseButton.Left)
               return;

            object item = null;

            item = GetElementFromPoint(singerContainer, e.GetPosition(singerContainer));

            if (item == null || !(item is ImageHolder))
               return;             

            ImageHolder holder = item as ImageHolder;

            if (holder == null)
               return;

            Singer singer = holder.DataContext as Singer;
            if (singer == null)
               return;

            SelectSinger(singer);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void SingerSearchControl_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         if (!this.IsVisible)
            return;

         try
         {
            int _oldRows = _rows;
            int _oldCols = _cols;
            int currentCount = _holders.Count;
            UpdateRowColCount();

            if (_oldCols == _cols && _oldRows == _rows)
               return;

            //refresh style
            if (_oldCols != _cols || _oldRows != _rows)
            {
               //<ControlTemplate x:Key="SingerListBoxTemplate" TargetType="{x:Type ListBox}">
               // <UniformGrid Rows="{Binding RelativeSource={RelativeSource Mode=Self}, Converter={x:Static c:SingerListBoxRowConverter.Instance}}"
               //              Columns="{Binding RelativeSource={RelativeSource Mode=Self}, Converter={x:Static c:SingerListBoxColConverter.Instance}}"
               //              IsItemsHost="True">
               //     <!--<ItemsPresenter SnapsToDevicePixels="{TemplateBinding SnapsToDevicePixels}"/>-->
               // </UniformGrid>

               //</ControlTemplate>

               ControlTemplate template = new ControlTemplate(typeof(ListBox));
               FrameworkElementFactory ugridElement = new FrameworkElementFactory(typeof(UniformGrid));
               ugridElement.SetValue(UniformGrid.ColumnsProperty, _cols);
               ugridElement.SetValue(UniformGrid.RowsProperty, _rows);
               ugridElement.SetValue(UniformGrid.IsItemsHostProperty, true);
               template.VisualTree = ugridElement;
               this.Resources["SingerListBoxTemplate"] = template;
            }

            if (currentCount > _rows * _cols)
            {
               for (int i = _rows * _cols; i < currentCount; i++)
                  _holders.RemoveAt(_rows * _cols);
            }
            else
            {
               for (int i = 0; i < _rows * _cols - currentCount; i++)
                  _holders.Add(new ImageHolder());
            }

            SingerSearchResult.Instance.MaxResultInPageCount = _rows * _cols;
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void UpdateRowColCount()
      {
         try
         {
            _rows = (int)OkeOke.Net.Converters.SingerListBoxRowConverter.Instance.Convert(singerContainer, null, null, null);
            _cols = (int)OkeOke.Net.Converters.SingerListBoxColConverter.Instance.Convert(singerContainer, null, null, null);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void ShowResults_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
      {
         try
         {
            int startIndex = e.NewStartingIndex;
            switch (e.Action)
            {
               case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                  for (int i = 0; i < e.NewItems.Count; i++)
                  {
                     if (i + startIndex >= _rows * _cols)
                        break;
                     _holders[i + startIndex].DataContext = e.NewItems[i];
                  }
                  break;
               case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                  break;
               case System.Collections.Specialized.NotifyCollectionChangedAction.Reset:
                  for (int i = 0; i < _rows * _cols; i++)
                  {
                     _holders[i].DataContext = null;
                     _holders[i].Visibility = System.Windows.Visibility.Hidden;
                  }
                  break;
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void SearchControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         //if ((bool)(e.NewValue) == true &&
         // SingerSearchResult.Instance.TotalResultCount == 0)
         //{
         //   RefreshList(true);
         //}
      }

      void browserControl_ShowNextPageResults(object sender, EventArgs e)
      {
         int currentStart = SingerSearchResult.Instance.ShowRecordStart;
         BuildPage(true);

         if (SingerSearchResult.Instance.MaxResultFound && (
            SingerSearchResult.Instance.ShowRecordEnd == SingerSearchResult.Instance.TotalResultCount ||
            SingerSearchResult.Instance.ShowRecordEnd + SingerSearchResult.Instance.MaxResultInPageCount >= SingerSearchResult.Instance.TotalResultCount))
         {
            SingerSearchResult.Instance.MaxSearchResults += 100;
            RefreshList(true);
            SingerSearchResult.Instance.ShowRecordStart = SingerSearchResult.Instance.MaxSearchResults - 99;
         }
         else
         {
            SingerSearchResult.Instance.ShowRecordStart += SingerSearchResult.Instance.MaxResultInPageCount;
         }

         if (currentStart != SingerSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Left);
         else
            pnlMask.Children.Clear();
      }

      void browserControl_ShowPreviousPageResults(object sender, EventArgs e)
      {
         int currentStart = SingerSearchResult.Instance.ShowRecordStart;
         BuildPage(false);

         SingerSearchResult.Instance.ShowRecordStart -= SingerSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != SingerSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Right);
         else
            pnlMask.Children.Clear();
      }

      #region page animation
      private void BuildPage(bool next)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         FrameworkElement adornElement = singerContainer;
         //VisualBrush brush = new VisualBrush(adornElement);

         Rectangle r = new Rectangle();
         r.Width = adornElement.ActualWidth;
         r.Height = adornElement.ActualHeight;

         RenderTargetBitmap rtb = OkeOke.Net.Utilities.UIHelper.RenderBitmap(adornElement);
         r.Fill = new ImageBrush(BitmapFrame.Create(rtb));

         pnlMask.Children.Clear(); 
         pnlMask.Children.Add(r);

         Canvas.SetLeft(r, 2);
         Canvas.SetTop(r, 2);

         //Storyboard sb = new Storyboard();
         //DoubleAnimation da = new DoubleAnimation();
         //da.From = 0;
         //da.To = next ? -r.Width : r.Width;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));

         //sb.Children.Add(da);

         //da = new DoubleAnimation();
         //da.From = 1;
         //da.To = 0.23;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("Opacity"));

         //sb.Children.Add(da);

         //sb.Completed += new EventHandler(sb_Completed);

         //return sb;
      }

      void sb_Completed(object sender, EventArgs e)
      {
         try
         {
            if (StaticAccessor.Configuration.IsPreferPerformance)
               return;

            var rect = Storyboard.GetTarget((((sender as ClockGroup).Timeline as Storyboard).Children[0] as DoubleAnimation)) as Rectangle;
            pnlMask.Children.Remove(rect);
         }
         catch { }
      }

      private void MovePage(Direction direction)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         if (pnlMask.Children.Count == 0)
            return;

         Rectangle r = pnlMask.Children[0] as Rectangle;
         if (r == null)
            return;

         Storyboard sb = new Storyboard();
         DoubleAnimation da = new DoubleAnimation();
         da.From = 0;
         switch (direction)
         {
            case Direction.Left:
               da.To = -r.Width;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));
               break;
            case Direction.Up:
               da.To = -r.Height;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Top)"));
               break;
            case Direction.Right:
               da.To = r.Width;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));
               break;
            case Direction.Down:
               da.To = r.Height;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Top)"));
               break;

         }
         da.Duration = new Duration(TimeSpan.FromSeconds(1));

         Storyboard.SetTarget(da, r);

         sb.Children.Add(da);

         //da = new DoubleAnimation();
         //da.From = 1;
         //da.To = 0.23;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("Opacity"));

         //sb.Children.Add(da);

         sb.Completed += new EventHandler(sb_Completed);

         sb.Begin();
      }
      #endregion
      
      private void BuildDataBinding()
      {
         this.DataContext = SingerSearchResult.Instance;
         singerContainer.ItemsSource = _holders;
      }

      public void RefreshList(bool loadAll = true)
      {
         try
         {
            if (StaticAccessor.OkeDBAccessor == null || 
               StaticAccessor.OkeDBAccessor.Database == null)
               return;

            lock (StaticAccessor.OkeDBAccessor)
            {
               OkeOke.Net.DataModel.SearchOption option = new DataModel.SearchOption(Search.Instance);
               if (!option.Equals(OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch))
                  OkeOke.Net.DataModel.SearchOptionHistory.Instance.UpdateCurrent();

               if (Search.Instance.IsEmptyOption() && Search.Instance.SingerSearchOption.IsEmptyOption())
               {
                  SingerSearchResult.Instance.Results = StaticAccessor.OkeDBAccessor.Database.Singer.OrderBy(s => s.Name).AsEnumerable<Singer>();
                  SingerSearchResult.Instance.TotalResultCount = SingerSearchResult.Instance.Results.Count();
                  SingerSearchResult.Instance.MaxResultFound = false;
               }
               else
               {
                  #region old way
                  //StaticAccessor.PlayListManager.RebuildCacheIDs();

                  //IEnumerable<Singer> set;
                  //if (Search.Instance.SelectedNameLetterCount.HasValue)
                  //{
                  //   int spaceCount = Search.Instance.SelectedNameLetterCount.Value - 1;
                  //   set = (from k in StaticAccessor.OkeDBAccessor.Database.Singer
                  //          where k.Name.IndexOf(' ') >= 0 ? k.Name.Length - k.Name.Replace(" ", "").Length == spaceCount :
                  //          SqlMethods.Like(k.Name, Search.Instance.NameLetterCountMatchString)
                  //          select k).AsEnumerable();
                  //}
                  //else
                  //{
                  //   set = StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable<Singer>();
                  //}

                  //List<Singer> results = StaticAccessor.OkeDBAccessor.FindSingers(
                  //    set,
                  //    Search.Instance.Filters,
                  //    Search.Instance.SingerSearchOption.SelectedTags,
                  //    Search.Instance.SingerSearchOption.SelectedSingerType == null ? OkeDBHelper.AllSingerType.Value : Search.Instance.SingerSearchOption.SelectedSingerType.Value.Value,
                  //    StaticAccessor.Configuration.QuickSearchOption,
                  //    loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum).OrderBy(s => s.Acronym).ToList(); 
                  #endregion

                  #region new way
                  string wholeString = Search.Instance.FilterString;
                  if (string.IsNullOrEmpty(wholeString))
                     wholeString = "*";
                  else
                     wholeString = wholeString.Trim();

                  List<Singer> results = StaticAccessor.OkeDBAccessor.FindSingersInMyDB(
                      (new string[] { wholeString }).ToList(),
                      Search.Instance.SingerSearchOption.SelectedTags,
                      Search.Instance.SelectedNameLetterCount,
                      Search.Instance.SingerSearchOption.SelectedSingerType == null ? OkeDBHelper.AllSingerType.Value : Search.Instance.SingerSearchOption.SelectedSingerType.Value.Value,
                      loadAll ? SingerSearchResult.Instance.MaxSearchResults : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

                  if (Search.Instance.Filters.Count > 1)
                  {
                     List<Singer> results2 = StaticAccessor.OkeDBAccessor.FindSingersInMyDB(
                         Search.Instance.Filters,
                         Search.Instance.SingerSearchOption.SelectedTags,
                         Search.Instance.SelectedNameLetterCount,
                         Search.Instance.SingerSearchOption.SelectedSingerType == null ? OkeDBHelper.AllSingerType.Value : Search.Instance.SingerSearchOption.SelectedSingerType.Value.Value,
                         loadAll ? SingerSearchResult.Instance.MaxSearchResults : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

                     results = results.Union(results2).ToList();
                  }
                  #endregion

                  if (string.IsNullOrEmpty(wholeString))
                     results = results.OrderBy(s => s.Name).ToList();

                  SingerSearchResult.Instance.Results = results;
                  SingerSearchResult.Instance.TotalResultCount = results.Count;
                  SingerSearchResult.Instance.MaxResultFound = results.Count == SingerSearchResult.Instance.MaxSearchResults;
               }

               if (SingerSearchResult.Instance.TotalResultCount == 0)
               {
                  SingerSearchResult.Instance.ShowRecordStart = 0;
               }
               else
               {
                  if (OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex > 0 &&
                     OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex <= SingerSearchResult.Instance.TotalResultCount)
                     SingerSearchResult.Instance.ShowRecordStart = OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex;
                  else
                     SingerSearchResult.Instance.ShowRecordStart = 1;
               }
            }
         }
         catch (Exception ex)
         {
            if (ex.StackTrace != null && ex.StackTrace.Contains("Lucene.Net.Search.IndexSearcher"))
            {
               LuceneSearchHelper.RebuildIndex();
            }
            else
            {
               ExceptionHandler.HandleException(ex);
            }
         }
         finally
         {
            Cursor = Cursors.Arrow;
         }
      }

      private void SingerTagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedSingers.Count() == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            StaticAccessor.OkeDBAccessor.AddSingerTags(SelectedSingers.ToList(), tag);
         }
         else
         {
            //remove tagging
            StaticAccessor.OkeDBAccessor.RemoveSingerTags(SelectedSingers.ToList(), tag);
         }

         RefreshSingerContextMenu();

         if(Search.Instance.SingerSearchOption.SelectedTag != null)
            RefreshList();
            //AppCommands.SearchSettingChanged.Execute(null, null);

         if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
            tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
         {
            foreach (ImageHolder holder in singerContainer.SelectedItems)
            {
               holder.RefreshMyFavoriteSetting(((MenuItem)sender).IsChecked);
            }
         }
      }

      private void RefreshSingerContextMenu()
      {
         if (AdminSetting.Instance.IsCommercialMode)
         {
            singerContainer.ContextMenu = null;
            return;
         }

         ContextMenu menu = contextMenu;
         menu.Items.Clear();

         if (SelectedSingers.Count() == 0)
            return;

         MenuItem menuItem = new MenuItem();

         menuItem.Header = Properties.Resources.N_Tag;
         menu.Items.Add(menuItem);

         //get shown tags
         var allTags = (from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                        where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                          && (tag.Type == (int)TagType.Singer || tag.Type == (int)TagType.Any)
                        orderby tag.Name
                        select tag);

         var shownTags = (from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                          where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                            && (tag.Type == (int)TagType.Singer || tag.Type == (int)TagType.Any)
                          select tag);

         foreach (Singer singer in SelectedSingers)
         {
            var shownTagsForSinger = (from singerTag in StaticAccessor.OkeDBAccessor.Database.SingerTag
                                      where singerTag.SingerID == singer.ID && singerTag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID
                                      select singerTag.Tag).Distinct();
            shownTags = shownTags.Intersect(shownTagsForSinger);
         }

         //create menu item
         foreach (Tag tag in allTags)
         {
            MenuItem tagMenuItem = new MenuItem();

            switch (tag.Name)
            {
               case OkeDBHelper.N_MyFavorite:
                  tagMenuItem.Header = Properties.Resources.N_MyFavorite;
                  break;
               default:
                  tagMenuItem.Header = tag.Name;
                  break;
            }

            tagMenuItem.Click += new RoutedEventHandler(SingerTagMenuItem_Click);
            tagMenuItem.IsCheckable = true;
            tagMenuItem.IsChecked = shownTags.Contains(tag);
            tagMenuItem.Tag = tag;
            menuItem.Items.Add(tagMenuItem);
         }

         //new tag
         AddNewTag addNewTag = new AddNewTag() { TagType = TagType.Singer };
         List<Singer> singers = new List<Singer>();
         foreach (Singer s in SelectedSingers)
         {
            singers.Add(s);
         }
         addNewTag.Singers = singers;
         addNewTag.NewTagAdded += new EventHandler(addNewSingerTag_NewTagAdded);
         menuItem.Items.Add(addNewTag);

         //manage tag
         menuItem.Items.Add(new Separator());
         MenuItem manageTagMenuItem = new MenuItem();
         manageTagMenuItem.Header = Properties.Resources.N_ManageTag;
         manageTagMenuItem.Click += new RoutedEventHandler(manageTagMenuItem_Click);
         menuItem.Items.Add(manageTagMenuItem);

         if (SelectedSingers.Count() == 1)
         {
            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_ReplaceSingerEllipsis;
            menuItem.Click += new RoutedEventHandler(ReplaceSingerMenuItem_Click);
            menu.Items.Add(menuItem);

            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(SingerDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }

         menu.Items.Add(new Separator());
         menuItem = new MenuItem();
         menuItem.Click += new RoutedEventHandler(delegate(object sender, RoutedEventArgs e)
            {
               MessageBox.Show(Properties.Resources.N_HowToChangePhotoDetail, Properties.Resources.N_HowToChangePhoto,
                  MessageBoxButton.OK, MessageBoxImage.Information); 
            });
         menuItem.Header = Properties.Resources.N_HowToChangePhoto;
         menu.Items.Add(menuItem);
      }

      void manageTagMenuItem_Click(object sender, EventArgs e)
      {
         DBManageWindow window = new DBManageWindow("Tag4Singer");
         window.ShowDialog();

         RefreshSingerContextMenu();
      }

      private void SingerDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         Singer singer = SelectedSingers.FirstOrDefault();
         if (singer == null)
            return;

         SingerDetailWindow window = new SingerDetailWindow(true);
         window.SingerDetailsControl.Singer = singer;
         window.ShowDialog();
      }

      private void ReplaceSingerMenuItem_Click(object sender, RoutedEventArgs e)
      {
         Singer oldSinger = SelectedSingers.FirstOrDefault();
         if (oldSinger == null)
            return;

         try
         {
            SelectSingerWindow window = new SelectSingerWindow();
            window.Owner = StaticAccessor.KTVRoom;
            window.ShowDialog();
            if (window.SelectedSinger != null)
            {
               List<KTV> newItems = new List<KTV>();
               Guid singerID = window.SelectedSinger.ID;
               Singer singer = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == singerID);
               //check if database has the singer
               if (singer == null)
               {
                  singer = StaticAccessor.OkeDBAccessor.AddSinger(window.SelectedSinger, false);
                  StaticAccessor.SubmitMyDBChanges();
               }

               List<KTV> ktvs = oldSinger.KTV.ToList();
               ktvs.ForEach(k => k.Singer = singer);
               StaticAccessor.SubmitMyDBChanges();

               List<Singer> singers = new List<Singer>();
               singers.Add(oldSinger);
               StaticAccessor.OkeDBAccessor.DeleteSingers(singers, out ktvs);
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void addNewSingerTag_NewTagAdded(object sender, EventArgs e)
      {
         RefreshSingerContextMenu();
      }

      private object GetElementFromPoint(ListBox box, Point point)
      {
         try
         {
            UIElement element = (UIElement)box.InputHitTest(point);
            while (true)
            {
               if (element == box)
               {
                  return null;
               }

               object item = box.ItemContainerGenerator.ItemFromContainer(element);
               bool itemFound = !(item.Equals(DependencyProperty.UnsetValue));
               if (itemFound)
               {
                  return item;
               }

               element = (UIElement)VisualTreeHelper.GetParent(element);
            }
         }
         catch
         {
            return null;
         }
      }

      private void singerContainer_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshSingerContextMenu();
      }

      void singerContainer_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         if (!StaticAccessor.Configuration.EnableSingleClickToAddItem)
            return;
         else
            singerContainer_MouseDoubleClick(sender, e);
      }
     
   }
}
