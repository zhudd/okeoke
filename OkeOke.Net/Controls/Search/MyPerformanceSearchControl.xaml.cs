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
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.Net.Converters;
using System.IO;
using System.ComponentModel;
using System.Data.Linq.SqlClient;
using OkeOke.Net.Utilities;
using System.Diagnostics;
using System.Windows.Media.Animation;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for MyPerformanceSearchControl.xaml
    /// </summary>
   public partial class MyPerformanceSearchControl : UserControl
   {
      public event PlayItemsAddedEventHandler PlayItemsAdded;
     
      private UploadWindow _uploadWindow;

      public MyPerformanceSearchControl()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         //searchMyPerformance.FiltersChanged += new EventHandler(searchMyPerformance_FiltersChanged);
         //searchMyPerformance.btnShowAll.Click += new RoutedEventHandler(btnShowAll_Click);

         lvResultFound.ContextMenuOpening += new ContextMenuEventHandler(lvResultFound_ContextMenuOpening);

         lvResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);
         lvResultFound.PreviewMouseLeftButtonDown += new MouseButtonEventHandler(lvResultFound_PreviewMouseLeftButtonDown);
         this.DataContext = MyPerformanceSearchResult.Instance;

         this.Loaded += new RoutedEventHandler(MyPerformanceSearchPanel_Loaded);

         browserControl.AddSelectedItemsToPlayList += new EventHandler(browserControl_AddSelectedItemsToPlayList);
         browserControl.ShowPreviousPageResults += new EventHandler(browserControl_ShowPreviousPageResults);
         browserControl.ShowNextPageResults += new EventHandler(browserControl_ShowNextPageResults);
         this.IsVisibleChanged += new DependencyPropertyChangedEventHandler(SearchControl_IsVisibleChanged);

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
            int currentStart = MyPerformanceSearchResult.Instance.ShowRecordStart;
            BuildPage(false);

            switch (direction.Value)
            {

               case Direction.Up:
               case Direction.Left:
                  MyPerformanceSearchResult.Instance.ShowRecordStart += MyPerformanceSearchResult.Instance.MaxResultInPageCount;;
                  break;
               case Direction.Down:
               case Direction.Right:
                  MyPerformanceSearchResult.Instance.ShowRecordStart -= MyPerformanceSearchResult.Instance.MaxResultInPageCount;
                  break;
            }
            if (currentStart != MyPerformanceSearchResult.Instance.ShowRecordStart)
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

      void lvResultFound_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         if (!StaticAccessor.Configuration.EnableSingleClickToAddItem)
            return;
         else
            lvResultFound_MouseDoubleClick(sender, e);
      }

      void SearchControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         //if ((bool)(e.NewValue) == true &&
         //  MyPerformanceSearchResult.Instance.TotalResultCount == 0)
         //{
         //   RefreshList(true);
         //}
      }

      void browserControl_ShowNextPageResults(object sender, EventArgs e)
      {
         int currentStart = MyPerformanceSearchResult.Instance.ShowRecordStart;
         BuildPage(true);

         MyPerformanceSearchResult.Instance.ShowRecordStart += MyPerformanceSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != MyPerformanceSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Left);
         else
            pnlMask.Children.Clear();
      }

      void browserControl_ShowPreviousPageResults(object sender, EventArgs e)
      {
         int currentStart = MyPerformanceSearchResult.Instance.ShowRecordStart;
         BuildPage(false);

         MyPerformanceSearchResult.Instance.ShowRecordStart -= MyPerformanceSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != MyPerformanceSearchResult.Instance.ShowRecordStart)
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

      DragHelper dragHelper;
      void MyPerformanceSearchPanel_Loaded(object sender, RoutedEventArgs e)
      {
         ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lvResultFound);
      
         if (StaticAccessor.KTVRoom != null)
            dragHelper = new DragHelper(lvResultFound, callback2, StaticAccessor.KTVRoom.backgroundPanel);
      }

      void lvResultFound_ContextMenuOpening(object sender, ContextMenuEventArgs e)
      {
         e.Handled = lvResultFound.SelectedItems.Count == 0;

         RefreshContextMenu();
      }

      void btnShowAll_Click(object sender, RoutedEventArgs e)
      {
         RefreshList(true);
      }

      void searchMyPerformance_FiltersChanged(object sender, EventArgs e)
      {
         RefreshList();
      }

      public void RefreshList(bool loadAll = true)
      {
         try
         {
            if (StaticAccessor.OkeDBAccessor == null || StaticAccessor.OkeDBAccessor.Database == null)
               return;

            lock (StaticAccessor.OkeDBAccessor)
            {
               OkeOke.Net.DataModel.SearchOption option = new DataModel.SearchOption(Search.Instance);
               if (!option.Equals(OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch))
                  OkeOke.Net.DataModel.SearchOptionHistory.Instance.UpdateCurrent();

               List<MyPerformance> myPerformances = (from m in StaticAccessor.OkeDBAccessor.Database.MyPerformance
                                                     where m.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID
                                                     select m).ToList();

               IEnumerable<MyPerformance> set;
               if (Search.Instance.SelectedNameLetterCount.HasValue)
               {
                  List<MyPerformance> list = new List<MyPerformance>();
                  foreach (MyPerformance myperf in myPerformances)
                  {
                     string name = null;
                     KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == myperf.KTVID);
                     if (ktv != null)
                        name = ktv.SongName;
                     else
                        name = System.IO.Path.GetFileNameWithoutExtension(myperf.Path);

                     if (!name.Contains(' '))
                     {
                        if (name.Length == Search.Instance.SelectedNameLetterCount.Value)
                           list.Add(myperf);
                     }
                     else
                     {
                        if (name.Length - name.Replace(" ", "").Length + 1 == Search.Instance.SelectedNameLetterCount.Value)
                           list.Add(myperf);
                     }
                  }
                  set = list.AsEnumerable();
               }
               else
               {
                  set = myPerformances.AsEnumerable();
               }

               List<MyPerformance> results = StaticAccessor.OkeDBAccessor.FindMyPerformances(
                   set,
                   Search.Instance.Filters,
                   Search.Instance.MyPerformanceSearchOption.SelectedTags,
                   StaticAccessor.Configuration.QuickSearchOption,
                   loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

               foreach (MyPerformance myPerform in results)
               {
                  if (!StaticAccessor.MyPerformKTVMappingCache.ContainsKey(myPerform.KTVID))
                  {
                     KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == myPerform.KTVID);
                     StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
                  }
               }

               MyPerformanceSearchResult.Instance.Results = results;
               MyPerformanceSearchResult.Instance.TotalResultCount = results.Count;

               if (MyPerformanceSearchResult.Instance.TotalResultCount == 0)
               {
                  MyPerformanceSearchResult.Instance.ShowRecordStart = 0;
               }
               else
               {
                  if (OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex > 0 &&
                     OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex <= MyPerformanceSearchResult.Instance.TotalResultCount)
                     MyPerformanceSearchResult.Instance.ShowRecordStart = OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex;
                  else
                     MyPerformanceSearchResult.Instance.ShowRecordStart = 1;
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
         finally
         {
            Cursor = Cursors.Arrow;
         }
      }

      public void TriggerAddMediaToListCommand()
      {
         OnAddMediaToListCommand(this, null);
      }

      private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
      {
         if (lvResultFound.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Failed, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (MyPerformance myPerform in lvResultFound.SelectedItems)
         {
            KTV ktv;
            if (StaticAccessor.MyPerformKTVMappingCache.ContainsKey(myPerform.KTVID))
               ktv = StaticAccessor.MyPerformKTVMappingCache[myPerform.KTVID];
            else
            {
               ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID == myPerform.KTVID);
               StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
            }

            playItems.Add(new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv, myPerform));
         }

         if (PlayItemsAdded != null)
            PlayItemsAdded(new PlayItemsAddedEventArgs(playItems));

         foreach (MyPerformance m in lvResultFound.SelectedItems)
         {
            ListViewItem item = lvResultFound.ItemContainerGenerator.ContainerFromItem(m) as ListViewItem;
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

      private void RefreshContextMenu()
      {
         if (AdminSetting.Instance.IsCommercialMode)
         {
            lvResultFound.ContextMenu = null;
            return;
         }

         if (lvResultFound.SelectedItems.Count == 0)
         {
            lvResultFound.ContextMenu.Items.Clear();
            return;
         }

         ContextMenu menu = lvResultFound.ContextMenu;
         menu.Items.Clear();

         MenuItem menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_Tag;
         menu.Items.Add(menuItem);

         //get shown tags
         var allTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                       where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                         && (tag.Type == (int)TagType.MyPerformance || tag.Type == (int)TagType.Any)
                       orderby tag.Name
                       select tag;

         var shownTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                         where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                           && (tag.Type == (int)TagType.MyPerformance || tag.Type == (int)TagType.Any)
                         select tag;
         foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
         {
            var shownTagsForMyPerformance = (from myPerformanceTag in StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag
                                             where myPerformanceTag.MyPerformanceID == myPerformance.ID && myPerformanceTag.Oker == StaticAccessor.OkeDBAccessor.CurrentOker
                                             select myPerformanceTag.Tag).Distinct();
            shownTags = shownTags.Intersect(shownTagsForMyPerformance);
         }

         //create menu item
         foreach (Tag tag in allTags)
         {
            MenuItem tagMenuItem = new MenuItem();

            tagMenuItem.Header = string.Equals(tag.Name, OkeDBHelper.N_MyFavorite) ? Properties.Resources.N_MyFavorite : tag.Name;

            tagMenuItem.Click += new RoutedEventHandler(TagMenuItem_Click);
            tagMenuItem.IsCheckable = true;
            tagMenuItem.IsChecked = shownTags.Contains(tag);
            tagMenuItem.Tag = tag;
            menuItem.Items.Add(tagMenuItem);
         }

         //new tag
         AddNewTag addNewTag = new AddNewTag() { TagType = TagType.MyPerformance };
         List<MyPerformance> myPerformances = new List<MyPerformance>();
         foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
         {
            myPerformances.Add(myPerformance);
         }
         addNewTag.MyPerformances = myPerformances;
         addNewTag.NewTagAdded += new EventHandler(addNewTag_NewTagAdded);
         menuItem.Items.Add(addNewTag);

         //manage tag
         menuItem.Items.Add(new Separator());
         MenuItem manageTagMenuItem = new MenuItem();
         manageTagMenuItem.Header = Properties.Resources.N_ManageTag;
         manageTagMenuItem.Click += new RoutedEventHandler(manageTagMenuItem_Click);
         menuItem.Items.Add(manageTagMenuItem);

         if (lvResultFound.SelectedItems.Count >= 1)
         {
            menu.Items.Add(new Separator());

            MenuItem actionMenuItem = new MenuItem();
            actionMenuItem.Header = Properties.Resources.N_Actions;
            menu.Items.Add(actionMenuItem);

            if (StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
            {
               bool allUploaded = true;
               bool noneUploaded = true;

               foreach (MyPerformance myPerf in lvResultFound.SelectedItems)
               {
                  if (myPerf.Uploaded)
                     noneUploaded = false;
                  else
                     allUploaded = false;
               }

               if (noneUploaded)
               {
                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_UploadEllipsis;
                  menuItem.Click += new RoutedEventHandler(UploadMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);
               }

               if (allUploaded)
               {
                  if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
                  {
                     menuItem = new MenuItem();
                     menuItem.Header = Properties.Resources.N_ShareUploadedSongInFacebook;
                     menuItem.Click += new RoutedEventHandler(ShareUploadedSongInFacebook_Click);
                     actionMenuItem.Items.Add(menuItem);
                  }

                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_DeleteUploaded;
                  menuItem.Click += new RoutedEventHandler(RemoveUploadedMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);
               }
            }

            if (lvResultFound.SelectedItems.Count == 1)
            {
               if (StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
                  actionMenuItem.Items.Add(new Separator());

               if (((MyPerformance)lvResultFound.SelectedItems[0]).Uploaded)
               {
                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_CopyUrl;
                  menuItem.Click += new RoutedEventHandler(CopyUrlMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);

                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_CreateEmbeddedHtml;
                  menuItem.Click += new RoutedEventHandler(CreateEmbeddedHtml_Click);
                  actionMenuItem.Items.Add(menuItem);
               }

               menuItem = new MenuItem();
               menuItem.Header = Properties.Resources.N_CopyPath;
               menuItem.Click += new RoutedEventHandler(CopyPathMenuItem_Click);
               actionMenuItem.Items.Add(menuItem);

               actionMenuItem.Items.Add(new Separator());

               menuItem = new MenuItem();
               menuItem.Header = Properties.Resources.N_MixWithAccAudioEllipsis;
               menuItem.Click += new RoutedEventHandler(MixWithAccAudioMenuItem_Click);
               actionMenuItem.Items.Add(menuItem);

               if (((MyPerformance)lvResultFound.SelectedItems[0]).VideoPath == null)
               {
                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_MergeWithKTVVideoFile;
                  menuItem.Click += new RoutedEventHandler(MergeWithVideoFileMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);

                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_MergeWithOtherVideoFile;
                  menuItem.Click += new RoutedEventHandler(MergeWithOtherVideoFileMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);
               }
            }

            if (lvResultFound.SelectedItems.Count == 1 || StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
               actionMenuItem.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DeleteSelectedItems;
            menuItem.Click += new RoutedEventHandler(DeleteSelectedItemsMenuItem_Click);
            actionMenuItem.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DeleteSelectedItemsWithFile;
            menuItem.Click += new RoutedEventHandler(DeleteSelectedItemsWithFileMenuItem_Click);
            actionMenuItem.Items.Add(menuItem);
         }

         if (lvResultFound.SelectedItems.Count == 1)
         {
            menu.Items.Add(new Separator());
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(MyPerformanceDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }
      }

      void manageTagMenuItem_Click(object sender, EventArgs e)
      {
         DBManageWindow window = new DBManageWindow("Tag4MyPerformance");
         window.ShowDialog();

         RefreshContextMenu();
      }

      void DeleteSelectedItemsMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_ConfirmToDeleteSelectedItems, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);
         if (result == MessageBoxResult.Yes)
         {
            List<MyPerformance> perfs = new List<MyPerformance>();
            foreach (MyPerformance myPerf in lvResultFound.SelectedItems)
               perfs.Add(myPerf);

            foreach (MyPerformance perf in perfs)
            {
               StaticAccessor.OkeDBAccessor.DeleteMyPerformance(perf);
            }

            RefreshList();
         }
      }

      void DeleteSelectedItemsWithFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_ConfirmToDeleteSelectedItemsWithFile, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);
         if (result == MessageBoxResult.Yes)
         {
            List<MyPerformance> perfs = new List<MyPerformance>();
            foreach (MyPerformance myPerf in lvResultFound.SelectedItems)
               perfs.Add(myPerf);

            foreach (MyPerformance perf in perfs)
            {
               try
               {
                  if (string.IsNullOrEmpty(perf.Path) &&
                     File.Exists(perf.Path))
                     File.Delete(perf.Path);
                  if (!string.IsNullOrEmpty(perf.VideoPath) &&
                     File.Exists(perf.VideoPath))
                     File.Delete(perf.VideoPath);
               }
               catch (Exception ex)
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_FailedToDelete, perf.Path), Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Question);
                  LocalLog.WriteMessage(string.Format(Properties.Resources.P_FailedToDelete, perf.Path) + ex.Message);
               }

               StaticAccessor.OkeDBAccessor.DeleteMyPerformance(perf);
            }

            RefreshList();
         }
      }

      void CopyUrlMenuItem_Click(object sender, RoutedEventArgs e)
      {
         Clipboard.SetText(((MyPerformance)lvResultFound.SelectedItems[0]).Url);
      }

      void CreateEmbeddedHtml_Click(object sender, RoutedEventArgs e)
      {
         string url = ((MyPerformance)lvResultFound.SelectedItems[0]).Url;
         //Clipboard.SetText(string.Format(@"vhttp://flash-mp3-player.net/medias/player_mp3_maxi.swf?width=400&volume=100&showstop=1&showvolume=1&showloading=always&loop=1&bgcolor1=80ffff&autoload=0&mp3={0}", url));
         Clipboard.SetText(string.Format(StaticAccessor.Configuration.EmbeddedPlayerFormat, url));
      }

      void CopyPathMenuItem_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (!string.IsNullOrEmpty(((MyPerformance)lvResultFound.SelectedItems[0]).VideoPath))
               Clipboard.SetText(((MyPerformance)lvResultFound.SelectedItems[0]).VideoPath);
            else
               Clipboard.SetText(((MyPerformance)lvResultFound.SelectedItems[0]).Path);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void RemoveUploadedMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult msgResult = MessageBox.Show(Properties.Resources.N_ConfirmToRemoveOnlineItems, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);

         if (msgResult == MessageBoxResult.Yes)
         {
            OkerIdentity identity = null;
            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code = ReasonCode.ServiceException;
            bool success = false;

            if (!OkerIdentityAccess.Identities.TryGetValue(StaticAccessor.OkeDBAccessor.CurrentOker.ID, out identity))
            {
               if (StaticAccessor.OkeDBAccessor.CurrentOker.Token ==
                   new Guid(OkeOke.Common.MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString())))
               {
                  //check if computer is registered for the user
                  Cursor = Cursors.Wait;
                  string errorMsg = client.IsComputerOkerPairExist(StaticAccessor.SystemID, StaticAccessor.OkeDBAccessor.CurrentOker.Email, true, Guid.Empty, out code, out success);
                  Cursor = Cursors.Arrow;

                  if (success)
                  {
                     OkerIdentityAccess.Identities.Add(StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                        new OkerIdentity()
                        {
                           Email = StaticAccessor.OkeDBAccessor.CurrentOker.Email,
                           IsRemainLogin = true,
                           Name = StaticAccessor.OkeDBAccessor.CurrentOker.Name,
                        });
                  }
               }

               if (!success)
               {
                  //log in with pswd
                  MessageBox.Show(Properties.Resources.N_LoginFist, Properties.Resources.N_NotLoginYet, MessageBoxButton.OK, MessageBoxImage.Information);

                  if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
                  {
                     Facebook.FacebookOAuthResult result;
                     if (!FacebookHelper.Login(StaticAccessor.OkeDBAccessor.CurrentOker, out result))
                        return;
                  }
                  else
                  {
                     AddOkerWindow window = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, 1);
                     window.Owner = StaticAccessor.KTVRoom;
                     bool result = window.ShowDialog() ?? false;
                     if (!result)
                     {
                        return;
                     }
                  }
               }
            }

            List<MyPerformance> perfs = new List<MyPerformance>();
            foreach (MyPerformance myPerf in lvResultFound.SelectedItems)
               perfs.Add(myPerf);

            bool dbChanged = false;
            foreach (MyPerformance perf in perfs)
            {
               Cursor = Cursors.Wait;
               string message = client.DeleteSong(StaticAccessor.SystemID, StaticAccessor.OkeDBAccessor.CurrentOker.Email,
                  OkerIdentityAccess.Identities[StaticAccessor.OkeDBAccessor.CurrentOker.ID].SaltedPassword,
                  perf.Url, true, StaticAccessor.OkeDBAccessor.CurrentOker.Name, out code, out success);
               Cursor = Cursors.Arrow;
               if (!success)
               {
                  WebServiceHelper.HandleReasonCode(code, message);
                  break;
               }
               else
               {
                  dbChanged = true;
                  perf.Url = null;
                  perf.Uploaded = false;
               }
            }

            if (success)
            {
               MessageBox.Show(string.Format(Properties.Resources.P_UploadedSongRemoved, perfs.Count), Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
            }

            if (dbChanged)
            {
               StaticAccessor.SubmitMyDBChanges();
            }
         }
      }

      void ShareUploadedSongInFacebook_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            bool succeeded = false;
            Facebook.FacebookOAuthResult result;
            if (!FacebookHelper.Login(StaticAccessor.OkeDBAccessor.CurrentOker, out result))
            {
               MessageBox.Show(Properties.Resources.N_FailedToLoginFacebook, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            foreach (MyPerformance myperf in lvResultFound.SelectedItems)
            {
               string error;
               string songName = MyPerformanceHelper.GetSongName(myperf);
               succeeded = (FacebookHelper.ShareUploadedSong(result.AccessToken, myperf.Url, songName, out error));
               if(!succeeded)
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_FailedToPostMessageInFacebook, error),
                     Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  break;
               }
            }

            if (succeeded)
            {
               MessageBox.Show(Properties.Resources.N_PostSongMessageInFacebookSucceeded,
                                   Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void UploadMenuItem_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            OkerIdentity identity = null;
            ReasonCode code = ReasonCode.ServiceException;
            bool success = false;
            Facebook.FacebookOAuthResult oauthResult = null;

            if (!OkerIdentityAccess.Identities.TryGetValue(StaticAccessor.OkeDBAccessor.CurrentOker.ID, out identity))
            {
               if (StaticAccessor.OkeDBAccessor.CurrentOker.Token == StaticAccessor.SystemToken)
               {
                  //check if computer is registered for the user
                  AccountServiceClient client = new AccountServiceClient();

                  Cursor = Cursors.Wait;
                  try
                  {
                     string errorMsg = client.IsComputerOkerPairExist(StaticAccessor.SystemID, StaticAccessor.OkeDBAccessor.CurrentOker.Email, true, Guid.Empty, out code, out success);
                     Cursor = Cursors.Arrow;
                  }
                  catch (Exception ex)
                  {
                     Cursor = Cursors.Arrow;
                     MessageBox.Show(ex.Message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                     return;
                  }

                  if (success)
                  {
                     OkerIdentityAccess.Identities.Add(StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                        new OkerIdentity()
                        {
                           Email = StaticAccessor.OkeDBAccessor.CurrentOker.Email,
                           IsRemainLogin = true,
                           Name = StaticAccessor.OkeDBAccessor.CurrentOker.Name,
                        });
                  }
               }

               if (!success)
               {
                  if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
                  {
                     //log in facebook acc                     
                     if (!FacebookHelper.Login(StaticAccessor.OkeDBAccessor.CurrentOker, out oauthResult))
                     {
                        return;
                     }
                  }
                  else
                  {
                     //log in with pswd
                     MessageBox.Show(Properties.Resources.N_LoginFist, Properties.Resources.N_NotLoginYet, MessageBoxButton.OK, MessageBoxImage.Information);

                     AddOkerWindow window = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, 1);
                     window.Owner = StaticAccessor.KTVRoom;
                     bool result = window.ShowDialog() ?? false;
                     if (!result)
                     {
                        return;
                     }
                  }
               }
            }

            if (oauthResult == null &&
               StaticAccessor.Configuration.AutoPostFacebookAfterSongUploaded &&
               FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
            {
               if (!FacebookHelper.Login(StaticAccessor.OkeDBAccessor.CurrentOker, out oauthResult))
               {
                  return;
               }
            }

            List<MyPerformance> notUploadedItems = new List<MyPerformance>();
            foreach (MyPerformance myperf in lvResultFound.SelectedItems)
            {
               if (!myperf.Uploaded)
               {
                  notUploadedItems.Add(myperf);
               }
            }

            if (notUploadedItems.Count > 0)
            {
               if (_uploadWindow == null || !_uploadWindow.IsVisible)
               {
                  _uploadWindow = new UploadWindow();
               }

               if (oauthResult != null)
                  _uploadWindow.Uploader.FacebookAccessToken = oauthResult.AccessToken;

               _uploadWindow.Show();
               _uploadWindow.Uploader.AddItems(notUploadedItems);
               if (!_uploadWindow.Uploader.IsUploading)
                  _uploadWindow.StartUploading();
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      void addNewTag_NewTagAdded(object sender, EventArgs e)
      {
         //hide context menu
         lvResultFound.Focus();
         RefreshContextMenu();
      }

      private void MyPerformanceDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MyPerformance myPerformance = lvResultFound.SelectedItem as MyPerformance;
         if (myPerformance == null)
            return;

         MyPerformanceDetailWindow window = new MyPerformanceDetailWindow();
         window.MyPerformanceDetailsControl.MyPerformance = myPerformance;
         window.ShowDialog();
      }

      private void TagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (lvResultFound.SelectedItems.Count == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         List<MyPerformanceTag> myPerformanceTags = new List<MyPerformanceTag>();
         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
            {
               var existedTagging = StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.Where(
                   tagging => tagging.MyPerformanceID == myPerformance.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
               if (existedTagging.Count() > 0)
                  continue;

               MyPerformanceTag myPerformanceTag = new MyPerformanceTag()
               {
                  OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                  MyPerformanceID = myPerformance.ID,
                  TagID = tag.ID,
               };
               myPerformanceTags.Add(myPerformanceTag);
            }
            StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.InsertAllOnSubmit<MyPerformanceTag>(myPerformanceTags);
            StaticAccessor.SubmitMyDBChanges();

            if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
              tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
            {
               List<Guid> ids = new List<Guid>();
               foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
               {
                  ids.Add(myPerformance.ID);
               }
               StaticAccessor.OkeDBAccessor.UpdateMyFavoriteMyPerformanceCache(ids);
            }
         }
         else
         {
            //remove tagging
            foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
            {
               var existedTagging = StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.Where(
                   tagging => tagging.MyPerformanceID == myPerformance.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
               if (existedTagging.Count() == 0)
                  continue;
               myPerformanceTags.AddRange(existedTagging);
            }
            StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.DeleteAllOnSubmit(myPerformanceTags);
            StaticAccessor.SubmitMyDBChanges();

            if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
              tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
            {
               List<Guid> ids = new List<Guid>();
               foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
               {
                  ids.Add(myPerformance.ID);
               }
               StaticAccessor.OkeDBAccessor.UpdateMyFavoriteMyPerformanceCache(ids, true);
            }
         }

         foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
         {
            ListViewItem lvi = lvResultFound.ItemContainerGenerator.ContainerFromItem(myPerformance) as ListViewItem;
            Image img = GetImage(lvi, "MyFavorite") as Image;
            if (img != null)
               img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
         }

         RefreshContextMenu();

         if (Search.Instance.MyPerformanceSearchOption.SelectedTag != null)
            RefreshList();
            //AppCommands.SearchSettingChanged.Execute(null, null);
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

      private void lvResultFound_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         object item = null;

         item = GetElementFromPoint(lvResultFound, e.GetPosition(lvResultFound));

         if (item == null || !(item is MyPerformance))
            return;

         //AppCommands.AddMediaToList.Execute(null, null);
         OnAddMediaToListCommand(this, null);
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
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#endif
            return null;
         }
      }

      private void lvResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshContextMenu();
      }

      private void OnListViewItemPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
      {
         //avoid right click select
         e.Handled = true;
      }

      void MixWithAccAudioMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (lvResultFound.SelectedItems.Count != 1)
            return;

         MyPerformance myPerf = lvResultFound.SelectedItems[0] as MyPerformance;

         if (!string.IsNullOrEmpty(myPerf.VideoPath))
         {
            MessageBox.Show(Properties.Resources.N_VideoMixNotSupported, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
         }

         if (string.IsNullOrEmpty(myPerf.Path) || !File.Exists(myPerf.Path))
         {
            MessageBox.Show(Properties.Resources.P_FileNotFoundWarningFormat(myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         MixerWindow mixerWindow = new MixerWindow(myPerf);
         mixerWindow.Owner = StaticAccessor.KTVRoom;
         mixerWindow.Show();
      }

      void MergeWithVideoFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (lvResultFound.SelectedItems.Count != 1)
            return;

         MyPerformance myPerf = lvResultFound.SelectedItems[0] as MyPerformance;

         if (string.IsNullOrEmpty(myPerf.Path) || !File.Exists(myPerf.Path))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         List<KTV> ktvs = StaticAccessor.OkeDBAccessor.FindKTVByID(StaticAccessor.OkeDBAccessor.Database, myPerf.KTVID);
         if (ktvs == null || ktvs.Count == 0 || !File.Exists(ktvs[0].Path))
         {
            string ktvPath = null;
            if (ktvs == null || ktvs.Count == 0)
               ktvPath = null;
            else
               ktvPath = ktvs[0].Path;

            MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, ktvPath), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
         dlg.Title = Properties.Resources.N_SaveMergedFileAs;
         dlg.DefaultExt = "mkv";
         dlg.Filter = "MKV file (*.mkv)|*.mkv";

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            MEncoderWorkerWindow window = new MEncoderWorkerWindow(System.IO.Path.GetFullPath(ktvs[0].Path),
               System.IO.Path.GetFullPath(myPerf.Path), dlg.FileName, string.Format(Properties.Resources.P_MergeFiles4MyPerform, myPerf.Path));
            window.ShowDialog();

            if (window.Success)
            {
               MessageBox.Show(string.Format(Properties.Resources.P_MergeFileSucceeded, dlg.FileName), Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
               MessageBox.Show(string.Format(Properties.Resources.P_MergeFileFailed, window.Error), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
      }

      void MergeWithOtherVideoFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (lvResultFound.SelectedItems.Count != 1)
            return;

         MyPerformance myPerf = lvResultFound.SelectedItems[0] as MyPerformance;

         if (string.IsNullOrEmpty(myPerf.Path) || !File.Exists(myPerf.Path))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();
         openFileDialog.Title = Properties.Resources.N_SelectVideoFile;
         openFileDialog.Multiselect = false;
         openFileDialog.ShowDialog();
         if (string.IsNullOrEmpty(openFileDialog.FileName))
            return;

         System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
         dlg.Title = Properties.Resources.N_SaveMergedFileAs;
         dlg.DefaultExt = "mkv";
         dlg.Filter = "MKV file (*.mkv)|*.mkv";

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            MEncoderWorkerWindow window = new MEncoderWorkerWindow(System.IO.Path.GetFullPath(openFileDialog.FileName),
               System.IO.Path.GetFullPath(myPerf.Path), dlg.FileName, string.Format(Properties.Resources.P_MergeFiles4MyPerform, myPerf.Path));
            window.ShowDialog();

            if (window.Success)
            {
               MessageBox.Show(string.Format(Properties.Resources.P_MergeFileSucceeded, dlg.FileName), Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
               MessageBox.Show(string.Format(Properties.Resources.P_MergeFileFailed, window.Error), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
      }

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

      private void lvResultFound_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         try
         {
            if (!this.IsLoaded ||
               lvResultFound.Items.Count == 0)
               return;

            double rowheight = 32;
            try
            {
               ListViewItem lvi = lvResultFound.ItemContainerGenerator.ContainerFromItem(lvResultFound.Items[0]) as ListViewItem;
               rowheight = lvi.ActualHeight;
            }
            catch (Exception ex2)
            {
#if DEBUG
               ExceptionHandler.HandleException(ex2);
#endif
            }

            if (rowheight <= 0)
               return;

            int rows = Convert.ToInt32(Math.Floor((lvResultFound.ActualHeight - 34.0) / rowheight));
            if (rows > 100)
               rows = 100;

            if (rows <= 0)
               rows = 10;

            if (rows != MyPerformanceSearchResult.Instance.MaxResultInPageCount)
            {
               MyPerformanceSearchResult.Instance.MaxResultInPageCount = rows;
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         } 
      }

      private void lvResultFound_OnSortList(object sender, SortEventArgs e)
      {
         switch (e.Sortedby)
         {
            case "KTVID":
               if (e.Direction == ListSortDirection.Ascending)
                  MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
                                                      orderby k.KTVID
                                                      select k).AsEnumerable();
               else
                  MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
                                                                orderby k.KTVID
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "OriginalSinger":
               //TODO
               //if (e.Direction == ListSortDirection.Ascending)
               //   MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
               //                                                 orderby k.
               //                                                 select k).AsEnumerable();
               //else
               //   MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
               //                                                 orderby k.SongName
               //                                                 descending
               //                                                 select k).AsEnumerable();
               break;
            case "DateRecorded":
               if (e.Direction == ListSortDirection.Ascending)
                  MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
                                                                orderby k.DateRecorded
                                                                select k).AsEnumerable();
               else
                  MyPerformanceSearchResult.Instance.Results = (from k in MyPerformanceSearchResult.Instance.Results
                                                                orderby k.DateRecorded
                                                                descending
                                                                select k).AsEnumerable();
               break;
         }

         //force to refresh
         if (MyPerformanceSearchResult.Instance.TotalResultCount == 0)
         {
            MyPerformanceSearchResult.Instance.ShowRecordStart = 0;
         }
         else
         {
            MyPerformanceSearchResult.Instance.ShowRecordStart = 1;
         }
      }
   }
}
