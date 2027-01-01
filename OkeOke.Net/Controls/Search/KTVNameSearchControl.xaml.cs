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
using System.IO;
using System.Diagnostics;
using System.Windows.Media.Animation;
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for KTVNameSearchControl.xaml
    /// </summary>
   public partial class KTVNameSearchControl : UserControl
   {
      /// <summary>      
      /// height of horizontal scrollbar in list view
      /// </summary>
      private double _scrollbarHeight = 0;

      public event PlayItemsAddedEventHandler PlayItemsAdded;

      public bool OrderByDateAdded = false;

      private object SelectedItem
      {
         get
         {
            return lvResultFound.SelectedItem;
         }
      }

      private IEnumerable<KTV> SelectedItems
      {
         get
         {
            return lvResultFound.SelectedItems.Cast<KTV>();
         }
      }

      private DragHelper _listviewDragHelper;

      private bool _rowCountAdjusted = false;

      public KTVNameSearchControl()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         BuildDataBinding();

         RefreshColumnVisibility();

         lvResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);

         this.Loaded += new RoutedEventHandler(KTVQuickSearchPanel_Loaded);

         browserControl.AddSelectedItemsToPlayList += new EventHandler(browserControl_AddSelectedItemsToPlayList);
         browserControl.ShowPreviousPageResults += new EventHandler(browserControl_ShowPreviousPageResults);
         browserControl.ShowNextPageResults += new EventHandler(browserControl_ShowNextPageResults);

         KTVNameSearchResult.Instance.MaxResultInPageCount = StaticAccessor.Configuration.MaxSearchResultsNum;

         this.IsVisibleChanged += new DependencyPropertyChangedEventHandler(SearchControl_IsVisibleChanged);

         //lvResultFound.LayoutUpdated += new EventHandler(lvResultFound_LayoutUpdated);
         lvResultFound.PreviewMouseLeftButtonDown += new MouseButtonEventHandler(lvResultFound_PreviewMouseLeftButtonDown);
         lvResultFound.PreviewMouseLeftButtonUp += new MouseButtonEventHandler(lvResultFound_PreviewMouseLeftButtonUp);

         lvResultFound.PreviewMouseDown += new MouseButtonEventHandler(listView_PreviewMouseDown);
         lvResultFound.PreviewMouseUp += new MouseButtonEventHandler(listView_PreviewMouseUp);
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

         if (!IsMouseActualOver(e.GetPosition(lvResultFound)))
            return;

         object item = lvResultFound.GetObjectAtPoint<ListViewItem>(e.GetPosition(this));
         if (item == null)
         {
            Point pt = e.GetPosition(lvResultFound);
            if (pt.Y < 30)
               return;
         }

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

         if (!IsMouseActualOver(e.GetPosition(lvResultFound)))
            return;

         Vector delta = mouseDownPoint - e.GetPosition(this);

         Direction? direction = GetPageDirection(delta);

         if (direction != null)
         {
            int currentStart = KTVNameSearchResult.Instance.ShowRecordStart;
            BuildPage(false);

            KTVNameSearchResult.Instance.ShowRecordStart -= KTVNameSearchResult.Instance.MaxResultInPageCount;
                        
            switch (direction.Value)
            {

               case Direction.Up:
               case Direction.Left:
                  if (KTVNameSearchResult.Instance.MaxResultFound &&
                     (KTVNameSearchResult.Instance.ShowRecordEnd == KTVNameSearchResult.Instance.TotalResultCount ||
                     KTVNameSearchResult.Instance.ShowRecordEnd + KTVNameSearchResult.Instance.MaxResultInPageCount >= KTVNameSearchResult.Instance.TotalResultCount))
                  {
                     KTVNameSearchResult.Instance.MaxSearchResults += 100;
                     RefreshList(true);
                     KTVNameSearchResult.Instance.ShowRecordStart = KTVNameSearchResult.Instance.MaxSearchResults - 99;
                  }
                  else
                  {
                     KTVNameSearchResult.Instance.ShowRecordStart += KTVNameSearchResult.Instance.MaxResultInPageCount;
                  }
                  break;
               case Direction.Down:
               case Direction.Right:
                  KTVNameSearchResult.Instance.ShowRecordStart -= KTVNameSearchResult.Instance.MaxResultInPageCount;
                  break;
            }
            if (currentStart != KTVNameSearchResult.Instance.ShowRecordStart)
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
         if (p.X >= 0 && p.X < lvResultFound.ActualWidth && p.Y >= 0 && p.Y < lvResultFound.ActualHeight)
            return true;
         else
            return false;
      }
      #endregion touch related

      void lvResultFound_LayoutUpdated(object sender, EventArgs e)
      {
         try
         {
            Decorator border = VisualTreeHelper.GetChild(lvResultFound, 0) as Decorator;//Border is the first child of a Listview
            ScrollViewer scroll = border.Child as ScrollViewer;
            _scrollbarHeight = scroll.ScrollableHeight > 0 ? 20 : 0;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void SearchControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         //if ((bool)(e.NewValue) == true &&
         //  KTVNameSearchResult.Instance.TotalResultCount == 0 &&
         //   this.IsLoaded)
         //{
         //   RefreshList(true);
         //}

         lvResultFound.SelectedItem = null;
      }

      void browserControl_ShowNextPageResults(object sender, EventArgs e)
      {
         int currentStart = KTVNameSearchResult.Instance.ShowRecordStart;
         BuildPage(true);

         if (KTVNameSearchResult.Instance.MaxResultFound && 
            (KTVNameSearchResult.Instance.ShowRecordEnd == KTVNameSearchResult.Instance.TotalResultCount ||
            KTVNameSearchResult.Instance.ShowRecordEnd + KTVNameSearchResult.Instance.MaxResultInPageCount >= KTVNameSearchResult.Instance.TotalResultCount))
         {
            KTVNameSearchResult.Instance.MaxSearchResults += 100;
            RefreshList(true);
            KTVNameSearchResult.Instance.ShowRecordStart = KTVNameSearchResult.Instance.MaxSearchResults - 99;
         }
         else
         {
            KTVNameSearchResult.Instance.ShowRecordStart += KTVNameSearchResult.Instance.MaxResultInPageCount;
         }

         if (currentStart != KTVNameSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Left);
         else
            pnlMask.Children.Clear();         
      }

      void browserControl_ShowPreviousPageResults(object sender, EventArgs e)
      {
         int currentStart = KTVNameSearchResult.Instance.ShowRecordStart;
         BuildPage(false);

         KTVNameSearchResult.Instance.ShowRecordStart -= KTVNameSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != KTVNameSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Right);
         else
            pnlMask.Children.Clear();
      }

      void browserControl_AddSelectedItemsToPlayList(object sender, EventArgs e)
      {
         OnAddMediaToListCommand(this, null);
      }

      #region page animation
      private void BuildPage(bool next)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         FrameworkElement adornElement = lvResultFound;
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

      void KTVQuickSearchPanel_Loaded(object sender, RoutedEventArgs e)
      {
         ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lvResultFound);
         
         if (StaticAccessor.KTVRoom != null)
            _listviewDragHelper = new DragHelper(lvResultFound, callback2, StaticAccessor.KTVRoom.backgroundPanel);

         if (!_rowCountAdjusted && this.IsLoaded)
         {
            lvResultFound_SizeChanged(this, null);
            _rowCountAdjusted = true;
         }
      }

      void RefreshColumnVisibility()
      {
         GridView view = (lvResultFound.View as GridView);

         if (!StaticAccessor.Configuration.HideKTVDateCreatedCol)
         {
            if (!view.Columns.Contains(colDateCreated))
            {
               view.Columns.Add(colDateCreated);
            }

         }
         else
         {
            if (view.Columns.Contains(colDateCreated))
            {
               view.Columns.Remove(colDateCreated);
            }
         }

         if (!StaticAccessor.Configuration.HideKTVDateLastHitCol)
         {
            if (!view.Columns.Contains(colDateLastHit))
            {
               view.Columns.Add(colDateLastHit);
            }

         }
         else
         {
            if (view.Columns.Contains(colDateLastHit))
            {
               view.Columns.Remove(colDateLastHit);
            }
         }

         if (!StaticAccessor.Configuration.HideKTVHitCountCol)
         {
            if (!view.Columns.Contains(colHitCount))
            {
               view.Columns.Add(colHitCount);
            }

         }
         else
         {
            if (view.Columns.Contains(colHitCount))
            {
               view.Columns.Remove(colHitCount);
            }
         }

         if (!StaticAccessor.Configuration.HideDurationCol)
         {
            if (!view.Columns.Contains(colLength))
            {
               view.Columns.Add(colLength);
            }

         }
         else
         {
            if (view.Columns.Contains(colLength))
            {
               view.Columns.Remove(colLength);
            }
         }

         if (!StaticAccessor.Configuration.HideLanguageCol)
         {
            if (!view.Columns.Contains(colLanguage))
            {
               view.Columns.Add(colLanguage);
            }

         }
         else
         {
            if (view.Columns.Contains(colLanguage))
            {
               view.Columns.Remove(colLanguage);
            }
         }
      }

      private void BuildDataBinding()
      {
         this.DataContext = KTVNameSearchResult.Instance;
      }

      public void RefreshList(bool loadAll)
      {
         try
         {
            if (StaticAccessor.OkeDBAccessor == null ||
               StaticAccessor.OkeDBAccessor.Database == null)
               return;

            lock (StaticAccessor.OkeDBAccessor)
            {
               //reset count
               KTVNameSearchResult.Instance.AllResultCount = 0;

               //force to build singer cache, avoid possible hang @ databinding
               if (!StaticAccessor.OkeDBAccessor.UseMyOkeDBSingerCache)
               {
                  StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
               }

               OkeOke.Net.DataModel.SearchOption option = new DataModel.SearchOption(Search.Instance);
               if (!option.Equals(OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch))
                  OkeOke.Net.DataModel.SearchOptionHistory.Instance.UpdateCurrent();

               if (Search.Instance.IsEmptyOption() && Search.Instance.KTVNameSearchOption.IsEmptyOption())
               {
                  KTVNameSearchResult.Instance.Results = StaticAccessor.OkeDBAccessor.Database.KTV.OrderByDescending(k => k.HitCount).AsEnumerable<KTV>();
                  KTVNameSearchResult.Instance.TotalResultCount = StaticAccessor.OkeDBAccessor.Database.KTV.Count();
                  KTVNameSearchResult.Instance.MaxSearchResults = StaticAccessor.OkeDBAccessor.Database.KTV.Count();
                  KTVNameSearchResult.Instance.MaxResultFound = false;
               }
               else
               {
                  StaticAccessor.PlayListManager.RebuildCacheIDs();

                  bool resultsFound = false;
                  List<KTV> results = null;

                  IEnumerable<KTV> set;
                  if (Search.Instance.KTVNameSearchOption.SelectedSinger == null)
                  {
                     set = StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable<KTV>();
                     if (Search.Instance.SelectedNameLetterCount.HasValue)
                     {
                        //int spaceCount = Search.Instance.SelectedNameLetterCount.Value - 1;
                        //set = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
                        //       where k.SongName.IndexOf(' ') >= 0 ? k.SongName.Length - k.SongName.Replace(" ", "").Length == spaceCount :
                        //         SqlMethods.Like(k.SongName, Search.Instance.NameLetterCountMatchString)
                        //       select k).AsEnumerable();                    
                     }
                     else
                     {
                        //cache search results
                        if (Search.Instance.KTVNameSearchOption.IsEmptyOption() && Search.Instance.IsEmptyOption())
                        {
                           List<KTV> previousResults;
                           if (StaticAccessor.OkeDBAccessor.TryFindKTVSearchCache(Search.Instance.Filters, out previousResults))
                           {
                              set = previousResults;
                           }
                        }
                     }
                  }
                  else
                  {
                     set = Search.Instance.KTVNameSearchOption.SelectedSinger.KTV.AsEnumerable<KTV>().ToList();
                     if (Search.Instance.KTVNameSearchOption.IsEmptyOptionExceptSinger() && Search.Instance.IsEmptyOption())
                     {
                        resultsFound = true;
                        results = set.ToList();
                     }
                  }

                  if (!resultsFound)
                  {
                     try
                     {
                        int allResultCount;
                        results = StaticAccessor.OkeDBAccessor.FindKTVs(
                             set,
                             Search.Instance.Filters,
                             Search.Instance.KTVNameSearchOption.SelectedTags,
                             Search.Instance.KTVNameSearchOption.SelectedKTVType,
                             Search.Instance.KTVNameSearchOption.SelectedSingerTags,
                             Search.Instance.KTVNameSearchOption.SelectedSingerType.HasValue ? Search.Instance.KTVNameSearchOption.SelectedSingerType.Value.Value : OkeDBHelper.AllSingerType.Value,
                             Search.Instance.KTVNameSearchOption.SelectedLanguage == null ? null : Search.Instance.KTVNameSearchOption.SelectedLanguage.Value.Key,
                             Search.Instance.SelectedNameLetterCount,
                             StaticAccessor.Configuration.QuickSearchOption,
                             Search.Instance.KTVNameSearchOption.SelectedSinger,
                             OrderByDateAdded,
                             loadAll ? KTVNameSearchResult.Instance.MaxSearchResults
                               : StaticAccessor.Configuration.MaxSearchResultsNum,
                                Search.Instance.FilterString,
                                out allResultCount,
                                true).ToList();

                        if (Search.Instance.Filters == null ||
                           (Search.Instance.Filters.Count == 1 && Search.Instance.Filters[0] == "*"))
                        {
                           results = results.OrderBy(k => k.SongAcronym).ToList();
                        }

                        KTVNameSearchResult.Instance.AllResultCount = allResultCount;
                     }
                     catch (Exception ex)
                     {
                        if (ex.Message == "index mismatch!" ||
                           ex.Message.Contains("Index is corrupted"))
                        {
                           MessageBox.Show(Properties.Resources.N_IndexMismatchWarning, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                           LuceneSearchHelper.RebuildIndex();
                           return;
                        }
                        else
                        {
                           ExceptionHandler.HandleException(ex);
                           return;
                        }
                     }
                  }

                  //cache search results
                  if (results.Count > 0 &&
                     results.Count < KTVNameSearchResult.Instance.MaxSearchResults &&
                     Search.Instance.KTVNameSearchOption.IsEmptyOption() &&
                     Search.Instance.SelectedNameLetterCount == null)
                  {
                     StaticAccessor.OkeDBAccessor.SaveKTVSearchCache(Search.Instance.Filters, results);
                  }

                  KTVNameSearchResult.Instance.MaxResultFound = results.Count == KTVNameSearchResult.Instance.MaxSearchResults;

                  //merge KTV with multiple singer
                  results = results.GroupBy(k => k.ID).Select(grp => grp.First()).ToList();

                  KTVNameSearchResult.Instance.Results = results;
                  KTVNameSearchResult.Instance.TotalResultCount = results.Count;
               }

               if (KTVNameSearchResult.Instance.TotalResultCount == 0)
               {
                  KTVNameSearchResult.Instance.ShowRecordStart = 0;
               }
               else
               {
                  if (OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex > 0 &&
                     OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex <= KTVNameSearchResult.Instance.TotalResultCount)
                     KTVNameSearchResult.Instance.ShowRecordStart = OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex;
                  else
                     KTVNameSearchResult.Instance.ShowRecordStart = 1;
               }

               //resize column
               //foreach (GridViewColumn column in (lvResultFound.View as GridView).Columns)
               //{
               //   column.Width = column.ActualWidth;
               //   column.Width = double.NaN;
               //} 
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
            OrderByDateAdded = false;
         }
      }

      public void TriggerAddMediaToListCommand()
      {
         OnAddMediaToListCommand(this, null);
      }

      private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
      {
         if (SelectedItems.Count() == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Failed, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (KTV ktv in SelectedItems)
         {
            PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv);
            if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
            {
               if (item.SelectedAudioTrack != null)
               {
                  if (item.KTV.AidOrg != null)
                     item.SelectedAudioTrack = item.KTV.AidOrg.Value;
               }
               else if (item.SelectedAudioChannel != null)
               {
                  item.SelectedAudioChannel = item.SelectedAudioChannel == OkeOke.ZMPlayer.AudioChannel.Left ? OkeOke.ZMPlayer.AudioChannel.Right : OkeOke.ZMPlayer.AudioChannel.Left;
               }
            }
            playItems.Add(item);

         }

         if (PlayItemsAdded != null)
            PlayItemsAdded(new PlayItemsAddedEventArgs(playItems));

         foreach(KTV ktv in lvResultFound.SelectedItems)
         {
            ListViewItem item = lvResultFound.ItemContainerGenerator.ContainerFromItem(ktv) as ListViewItem;
            Image img = GetImage(item, "InPlayList") as Image;
            if (img != null)
               //img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
               img.Visibility = System.Windows.Visibility.Visible;
         }

         //update search history
         Execute.OnUIThread(() =>
         {
            if (!string.IsNullOrEmpty(Search.Instance.FilterString.Trim()))
            {
               try
               {
                  StaticAccessor.OkeDBAccessor.UpdateSearchHistory(Search.Instance.FilterString, (int)Search.Instance.SelectedSearchType.Key);
               }
               catch (Exception ex)
               {
                  ExceptionHandler.HandleException(ex);
               }
            }
         });
      }

      private void KTVDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         KTV ktv = SelectedItem as KTV;
         if (ktv == null)
            return;

         KTVDetailWindow window = new KTVDetailWindow();
         window.KTVDetailsControl.KTV = ktv;
         window.ShowDialog();
         if (window.KTVDetailsControl.DetailsChanged)
         {  
            object l = lvResultFound.DataContext;
            lvResultFound.DataContext = null;
            lvResultFound.DataContext = l;
         }
      }

      private void Preview_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedItems.Count() != 1)
            return;

         KTV ktv = SelectedItems.First();
         StaticAccessor.KTVRoom.PreviewFile(ktv.Path);
      }

      private void ShowAllSongOfTheSinger_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedItems.Count() != 1)
            return;

         KTV ktv = SelectedItems.First();
         StaticAccessor.KTVRoom.searchOptionPanel.txtFilter.Text = string.Empty;
         //Search.Instance.FilterString = string.Empty;
         Search.Instance.KTVNameSearchOption.SelectedSinger = ktv.Singer;
      }

      private void TagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedItems.Count() == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         List<KTVTag> ktvTags = new List<KTVTag>();
         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            StaticAccessor.SubmitMyDBChanges();
            StaticAccessor.OkeDBAccessor.AddKTVTags(SelectedItems.ToList(), tag);
         }
         else
         {
            //remove tagging
            StaticAccessor.OkeDBAccessor.RemoveKTVTags(SelectedItems.ToList(), tag);
         }

         RefreshContextMenu();

         if (Search.Instance.KTVNameSearchOption.SelectedTag != null)
            RefreshList(false);
            //AppCommands.SearchSettingChanged.Execute(null, null); this line may throw null ref exception ?

         if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
            tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
         {
            //TODO refresh binding
            foreach (KTV ktv in SelectedItems)
            {
               ListViewItem lvi = lvResultFound.ItemContainerGenerator.ContainerFromItem(ktv) as ListViewItem;
               Image img = GetImage(lvi, "MyFavorite") as Image;
               if (img != null)
                  img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
            }
         }
      }

      DependencyObject GetImage(DependencyObject parent, string tag)
      {
         try
         {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
               DependencyObject child = VisualTreeHelper.GetChild(parent, i);
               if (child is Image && (child as Image).Tag != null && (child as Image).Tag.ToString() == tag)
                  return child;
               else
               {
                  child = GetImage(child, tag);
                  if (child != null)
                     return child;
               }
            }
         }
         catch { }
         return null;
      }

      private void RefreshContextMenu()
      {
         if (AdminSetting.Instance.IsCommercialMode)
         {
            lvResultFound.ContextMenu = null;
            return;
         }

         //lvResultFound.ContextMenu = null;

         ContextMenu menu = contextMenu;
         menu.Items.Clear();
         MenuItem menuItem;

         if (SelectedItems.Count() == 1 &&
            !StaticAccessor.Configuration.IntegratePlayerInMainUI)
         {            
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_Preview;
            menuItem.Click += new RoutedEventHandler(Preview_Click);
            menu.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_ShowAllSongOfTheSinger;
            menuItem.Click += new RoutedEventHandler(ShowAllSongOfTheSinger_Click);
            menu.Items.Add(menuItem);

            menu.Items.Add(new Separator());
         }

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_ShowHideColumns;
         menu.Items.Add(menuItem);

         MenuItem colMenuItem;

         colMenuItem = new MenuItem();
         colMenuItem.IsCheckable = true;
         colMenuItem.IsChecked = !StaticAccessor.Configuration.HideDurationCol;
         colMenuItem.Header = Properties.Resources.N_Duration;
         colMenuItem.Checked += new RoutedEventHandler(DurationVisibility_CheckChanged);
         colMenuItem.Unchecked += new RoutedEventHandler(DurationVisibility_CheckChanged);
         menuItem.Items.Add(colMenuItem);

         colMenuItem = new MenuItem();
         colMenuItem.IsCheckable = true;
         colMenuItem.IsChecked = !StaticAccessor.Configuration.HideLanguageCol;
         colMenuItem.Header = Properties.Resources.N_Language;
         colMenuItem.Checked += new RoutedEventHandler(LanguageVisibility_CheckChanged);
         colMenuItem.Unchecked += new RoutedEventHandler(LanguageVisibility_CheckChanged);
         menuItem.Items.Add(colMenuItem);

         colMenuItem = new MenuItem();
         colMenuItem.IsCheckable = true;
         colMenuItem.IsChecked = !StaticAccessor.Configuration.HideKTVHitCountCol;
         colMenuItem.Header = Properties.Resources.N_HitCount;
         colMenuItem.Checked += new RoutedEventHandler(HitCountVisibility_CheckChanged);
         colMenuItem.Unchecked += new RoutedEventHandler(HitCountVisibility_CheckChanged);
         menuItem.Items.Add(colMenuItem);

         colMenuItem = new MenuItem();
         colMenuItem.IsCheckable = true;
         colMenuItem.IsChecked = !StaticAccessor.Configuration.HideKTVDateCreatedCol;
         colMenuItem.Header = Properties.Resources.N_DateCreated;
         colMenuItem.Checked += new RoutedEventHandler(DateCreatedVisibility_CheckChanged);
         colMenuItem.Unchecked += new RoutedEventHandler(DateCreatedVisibility_CheckChanged);
         menuItem.Items.Add(colMenuItem);

         colMenuItem = new MenuItem();
         colMenuItem.IsCheckable = true;
         colMenuItem.IsChecked = !StaticAccessor.Configuration.HideKTVDateLastHitCol;
         colMenuItem.Header = Properties.Resources.N_DateLastHit;
         colMenuItem.Checked += new RoutedEventHandler(DateLastHitVisibility_CheckChanged);
         colMenuItem.Unchecked += new RoutedEventHandler(DateLastHitVisibility_CheckChanged);
         menuItem.Items.Add(colMenuItem);

         if (SelectedItems.Count() == 0)
         {
            return;
         }

         menu.Items.Add(new Separator());

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_Tag;
         menu.Items.Add(menuItem);

         //get shown tags
         var allTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                       where (StaticAccessor.OkeDBAccessor.CurrentOker != null && (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null))
                         && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                       orderby tag.Name
                       select tag;

         var shownTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                         where (StaticAccessor.OkeDBAccessor.CurrentOker != null && (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null))
                           && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                         select tag;
         foreach (KTV ktv in SelectedItems)
         {
            var shownTagsForKTV = (from ktvTag in StaticAccessor.OkeDBAccessor.Database.KTVTag
                                   where ktvTag.KTVID == ktv.ID && ktvTag.Oker == StaticAccessor.OkeDBAccessor.CurrentOker
                                   select ktvTag.Tag).Distinct();
            shownTags = shownTags.Intersect(shownTagsForKTV);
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
               case OkeDBHelper.N_Solo:
                  tagMenuItem.Header = Properties.Resources.N_Solo;
                  break;
               case OkeDBHelper.N_Twosome:
                  tagMenuItem.Header = Properties.Resources.N_Twosome;
                  break;
               case OkeDBHelper.N_Threesome:
                  tagMenuItem.Header = Properties.Resources.N_Threesome;
                  break;
               case OkeDBHelper.N_MultipleSingers:
                  tagMenuItem.Header = Properties.Resources.N_MultipleSingers;
                  break;
               default:
                  tagMenuItem.Header = tag.Name;
                  break;
            }

            tagMenuItem.Click += new RoutedEventHandler(TagMenuItem_Click);
            tagMenuItem.IsCheckable = true;
            tagMenuItem.IsChecked = shownTags.Contains(tag);
            tagMenuItem.Tag = tag;
            menuItem.Items.Add(tagMenuItem);
         }

         //new tag
         AddNewTag addNewTag = new AddNewTag() { TagType = TagType.KTV };
         List<KTV> ktvs = new List<KTV>();
         foreach (KTV ktv in SelectedItems)
         {
            ktvs.Add(ktv);
         }
         addNewTag.KTVs = ktvs;
         addNewTag.NewTagAdded += new EventHandler(addNewTag_NewTagAdded);
         menuItem.Items.Add(addNewTag);

         //manage tag
         menuItem.Items.Add(new Separator());
         MenuItem manageTagMenuItem = new MenuItem();
         manageTagMenuItem.Header = Properties.Resources.N_ManageTag;
         manageTagMenuItem.Click += new RoutedEventHandler(manageTagMenuItem_Click);
         menuItem.Items.Add(manageTagMenuItem);

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_SwitchOrgAccAudioSetting;
         menuItem.Click += new RoutedEventHandler(menuItemSwitchOrgAccAudioSetting_Click);
         menu.Items.Add(menuItem);

         menu.Items.Add(new Separator());

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_DeleteDatabaseRecord;
         menuItem.Click += new RoutedEventHandler(DeleteDatabaseRecordMenuItem_Click);
         menu.Items.Add(menuItem);

         if (StaticAccessor.Configuration.EnableDeleteMediaFile)
         {
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DeleteDatabaseRecordAndFile;
            menuItem.Click += new RoutedEventHandler(DeleteDatabaseRecordAndFileMenuItem_Click);
            menu.Items.Add(menuItem);
         }

         if (SelectedItems.Count() == 1)
         {
            menu.Items.Add(new Separator());

            MenuItem actionMenuItem = new MenuItem();
            actionMenuItem.Header = Properties.Resources.N_Actions;
            menu.Items.Add(actionMenuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_SaveAccompanyAudio;
            menuItem.Click += new RoutedEventHandler(SaveAccompanyAudioMenuItem_Click);
            actionMenuItem.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_SaveOriginalAudio;
            menuItem.Click += new RoutedEventHandler(SaveOriginalAudioMenuItem_Click);
            actionMenuItem.Items.Add(menuItem);

            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(KTVDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }

         //lvResultFound.ContextMenu = menu;
      }

      void manageTagMenuItem_Click(object sender, EventArgs e)
      {
         DBManageWindow window = new DBManageWindow("Tag4KTV");
         window.ShowDialog();

         RefreshContextMenu();
      }

      void menuItemSwitchOrgAccAudioSetting_Click(object sender, RoutedEventArgs e)
      {
         foreach (KTV ktv in SelectedItems)
         {
            int? org = ktv.AidOrg;
            ktv.AidOrg = ktv.AidAcc;
            ktv.AidAcc = org;
         }
         StaticAccessor.SubmitMyDBChanges();
      }

      void addNewTag_NewTagAdded(object sender, EventArgs e)
      {
         //hide context menu
         lvResultFound.Focus();
         RefreshContextMenu();
      }

      private void lbxResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshContextMenu();
      }

      private void SaveOriginalAudioMenuItem_Click(object sender, RoutedEventArgs e)
      {
         KTV ktv = SelectedItem as KTV;
         if (ktv == null)
            return;

         System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
         dlg.Title = Properties.Resources.N_FileName;
         dlg.DefaultExt = "mp3";
         dlg.Filter = "MP3 file (*.mp3)|*.mp3";

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            WorkerWindow worker = new WorkerWindow(ktv, Properties.Resources.P_SaveOrgAudioToFileFormat(ktv.SongName, dlg.FileName), dlg.FileName, true);
            worker.Owner = StaticAccessor.KTVRoom;
            worker.Show();
         }
      }

      private void SaveAccompanyAudioMenuItem_Click(object sender, RoutedEventArgs e)
      {
         KTV ktv = SelectedItem as KTV;
         if (ktv == null)
            return;

         System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
         dlg.Title = Properties.Resources.N_FileName;
         dlg.DefaultExt = "mp3";
         dlg.Filter = "MP3 file (*.mp3)|*.mp3";

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            WorkerWindow worker = new WorkerWindow(ktv, Properties.Resources.P_SaveAccAudioToFileFormat(ktv.SongName, dlg.FileName), dlg.FileName, false);
            worker.Owner = StaticAccessor.KTVRoom; 
            worker.Show();
         }
      }

      private void DeleteDatabaseRecordMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
            return;

         try
         {
            List<KTV> ktvs = lvResultFound.SelectedItems.Cast<KTV>().ToList();
            StaticAccessor.OkeDBAccessor.DeleteSelectedKTVs(ktvs);
            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordFinished, ktvs.Count);

            MessageBox.Show(message, Properties.Resources.N_Result, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      private void DeleteDatabaseRecordAndFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (!StaticAccessor.Configuration.SuppressDeleteMediaFileWarning)
         {
            bool dontAskMeAgain;
            var result = MessageBoxEx.Show(Properties.Resources.N_DeleteMediaFileWarning, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, out dontAskMeAgain);
            if (result == MessageBoxResult.No)
               return;

            if (dontAskMeAgain)
            {
               StaticAccessor.Configuration.SuppressDeleteMediaFileWarning = true;
               StaticAccessor.Configuration.Save();
            }
         }

         if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
            return;

         try
         {
            List<KTV> ktvs = lvResultFound.SelectedItems.Cast<KTV>().ToList();
            int deletedFileCount = 0;
            StaticAccessor.OkeDBAccessor.DeleteSelectedKTVsAndFiles(ktvs, out deletedFileCount);

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFinished, ktvs.Count, 
               ktvs.Count, deletedFileCount);

            if (ktvs.Count != deletedFileCount)
            {
               message += "\n" + string.Format(Properties.Resources.P_FailedToDeleteFileCount,
                  ktvs.Count - deletedFileCount);
            }

            MessageBox.Show(message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFailed, ex.Message), 
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      private void OnListViewItemPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
      {
         //avoid right click select
         e.Handled = true;
      }

      private void lvResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshContextMenu();
      }

      private void lvResultFound_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         if (e.ChangedButton != MouseButton.Left)
            return;

         object item = null;

         item = GetElementFromPoint(lvResultFound, e.GetPosition(lvResultFound));

         if (item == null || !(item is KTV))
            return;

         lvResultFound.SelectedItems.Clear();
         lvResultFound.SelectedItems.Add(item);

         OnAddMediaToListCommand(this, null);
         //AppCommands.AddMediaToList.Execute(null, null);
      }

      private object GetElementFromPoint(ListView box, Point point)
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
    
      #region column visibility
      void DateLastHitVisibility_CheckChanged(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.HideKTVDateLastHitCol = !(sender as MenuItem).IsChecked;
         ShowHideListViewColumn(colDateLastHit, StaticAccessor.Configuration.HideKTVDateLastHitCol);
         StaticAccessor.Configuration.Save();
      }

      void DateCreatedVisibility_CheckChanged(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.HideKTVDateCreatedCol = !(sender as MenuItem).IsChecked;
         ShowHideListViewColumn(colDateCreated, StaticAccessor.Configuration.HideKTVDateCreatedCol);
         StaticAccessor.Configuration.Save();
      }

      void HitCountVisibility_CheckChanged(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.HideKTVHitCountCol = !(sender as MenuItem).IsChecked;
         ShowHideListViewColumn(colHitCount, StaticAccessor.Configuration.HideKTVHitCountCol);
         StaticAccessor.Configuration.Save();
      }

      void DurationVisibility_CheckChanged(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.HideDurationCol = !(sender as MenuItem).IsChecked;
         ShowHideListViewColumn(colLength, StaticAccessor.Configuration.HideDurationCol);
         StaticAccessor.Configuration.Save();
      }

      void LanguageVisibility_CheckChanged(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.HideLanguageCol = !(sender as MenuItem).IsChecked;
         ShowHideListViewColumn(colLanguage, StaticAccessor.Configuration.HideLanguageCol);
         StaticAccessor.Configuration.Save();
      }

      void ShowHideListViewColumn(SortListViewColumn column, bool hide)
      {
         GridView view = (lvResultFound.View as GridView);
         if (hide)
         {
            if (view.Columns.Contains(column))
            {
               view.Columns.Remove(column);
            }
         }
         else
         {
            if (!view.Columns.Contains(column))
            {
               view.Columns.Add(column);
               column.Width = column.ActualWidth < 1 ? 40 : column.ActualWidth;
               //this might cause exception
               //column.Width = double.NaN;
            }
         }
      }
      #endregion

      private void MyMouseWheelH(object sender, RoutedEventArgs e)
      {
         Decorator border = VisualTreeHelper.GetChild(lvResultFound, 0) as Decorator;//Border is the first child of a Listview
         ScrollViewer scroll = border.Child as ScrollViewer;

         if (scroll.ComputedVerticalScrollBarVisibility != System.Windows.Visibility.Visible)
         {
            MouseWheelEventArgs eargs = (MouseWheelEventArgs)e;
            double x = (double)eargs.Delta;
            double y = scroll.HorizontalOffset;
            scroll.ScrollToHorizontalOffset(y - x);
         }
      }
      
      Point _lastPosition = new Point();
      private void lvResultFound_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         if (StaticAccessor.Configuration.EnableSingleClickToAddItem)
         {
            _lastPosition = e.GetPosition(lvResultFound);
         }
      }

      private void lvResultFound_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (StaticAccessor.Configuration.EnableSingleClickToAddItem)
         {
            Point position = e.GetPosition(lvResultFound);
            if (Math.Abs(position.X - _lastPosition.X) < 20 && Math.Abs(position.Y - _lastPosition.Y) < 20)
            {
               _lastPosition.X = -100;
               _lastPosition.Y = -100;
               lvResultFound_MouseDoubleClick(sender, e);

               return;
            }
         }
         else
         {
            object item = null;

            item = GetElementFromPoint(lvResultFound, e.GetPosition(lvResultFound));

            if (item == null || !(item is KTV))
               return;

            if (!lvResultFound.SelectedItems.Contains(item))
               return;

            UIElement element = (UIElement)lvResultFound.InputHitTest(e.GetPosition(lvResultFound));

            DependencyObject o = element;
            while (o != lvResultFound && o != null)
            {
               o = VisualTreeHelper.GetParent(o);
               if (o == null)
                  break;

               if (o is Button && element is Image)
               {
                  if ((element as Image).Tag != null &&
                     ((element as Image).Tag.ToString() == "MyFavorite" ||
                      (element as Image).Tag.ToString() == "NotMyFavorite"))
                  {
                     ItemFavoriteButton_Click(o, null);
                  }
                  else if ((o as Button).Tag is KTV)
                     ItemAddToPlayListButton_Click(o, null);
               }
            }
         }
      }

      private void ItemAddToPlayListButton_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.EnableSingleClickToAddItem)
            return;

         Button button = sender as Button;
         KTV ktv = button.Tag as KTV;

         if (ktv == null)
            return;

         lvResultFound.SelectedItems.Clear();
         lvResultFound.SelectedItems.Add(ktv);

         OnAddMediaToListCommand(this, null);
      }

      private void ItemFavoriteButton_Click(object sender, RoutedEventArgs e)
      {
         Button button = sender as Button;
         KTV ktv = button.Tag as KTV;

         if (ktv == null)
            return;

         List<KTV> ktvs = new List<KTV>();
         ktvs.Add(ktv);
         if (!StaticAccessor.OkeDBAccessor.IsSongIDInMyFavorite(ktv.ID.Value))
            StaticAccessor.OkeDBAccessor.AddKTVTags(ktvs, StaticAccessor.OkeDBAccessor.TagMyFavorite);
         else
            StaticAccessor.OkeDBAccessor.RemoveKTVTags(ktvs, StaticAccessor.OkeDBAccessor.TagMyFavorite);

         Image img = GetImage(button, "MyFavorite") as Image;
         if (img != null)
            img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
         img = GetImage(button, "NotMyFavorite") as Image;
         if (img != null)
            img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
      }

      private void lvResultFound_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         try
         {
            if (!this.IsLoaded)
               //|| lvResultFound.Items.Count == 0)
               return;

            double rowheight = StaticAccessor.Configuration.FontSize + 15;

            if (lvResultFound.Items != null && lvResultFound.Items.Count > 0)
            {
               try
               {
                  ListViewItem lvi = lvResultFound.ItemContainerGenerator.ContainerFromItem(lvResultFound.Items[0]) as ListViewItem;
                  rowheight = lvi.ActualHeight;
               }
               catch
               {
                  if (StaticAccessor.Configuration != null)
                     rowheight = StaticAccessor.Configuration.FontSize + 15;
               }
            }

            if (rowheight <= 0)
               return;

            int rows = 10;
            try
            {
               double fontsize = 18;
               if(StaticAccessor.Configuration != null)
                  fontsize = StaticAccessor.Configuration.FontSize;
               rows = Convert.ToInt32(Math.Floor((lvResultFound.ActualHeight - (fontsize + 14) - _scrollbarHeight) / rowheight));
            }
            catch 
            { }

            if (rows > 100)
               rows = 100;

            if (rows <= 0)
               rows = 10;

            if (rows != KTVNameSearchResult.Instance.MaxResultInPageCount)
            {
               KTVNameSearchResult.Instance.MaxResultInPageCount = rows;
            }
         }
         catch (Exception ex)
         {            
            //ExceptionHandler.HandleException(ex);
         }
      }

      private void lvResultFound_OnSortList(object sender, SortEventArgs e)
      {
         switch (e.Sortedby)
         {
            case "SongName":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.SongName
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.SongName
                                                      descending
                                                      select k).AsEnumerable();
               break;

            case "SingerID":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVSearchResult.Instance.Results = (from k in KTVSearchResult.Instance.Results
                                                      orderby StaticAccessor.OkeDBAccessor.GetSingerNameByID(StaticAccessor.OkeDBAccessor.Database, k.SingerID.GetValueOrDefault())
                                                      select k).AsEnumerable();
               else
                  KTVSearchResult.Instance.Results = (from k in KTVSearchResult.Instance.Results
                                                      orderby StaticAccessor.OkeDBAccessor.GetSingerNameByID(StaticAccessor.OkeDBAccessor.Database, k.SingerID.GetValueOrDefault())
                                                      descending
                                                      select k).AsEnumerable();
               break;

            case "Length":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.Length
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.Length
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "Language":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.Language
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.Language
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "HitCount":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.HitCount
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.HitCount
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "DateCreated":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.DateCreated
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.DateCreated
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "DateLastHit":
               if (e.Direction == ListSortDirection.Ascending)
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.DateLastHit
                                                      select k).AsEnumerable();
               else
                  KTVNameSearchResult.Instance.Results = (from k in KTVNameSearchResult.Instance.Results
                                                      orderby k.DateLastHit
                                                      descending
                                                      select k).AsEnumerable();
               break;

         }

         //force to refresh
         KTVNameSearchResult.Instance.ShowRecordStart = 1;
      }

   }
}
