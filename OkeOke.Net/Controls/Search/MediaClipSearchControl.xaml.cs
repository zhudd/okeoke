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
using System.ComponentModel;
using System.Data.Linq.SqlClient;
using System.IO;
using System.Diagnostics;
using System.Windows.Media.Animation;
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for MediaClipSearchControl.xaml
   /// </summary>
   public partial class MediaClipSearchControl : UserControl
   {
      public event PlayItemsAddedEventHandler PlayItemsAdded;

      public MediaClipSearchControl()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         lbxResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);
         lbxResultFound.PreviewMouseLeftButtonDown += new MouseButtonEventHandler(lbxResultFound_PreviewMouseLeftButtonDown);

         this.Loaded += new RoutedEventHandler(MediaClipSearchPanel_Loaded);
         browserControl.AddSelectedItemsToPlayList += new EventHandler(browserControl_AddSelectedItemsToPlayList);
         browserControl.ShowPreviousPageResults += new EventHandler(browserControl_ShowPreviousPageResults);
         browserControl.ShowNextPageResults += new EventHandler(browserControl_ShowNextPageResults);

         this.DataContext = MediaClipSearchResult.Instance;

         this.IsVisibleChanged += new DependencyPropertyChangedEventHandler(SearchControl_IsVisibleChanged);

         lbxResultFound.PreviewMouseDown += new MouseButtonEventHandler(listView_PreviewMouseDown);
         lbxResultFound.PreviewMouseUp += new MouseButtonEventHandler(listView_PreviewMouseUp);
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

         if (!IsMouseActualOver(e.GetPosition(lbxResultFound)))
            return;

         object item = lbxResultFound.GetObjectAtPoint<ListViewItem>(e.GetPosition(this));
         if (item == null)
         {
            Point pt = e.GetPosition(lbxResultFound);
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

         if (!IsMouseActualOver(e.GetPosition(lbxResultFound)))
            return;

         Vector delta = mouseDownPoint - e.GetPosition(this);

         Direction? direction = GetPageDirection(delta);

         if (direction != null)
         {
            int currentStart = MediaClipSearchResult.Instance.ShowRecordStart;
            BuildPage(true);

            switch (direction.Value)
            {

               case Direction.Up:
               case Direction.Left:
                  MediaClipSearchResult.Instance.ShowRecordStart += MediaClipSearchResult.Instance.MaxResultInPageCount;
                  break;
               case Direction.Down:
               case Direction.Right:
                  MediaClipSearchResult.Instance.ShowRecordStart -= MediaClipSearchResult.Instance.MaxResultInPageCount;
                  break;
            }
            if (currentStart != MediaClipSearchResult.Instance.ShowRecordStart)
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
         if (p.X >= 0 && p.X < lbxResultFound.ActualWidth && p.Y >= 0 && p.Y < lbxResultFound.ActualHeight)
            return true;
         else
            return false;
      }
      #endregion touch related

      void lbxResultFound_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         if (!StaticAccessor.Configuration.EnableSingleClickToAddItem)
            return;
         else
            lbxResultFound_MouseDoubleClick(sender, e);
      }

      void SearchControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         //Following code may cause hang on startup, "this.IsLoaded && " may help
         //if ((bool)(e.NewValue) == true &&
         //  MediaClipSearchResult.Instance.TotalResultCount == 0)
         //{
         //   RefreshList(true);
         //}
      }

      void browserControl_ShowNextPageResults(object sender, EventArgs e)
      {
         int currentStart = MediaClipSearchResult.Instance.ShowRecordStart;
         BuildPage(true);

         MediaClipSearchResult.Instance.ShowRecordStart += MediaClipSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != MediaClipSearchResult.Instance.ShowRecordStart)
            MovePage(Direction.Left);
         else
            pnlMask.Children.Clear();
      }

      void browserControl_ShowPreviousPageResults(object sender, EventArgs e)
      {
         int currentStart = MediaClipSearchResult.Instance.ShowRecordStart;
         BuildPage(false);

         MediaClipSearchResult.Instance.ShowRecordStart -= MediaClipSearchResult.Instance.MaxResultInPageCount;

         if (currentStart != MediaClipSearchResult.Instance.ShowRecordStart)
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

         FrameworkElement adornElement = lbxResultFound;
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
      void MediaClipSearchPanel_Loaded(object sender, RoutedEventArgs e)
      {
         ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lbxResultFound);
        
         if (StaticAccessor.KTVRoom != null)
            dragHelper = new DragHelper(lbxResultFound, callback2, StaticAccessor.KTVRoom.backgroundPanel);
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

               if (Search.Instance.IsEmptyOption() && Search.Instance.MediaClipSearchOption.IsEmptyOption())
               {
                  //TODO sort
                  MediaClipSearchResult.Instance.Results = StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable<MediaClip>();
                  MediaClipSearchResult.Instance.TotalResultCount = MediaClipSearchResult.Instance.Results.Count();
               }
               else
               {
                  StaticAccessor.PlayListManager.RebuildCacheIDs();

                  Cursor = Cursors.Wait;

                  IEnumerable<MediaClip> set;
                  if (Search.Instance.SelectedNameLetterCount.HasValue)
                  {
                     int spaceCount = Search.Instance.SelectedNameLetterCount.Value - 1;
                     set = (from k in StaticAccessor.OkeDBAccessor.Database.MediaClip
                            where k.Name.IndexOf(' ') >= 0 ? k.Name.Length - k.Name.Replace(" ", "").Length == spaceCount :
                                 SqlMethods.Like(k.Name, Search.Instance.NameLetterCountMatchString)
                            select k).AsEnumerable();
                  }
                  else
                  {
                     set = StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable<MediaClip>();
                  }

                  List<MediaClip> results = StaticAccessor.OkeDBAccessor.FindMediaClips(
                      set,
                      Search.Instance.Filters,
                      Search.Instance.MediaClipSearchOption.SelectedTags.ToList(),
                      StaticAccessor.Configuration.QuickSearchOption,
                      loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

                  MediaClipSearchResult.Instance.Results = results;
                  MediaClipSearchResult.Instance.TotalResultCount = results.Count;
               }

               if (MediaClipSearchResult.Instance.TotalResultCount == 0)
               {
                  MediaClipSearchResult.Instance.ShowRecordStart = 0;
               }
               else
               {
                  if (OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex > 0 &&
                     OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex <= MediaClipSearchResult.Instance.TotalResultCount)
                     MediaClipSearchResult.Instance.ShowRecordStart = OkeOke.Net.DataModel.SearchOptionHistory.Instance.CurrentSearch.ResultStartIndex;
                  else
                     MediaClipSearchResult.Instance.ShowRecordStart = 1;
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
         if (lbxResultFound.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Failed, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
         {
            playItems.Add(new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, mediaClip));
         }

         if (PlayItemsAdded != null)
            PlayItemsAdded(new PlayItemsAddedEventArgs(playItems));

         foreach (MediaClip m in lbxResultFound.SelectedItems)
         {
            ListViewItem item = lbxResultFound.ItemContainerGenerator.ContainerFromItem(m) as ListViewItem;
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
            lbxResultFound.ContextMenu = null;
            return;
         }

         if (lbxResultFound.SelectedItems.Count == 0)
         {
            return;
         }

         ContextMenu menu = contextMenu;
         menu.Items.Clear();
         MenuItem menuItem;

         if (lbxResultFound.SelectedItems.Count == 1 &&
            !StaticAccessor.Configuration.IntegratePlayerInMainUI &&
            StaticAccessor.Configuration.IsPlayListVisible)
         {
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_Preview;
            menuItem.Click += new RoutedEventHandler(Preview_Click);
            menu.Items.Add(menuItem);
            menu.Items.Add(new Separator());
         }

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_Tag;
         menu.Items.Add(menuItem);

         //get shown tags
         var allTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                       where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                         && (tag.Type == (int)TagType.MediaClip || tag.Type == (int)TagType.Any)
                       orderby tag.Name
                       select tag;

         var shownTags = from tag in StaticAccessor.OkeDBAccessor.Database.Tag
                         where (tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                           && (tag.Type == (int)TagType.MediaClip || tag.Type == (int)TagType.Any)
                         select tag;
         foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
         {
            var shownTagsForMediaClip = (from mediaClipTag in StaticAccessor.OkeDBAccessor.Database.MediaClipTag
                                         where mediaClipTag.MediaClipID == mediaClip.ID && mediaClipTag.Oker == StaticAccessor.OkeDBAccessor.CurrentOker
                                         select mediaClipTag.Tag).Distinct();
            shownTags = shownTags.Intersect(shownTagsForMediaClip);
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
         AddNewTag addNewTag = new AddNewTag() { TagType = TagType.MediaClip };
         List<MediaClip> mediaClips = new List<MediaClip>();
         foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
         {
            mediaClips.Add(mediaClip);
         }
         addNewTag.MediaClips = mediaClips;
         addNewTag.NewTagAdded += new EventHandler(addNewTag_NewTagAdded);
         menuItem.Items.Add(addNewTag);

         //manage tag
         menuItem.Items.Add(new Separator());
         MenuItem manageTagMenuItem = new MenuItem();
         manageTagMenuItem.Header = Properties.Resources.N_ManageTag;
         manageTagMenuItem.Click += new RoutedEventHandler(manageTagMenuItem_Click);
         menuItem.Items.Add(manageTagMenuItem);

         menu.Items.Add(new Separator());

         MenuItem actionMenuItem = new MenuItem();
         actionMenuItem.Header = Properties.Resources.N_Actions;
         menu.Items.Add(actionMenuItem);

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_DeleteSelectedItems;
         menuItem.Click += new RoutedEventHandler(DeleteSelectedItemsMenuItem_Click);
         actionMenuItem.Items.Add(menuItem);

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_DeleteSelectedItemsWithFile;
         menuItem.Click += new RoutedEventHandler(DeleteSelectedItemsWithFileMenuItem_Click);
         actionMenuItem.Items.Add(menuItem);

         menu.Items.Add(new Separator());

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_DeleteDatabaseRecord;
         menuItem.Click += new RoutedEventHandler(DeleteDatabaseRecordMenuItem_Click);
         menu.Items.Add(menuItem);

         //if (StaticAccessor.Configuration.EnableDeleteMediaFile)
         //{
         //   menuItem.Header = Properties.Resources.N_DeleteDatabaseRecordAndFile;
         //   menuItem.Click += new RoutedEventHandler(DeleteDatabaseRecordAndFileMenuItem_Click);
         //   menu.Items.Add(menuItem);
         //}

         if (lbxResultFound.SelectedItems.Count == 1)
         {
            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(MediaClipDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }

      }

      void manageTagMenuItem_Click(object sender, EventArgs e)
      {
         DBManageWindow window = new DBManageWindow("Tag4MediaClip");
         window.ShowDialog();

         RefreshContextMenu();
      }

      private void DeleteDatabaseRecordMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
            return;

         try
         {
            List<MediaClip> clips = lbxResultFound.SelectedItems.Cast<MediaClip>().ToList();
            clips.ForEach(c => StaticAccessor.OkeDBAccessor.DeleteMediaClip(c, true));
            StaticAccessor.SubmitMyDBChanges();

            StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordFinished, clips.Count);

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
            List<MediaClip> clips = lbxResultFound.SelectedItems as List<MediaClip>;
            List<string> files = (from k in clips select k.Path).ToList();
            clips.ForEach(c => StaticAccessor.OkeDBAccessor.DeleteMediaClip(c, true));
            StaticAccessor.SubmitMyDBChanges();

            int deletedFileCount = 0;

            foreach (string file in files)
            {
               if (string.IsNullOrEmpty(file) || !File.Exists(file))
               {
                  LocalLog.Trace(string.Format("File does not exists: {0}", file));
                  continue;
               }

               try
               {
                  File.Delete(file);
                  deletedFileCount++;
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFinished, clips.Count,
               clips.Count, deletedFileCount);

            if (clips.Count != deletedFileCount)
            {
               message += "\n" + string.Format(Properties.Resources.P_FailedToDeleteFileCount,
                  clips.Count - deletedFileCount);
            }

            MessageBox.Show(message, Properties.Resources.N_Result, MessageBoxButton.OK, MessageBoxImage.Information);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      void DeleteSelectedItemsMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_ConfirmToDeleteSelectedItems, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);
         if (result == MessageBoxResult.Yes)
         {
            foreach (MediaClip clip in lbxResultFound.SelectedItems)
            {
               StaticAccessor.OkeDBAccessor.DeleteMediaClip(clip);
            }

            RefreshList();
         }
      }

      void DeleteSelectedItemsWithFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_ConfirmToDeleteSelectedItemsWithFile, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);
         if (result == MessageBoxResult.Yes)
         {
            foreach (MediaClip clip in lbxResultFound.SelectedItems)
            {
               try
               {
                  if (string.IsNullOrEmpty(clip.Path) &&
                     File.Exists(clip.Path))
                     File.Delete(clip.Path);
               }
               catch (Exception ex)
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_FailedToDelete, clip.Path), Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Question);
                  LocalLog.WriteMessage(string.Format(Properties.Resources.P_FailedToDelete, clip.Path) + ex.Message);
               }

               StaticAccessor.OkeDBAccessor.DeleteMediaClip(clip);
            }

            RefreshList();
         }
      }

      private void Preview_Click(object sender, RoutedEventArgs e)
      {
         if (lbxResultFound.SelectedItems.Count != 1)
            return;

         MediaClip m = lbxResultFound.SelectedItems[0] as MediaClip;
         StaticAccessor.KTVRoom.PreviewFile(m.Path);
      }

      void addNewTag_NewTagAdded(object sender, EventArgs e)
      {
         //hide context menu
         lbxResultFound.Focus();
         RefreshContextMenu();
      }

      private void MediaClipDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         MediaClip mediaClip = lbxResultFound.SelectedItem as MediaClip;
         if (mediaClip == null)
            return;

         MediaClipDetailWindow window = new MediaClipDetailWindow();
         window.MediaClipDetailsControl.MediaClip = mediaClip;
         window.ShowDialog();
      }

      private void TagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (lbxResultFound.SelectedItems.Count == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         List<MediaClipTag> mediaClipTags = new List<MediaClipTag>();
         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
            {
               if (mediaClip.ID == null)
               {
                  //TODO: add warning?
                  continue;
               }
               var existedTagging = StaticAccessor.OkeDBAccessor.Database.MediaClipTag.Where(
                   tagging => tagging.MediaClipID == mediaClip.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
               if (existedTagging.Count() > 0)
                  continue;

               MediaClipTag mediaClipTag = new MediaClipTag()
               {
                  OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                  MediaClipID = mediaClip.ID.Value,
                  TagID = tag.ID,
               };
               mediaClipTags.Add(mediaClipTag);
            }
            StaticAccessor.OkeDBAccessor.Database.MediaClipTag.InsertAllOnSubmit<MediaClipTag>(mediaClipTags);
            StaticAccessor.SubmitMyDBChanges();

            if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
              tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
            {
               List<Guid> ids = new List<Guid>();
               foreach (MediaClip m in lbxResultFound.SelectedItems)
               {
                  ids.Add(m.ID.Value);
               }
               StaticAccessor.OkeDBAccessor.UpdateMyFavoriteMediaClipCache(ids);
            }
         }
         else
         {
            //remove tagging
            foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
            {
               var existedTagging = StaticAccessor.OkeDBAccessor.Database.MediaClipTag.Where(
                   tagging => tagging.MediaClipID == mediaClip.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
               if (existedTagging.Count() == 0)
                  continue;
               mediaClipTags.AddRange(existedTagging);
            }
            StaticAccessor.OkeDBAccessor.Database.MediaClipTag.DeleteAllOnSubmit(mediaClipTags);
            StaticAccessor.SubmitMyDBChanges();

            if (StaticAccessor.OkeDBAccessor.TagMyFavorite != null &&
              tag.ID == StaticAccessor.OkeDBAccessor.TagMyFavorite.ID)
            {
               List<Guid> ids = new List<Guid>();
               foreach (MediaClip m in lbxResultFound.SelectedItems)
               {
                  ids.Add(m.ID.Value);
               }
               StaticAccessor.OkeDBAccessor.UpdateMyFavoriteMediaClipCache(ids, true);
            }
         }

         foreach (MediaClip m in lbxResultFound.SelectedItems)
         {
            ListViewItem lvi = lbxResultFound.ItemContainerGenerator.ContainerFromItem(m) as ListViewItem;
            Image img = GetImage(lvi, "MyFavorite") as Image;
            if (img != null)
               img.GetBindingExpression(Image.VisibilityProperty).UpdateTarget();
         }

         RefreshContextMenu();

         if (Search.Instance.MediaClipSearchOption.SelectedTag != null)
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

      private void lbxResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshContextMenu();

         if (StaticAccessor.Configuration.EnableSingleClickToAddItem &&
            lbxResultFound.SelectedItems.Count == 1)
         {
            OnAddMediaToListCommand(this, null);
         }
      }

      private void lbxResultFound_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         object item = null;

         item = GetElementFromPoint(lbxResultFound, e.GetPosition(lbxResultFound));

         if (item == null || !(item is MediaClip))
            return;

         //AppCommands.AddMediaToList.Execute(null, null);
         OnAddMediaToListCommand(this, null);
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
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#endif
            return null;
         }
      }

      private void MyMouseWheelH(object sender, RoutedEventArgs e)
      {
         Decorator border = VisualTreeHelper.GetChild(lbxResultFound, 0) as Decorator;//Border is the first child of a Listview
         ScrollViewer scroll = border.Child as ScrollViewer;

         if (scroll.ComputedVerticalScrollBarVisibility != System.Windows.Visibility.Visible)
         {
            MouseWheelEventArgs eargs = (MouseWheelEventArgs)e;
            double x = (double)eargs.Delta;
            double y = scroll.HorizontalOffset;
            scroll.ScrollToHorizontalOffset(y - x);
         }
      }

      private void ItemAddToPlayListButton_Click(object sender, RoutedEventArgs e)
      {
         Button button = sender as Button;
         MediaClip m = button.Tag as MediaClip;

         if (m == null)
            return;

         lbxResultFound.SelectedItems.Clear();
         lbxResultFound.SelectedItems.Add(m);

         OnAddMediaToListCommand(this, null);
      }

      private void lbxResultFound_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         try
         {

            if (!this.IsLoaded ||
               !this.IsInitialized ||
               (lbxResultFound != null && lbxResultFound.Items != null && lbxResultFound.Items.Count == 0))
               return;
            double rowheight = 32;
            try
            {
               ListViewItem lvi = lbxResultFound.ItemContainerGenerator.ContainerFromItem(lbxResultFound.Items[0]) as ListViewItem;
               rowheight = lvi.ActualHeight;
            }
            catch(Exception ex2)
            {
#if DEBUG
               ExceptionHandler.HandleException(ex2);
#endif
            }

            if (rowheight <= 0)
               return;

            int rows = Convert.ToInt32(Math.Floor((lbxResultFound.ActualHeight - 34.0) / rowheight));
            if (rows > 100)
               rows = 100;

            if (rows <= 0)
               rows = 10;

            if (rows != MediaClipSearchResult.Instance.MaxResultInPageCount)
            {
               MediaClipSearchResult.Instance.MaxResultInPageCount = rows;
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
            case "Name":
               if (e.Direction == ListSortDirection.Ascending)
                  MediaClipSearchResult.Instance.Results = (from k in MediaClipSearchResult.Instance.Results
                                                      orderby k.Name
                                                      select k).AsEnumerable();
               else
                  MediaClipSearchResult.Instance.Results = (from k in MediaClipSearchResult.Instance.Results
                                                      orderby k.Name
                                                      descending
                                                      select k).AsEnumerable();
               break;
            case "DateRecorded":
               if (e.Direction == ListSortDirection.Ascending)
                  MediaClipSearchResult.Instance.Results = (from k in MediaClipSearchResult.Instance.Results
                                                            orderby k.DateRecorded
                                                            select k).AsEnumerable();
               else
                  MediaClipSearchResult.Instance.Results = (from k in MediaClipSearchResult.Instance.Results
                                                            orderby k.DateRecorded
                                                            descending
                                                            select k).AsEnumerable();
               break;
         }

         //force to refresh
         MediaClipSearchResult.Instance.ShowRecordStart = 1;
      }
   }
}
