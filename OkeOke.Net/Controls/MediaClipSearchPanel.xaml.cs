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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for MediaClipSearchPanel.xaml
    /// </summary>
    public partial class MediaClipSearchPanel : MediaSelectionBase
    {
        public List<Tag> Tags = new List<Tag>();

        private ObservableCollection<MediaClip> _mediaClips = new ObservableCollection<MediaClip>();

        public MediaClipSearchPanel()
        {
            InitializeComponent();

            if (DesignerProperties.GetIsInDesignMode(this))
               return;

            searchMediaClip.FiltersChanged += new EventHandler(searchMediaClip_FiltersChanged);
            searchMediaClip.btnShowAll.Click += new RoutedEventHandler(btnShowAll_Click);

            StaticAccessor.Configuration.VKeyboardVisibilityChanged += new EventHandler(Configuration_VKeyboardVisibilityChanged);

            lbxResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);

            this.Loaded += new RoutedEventHandler(MediaClipSearchPanel_Loaded);
        }

        DragHelper dragHelper;
        void MediaClipSearchPanel_Loaded(object sender, RoutedEventArgs e)
        {
           ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lbxResultFound);
           dragHelper = new DragHelper(lbxResultFound, callback2, StaticAccessor.MainWindow.backgroundPanel);
        }

        void btnShowAll_Click(object sender, RoutedEventArgs e)
        {
            RefreshList(true);
        }

        void searchMediaClip_FiltersChanged(object sender, EventArgs e)
        {
            RefreshList(false);
        }

        void Configuration_VKeyboardVisibilityChanged(object sender, EventArgs e)
        {
            searchMediaClip.txtFilter.SetValue(VirtualKeyboard.AttachVirtualKeyboardProperty, StaticAccessor.Configuration.EnableVirtualKeyboard);
        }

        protected override void _UpdateTagSelectionControl()
        {
            mediaClipTagSelectionControl.OkeDBAccessor = _okeDBAccessor;
        }

        protected override void _accessor_TagChanged(object sender, EventArgs e)
        {
            RefreshContextMenu();
        }

        private void Expander_Click(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is Button && (e.OriginalSource as Button).Name == "ClearButton")
            {
                mediaClipTagSelectionControl.SelectedTags.Clear();

                UpdateSearchOption();
            }
        }

        public override void UpdateSearchOption()
        {
            StringBuilder option = new StringBuilder();

            if (mediaClipTagSelectionControl.SelectedTags.Count != 0)
            {
                //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
                foreach (Tag tag in mediaClipTagSelectionControl.SelectedTags)
                {
                    option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
                }
            }

            this.SearchOption = option.ToString();

            if (searchMediaClip.Filters.Count > 0)
            {
                RefreshList(false);
            }
        }

        public void RefreshList(bool loadAll)
        {
            try
            {
                if (_okeDBAccessor == null)
                    return;

                StaticAccessor.PlayListManager.RebuildCacheIDs();

                if (searchMediaClip.Filters.Count == 0 &&
                    mediaClipTagSelectionControl.SelectedTags.Count == 0)
                {
                    Binding nullbinding = new Binding();
                    nullbinding.Source = null;
                    BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, nullbinding);
                    searchMediaClip.lblResultCount.Text = "0";
                    return;
                }

                Cursor = Cursors.Wait;

                List<MediaClip> results = _okeDBAccessor.FindMediaClips(
                    _okeDBAccessor.Database.MediaClip.AsEnumerable<MediaClip>(),
                    searchMediaClip.Filters,
                    mediaClipTagSelectionControl.SelectedTags.ToList(),
                    StaticAccessor.Configuration.QuickSearchOption,
                    loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

                if (!loadAll && results.Count == StaticAccessor.Configuration.MaxSearchResultsNum)
                {
                    searchMediaClip.lblResultCount.Text = string.Format(">{0}", results.Count);
                    searchMediaClip.btnShowAll.Visibility = Visibility.Visible;
                }
                else
                {
                    searchMediaClip.lblResultCount.Text = results.Count.ToString();
                    searchMediaClip.btnShowAll.Visibility = Visibility.Collapsed;
                }

                _mediaClips = new ObservableCollection<MediaClip>(results);

                CollectionViewSource cvs = new CollectionViewSource();
                cvs.Source = _mediaClips;

                //PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
                //groupdesc.Converter = ConvertersHolder.SingerNameConverter;
                //cvs.GroupDescriptions.Add(groupdesc);

                Binding binding = new Binding();
                binding.Source = cvs;
                BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, binding);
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

        private void mediaClipTagSelectionControl_SearchOptionChanged(object sender, EventArgs e)
        {
            UpdateSearchOption();
        }

        private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
        {
            if (lbxResultFound.SelectedItems.Count == 0)
                return;

            List<PlayItem> playItems = new List<PlayItem>();
            foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
            {
                playItems.Add(new PlayItem(_okeDBAccessor.CurrentOker, mediaClip));
            }

            OnPlayItemsAdded(new PlayItemsAddedEventArgs(playItems));
        }

        private void RefreshContextMenu()
        {
            lbxResultFound.ContextMenu = null;

            if (lbxResultFound.SelectedItems.Count == 0)
            {
                return;
            }

            ContextMenu menu = new ContextMenu();
            MenuItem menuItem;

            if (lbxResultFound.SelectedItems.Count == 1 && 
               !StaticAccessor.Configuration.IntegratePlayerInMainUI)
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
            var allTags = from tag in _okeDBAccessor.Database.Tag
                          where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                            && (tag.Type == (int)TagType.MediaClip || tag.Type == (int)TagType.Any)
                          orderby tag.Name
                          select tag;

            var shownTags = from tag in _okeDBAccessor.Database.Tag
                            where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                              && (tag.Type == (int)TagType.MediaClip || tag.Type == (int)TagType.Any)
                            select tag;
            foreach (MediaClip mediaClip in lbxResultFound.SelectedItems)
            {
                var shownTagsForMediaClip = (from mediaClipTag in _okeDBAccessor.Database.MediaClipTag
                                       where mediaClipTag.MediaClipID == mediaClip.ID && mediaClipTag.Oker == _okeDBAccessor.CurrentOker
                                       select mediaClipTag.Tag).Distinct();
                shownTags = shownTags.Intersect(shownTagsForMediaClip);
            }

            //create menu item
            foreach (Tag tag in allTags)
            {
                MenuItem tagMenuItem = new MenuItem();

                tagMenuItem.Header = tag.Name;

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

            if (lbxResultFound.SelectedItems.Count == 1)
            {
                menuItem = new MenuItem();
                menuItem.Header = Properties.Resources.N_DetailsEllipsis;
                menuItem.Click += new RoutedEventHandler(MediaClipDetailMenuItem_Click);
                menu.Items.Add(menuItem);
            }

            lbxResultFound.ContextMenu = menu;
        }

        private void Preview_Click(object sender, RoutedEventArgs e)
        {
           if (lbxResultFound.SelectedItems.Count != 1)
              return;

           MediaClip m = lbxResultFound.SelectedItems[0] as MediaClip;
           if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
           {
              if (!StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
              {
                 StaticAccessor.Configuration.UseIntegratedPlayerToPreview = true;
                 StaticAccessor.Configuration.Save();

                 StaticAccessor.MainWindow.Configuration_EnablePreviewPlayerChanged(this, null);
              }
              StaticAccessor.PreviewPlayer.Play(m.Path);
           }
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
            window.Left = this.PointToScreen(new Point(0, 0)).X;
            window.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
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
                        OkerID = _okeDBAccessor.CurrentOker.ID,
                        MediaClipID = mediaClip.ID.Value,
                        TagID = tag.ID,
                    };
                    mediaClipTags.Add(mediaClipTag);
                }
                _okeDBAccessor.Database.MediaClipTag.InsertAllOnSubmit<MediaClipTag>(mediaClipTags);
                _okeDBAccessor.Database.SubmitChanges();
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
                _okeDBAccessor.Database.MediaClipTag.DeleteAllOnSubmit(mediaClipTags);
                _okeDBAccessor.Database.SubmitChanges();
            }

            RefreshContextMenu();
        }

        private void lbxResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshContextMenu();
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
    }
}
