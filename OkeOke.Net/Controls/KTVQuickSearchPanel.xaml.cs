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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for KTVQuickSearchPanel.xaml
    /// </summary>
    public partial class KTVQuickSearchPanel : MediaSelectionBase
    {
        public List<KTVType> KTVTypes = new List<KTVType>();
        public List<Tag> Tags = new List<Tag>();
        public List<LanguageNameMapping> Languages = new List<LanguageNameMapping>();

       public bool OrderByDateAdded = false;

        private ObservableCollection<KTV> _ktvs = new ObservableCollection<KTV>();

        private System.Timers.Timer _startSearchTimer;

        private object SelectedItem
        {
           get 
           {
              if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
                 return lbxResultFound.SelectedItem;
              else
                 return lvResultFound.SelectedItem; 
           }
        }

        private IEnumerable<KTV> SelectedItems
        {
           get
           {
              if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
                 return lbxResultFound.SelectedItems.Cast<KTV>();
              else
                 return lvResultFound.SelectedItems.Cast<KTV>();
           }
        }

        private DragHelper _listboxDragHelper;

        private DragHelper _listviewDragHelper;

        public KTVQuickSearchPanel()
        {
           InitializeComponent();

           if (DesignerProperties.GetIsInDesignMode(this))
              return;

           SelectedSingerType = OkeDBHelper.AllSingerType;

           searchKTV.FiltersChanged += new EventHandler(searchKTV_FiltersChanged);
           searchKTV.btnShowAll.Click += new RoutedEventHandler(btnShowAll_Click);

           OkeDBHelper.SingerTypesNameChanged += new EventHandler(OkeDBHelper_SingerTypesNameChanged);

           StaticAccessor.Configuration.VKeyboardVisibilityChanged += new EventHandler(Configuration_VKeyboardVisibilityChanged);
           
           StaticAccessor.OkeDBAccessor.KTVTypeAddedRemoved += new EventHandler(OkeDBAccessor_KTVTypeAddedRemoved);
           StaticAccessor.OkeDBAccessor.LanguageAddedRemoved += new EventHandler(OkeDBAccessor_LanguageAddedRemoved);

           BuildDataBinding();

           _startSearchTimer = new System.Timers.Timer(250);
           _startSearchTimer.Elapsed += new ElapsedEventHandler(_startSearchTimer_Elapsed);

           listDockPanel.Children.Clear();

           if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
           {
              listDockPanel.Children.Clear();
              listDockPanel.Children.Add(lbxResultFound);
           }
           else
           {
              listDockPanel.Children.Clear();
              listDockPanel.Children.Add(lvResultFound);
           }

           RefreshColumnVisibility();

           lvResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);

           this.Loaded += new RoutedEventHandler(KTVQuickSearchPanel_Loaded);
        }

        void KTVQuickSearchPanel_Loaded(object sender, RoutedEventArgs e)
        {
           ListBoxDragDropDataProvider callback = new ListBoxDragDropDataProvider(lbxResultFound);
           _listboxDragHelper = new DragHelper(lbxResultFound, callback, StaticAccessor.MainWindow.backgroundPanel);

           ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lvResultFound);
           _listviewDragHelper = new DragHelper(lvResultFound, callback2, StaticAccessor.MainWindow.backgroundPanel);
        }

        void OkeDBAccessor_LanguageAddedRemoved(object sender, EventArgs e)
        {
           this.Dispatcher.BeginInvoke(new Action(() =>
           {
              Languages.Clear();
              Languages.Add(OkeDBHelper.AllLanguage);
              var names = (from map in _okeDBAccessor.Database.LanguageNameMapping
                           where map.Target.Equals(StaticAccessor.Configuration.CultureInfo)
                           select map).ToList();

              Languages.AddRange(names);
           }));
        }

        void OkeDBAccessor_KTVTypeAddedRemoved(object sender, EventArgs e)
        {
           this.Dispatcher.BeginInvoke(new Action(() =>
           {
              KTVTypes.Clear();
              KTVTypes.Add(OkeDBHelper.AllKTVType);
              KTVTypes.AddRange(_okeDBAccessor.Database.KTVType.ToArray());
           }));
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

        void _startSearchTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
           _startSearchTimer.Stop();
           this.Dispatcher.BeginInvoke(new Action(() =>
                       {
                           RefreshList(false);
                       }));
        }

        void Configuration_VKeyboardVisibilityChanged(object sender, EventArgs e)
        {
            searchKTV.txtFilter.SetValue(VirtualKeyboard.AttachVirtualKeyboardProperty, StaticAccessor.Configuration.EnableVirtualKeyboard);
        }

        void OkeDBHelper_SingerTypesNameChanged(object sender, EventArgs e)
        {
            foreach (KeyValuePair<string, int> singerType in OkeDBHelper.SingerTypesWithAll)
            {
                if (singerType.Value == SelectedSingerType.Value)
                {
                    SelectedSingerType = singerType;
                    break;
                }
            }
        }

        public override void UpdateDropDownList()
        {
            KTVTypes.Clear();
            KTVTypes.Add(OkeDBHelper.AllKTVType);
            KTVTypes.AddRange(_okeDBAccessor.Database.KTVType.ToArray());

            Tags.Clear();
            Tags.AddRange(_okeDBAccessor.Database.Tag.Where((t) => t.Oker == null || t.Oker == _okeDBAccessor.CurrentOker).ToArray());

            Languages.Clear();
            Languages.Add(OkeDBHelper.AllLanguage);
 
            var names = (from map in _okeDBAccessor.Database.LanguageNameMapping
                         where map.Target.Equals(StaticAccessor.Configuration.CultureInfo)
                         select map).ToList();

            Languages.AddRange(names);
          
            cboKTVType.SelectedIndex = 0;
            cboSingerType.SelectedIndex = 0;
            cboLanguage.SelectedIndex = 0;

            RefreshList(false);
        }

        public override void UpdateSearchOption()
        {
            StringBuilder option = new StringBuilder();

            if (SelectedKTVType != OkeDBHelper.AllKTVType)
            {
                option.AppendFormat("{0}, ", SelectedKTVType.Name);
            }

            if (SelectedLanguage != OkeDBHelper.AllLanguage)
            {
               option.AppendFormat("{0}, ", SelectedLanguage.TranslatedName);
            }

            if (SelectedSingerType.Key != null &&
                SelectedSingerType.Key != Properties.Resources.N_All)
            {
                option.AppendFormat("{0}, ", SelectedSingerType.Key);
            }

            if (tagSelectionControl.SelectedTags.Count != 0)
            {
                //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
                foreach (Tag tag in tagSelectionControl.SelectedTags)
                {
                    option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
                }
            }

            this.SearchOption = option.ToString();

            if (searchKTV.Filters.Count > 0)
            {
                RefreshList(false);
            }
        }

        protected override void _UpdateTagSelectionControl()
        {
            tagSelectionControl.OkeDBAccessor = _okeDBAccessor;
        }

        private void BuildDataBinding()
        {
            Binding binding;

            #region Singer Type
            binding = new Binding();
            binding.Source = OkeDBHelper.SingerTypesWithAll;
            binding.Mode = BindingMode.OneWay;
            cboSingerType.SetBinding(ComboBox.ItemsSourceProperty, binding);
            cboSingerType.DisplayMemberPath = "Key";

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("SelectedSingerType");
            binding.Mode = BindingMode.TwoWay;
            cboSingerType.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            #region KTV Type
            binding = new Binding();
            binding.Source = KTVTypes;
            binding.Mode = BindingMode.OneWay;
            cboKTVType.SetBinding(ComboBox.ItemsSourceProperty, binding);
            cboKTVType.DisplayMemberPath = "Name";

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("SelectedKTVType");
            binding.Mode = BindingMode.TwoWay;
            cboKTVType.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            #region KTV language
            binding = new Binding();
            binding.Source = Languages;
            binding.Mode = BindingMode.OneWay;
            cboLanguage.SetBinding(ComboBox.ItemsSourceProperty, binding);
            cboLanguage.DisplayMemberPath = "TranslatedName";

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("SelectedLanguage");
            binding.Mode = BindingMode.TwoWay;
            cboLanguage.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            #region Tag
            //binding = new Binding();
            //binding.Source = Tags;
            //binding.Mode = BindingMode.OneWay;
            //cboTag.SetBinding(ComboBox.ItemsSourceProperty, binding);
            //cboTag.DisplayMemberPath = "Name";

            //binding = new Binding();
            //binding.Source = this;
            //binding.Path = new PropertyPath("SelectedTag");
            //binding.Mode = BindingMode.TwoWay;
            //cboTag.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion
        }

        void btnShowAll_Click(object sender, RoutedEventArgs e)
        {
            RefreshList(true);
        }

        void searchKTV_FiltersChanged(object sender, EventArgs e)
        {
           _startSearchTimer.Stop();
           _startSearchTimer.Start();
        }

        public void RefreshList(bool loadAll)
        {
            try
            {
                if (_okeDBAccessor == null)
                    return;

                StaticAccessor.PlayListManager.RebuildCacheIDs();

                if (searchKTV.Filters.Count == 0 &&
                    tagSelectionControl.SelectedTags.Count == 0 &&
                    SelectedKTVType == OkeDBHelper.AllKTVType &&
                    SelectedSingerType.Value == OkeDBHelper.AllSingerType.Value &&
                    SelectedLanguage == OkeDBHelper.AllLanguage)
                {
                    Binding nullbinding = new Binding();
                    nullbinding.Source = null;
                    if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
                    {
                       BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, nullbinding);
                    }
                    else
                    {
                       BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, nullbinding);
                    }
                    //BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, nullbinding);
                    searchKTV.lblResultCount.Text = "0";
                    return;
                }

                Cursor = Cursors.Wait;

                //get tags
                List<Tag> ktvTags = new List<Tag>();
                List<Tag> singerTags = new List<Tag>();
                foreach (Tag tag in tagSelectionControl.SelectedTags)
                {
                    if (tag.Type == (int)TagType.KTV)
                    {
                        ktvTags.Add(tag);
                    }
                    else if (tag.Type == (int)TagType.Singer)
                    {
                        singerTags.Add(tag);
                    }
                    else if (tag.Type == (int)TagType.Any)
                    {
                        ktvTags.Add(tag);
                        singerTags.Add(tag);
                    }
                }


                List<KTV> results = _okeDBAccessor.FindKTVs_old(
                    _okeDBAccessor.Database.KTV.AsEnumerable<KTV>(),
                    searchKTV.Filters,
                    ktvTags,
                    SelectedKTVType == OkeDBHelper.AllKTVType ? null : SelectedKTVType,
                    searchKTV.Filters,
                    singerTags,
                    SelectedSingerType.Value,
                    SelectedLanguage == OkeDBHelper.AllLanguage? null: SelectedLanguage.Source,
                    StaticAccessor.Configuration.QuickSearchOption,
                    false,
                    OrderByDateAdded,
                    loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum,
                    searchKTV.txtFilter.Text).ToList();

                if (!loadAll && results.Count == StaticAccessor.Configuration.MaxSearchResultsNum)
                {
                    searchKTV.lblResultCount.Text = string.Format(">{0}", results.Count);
                    searchKTV.btnShowAll.Visibility = Visibility.Visible;
                }
                else
                {
                    searchKTV.lblResultCount.Text = results.Count.ToString();
                    searchKTV.btnShowAll.Visibility = Visibility.Collapsed;
                }

                _ktvs = new ObservableCollection<KTV>(results);

                CollectionViewSource cvs = new CollectionViewSource();
                cvs.Source = _ktvs;

                Binding binding = new Binding();
                binding.Source = cvs;

                if (_ktvs.Count > 100 &&
                   StaticAccessor.Configuration.UseListBoxInQuickSearch)
                {
                   StaticAccessor.Configuration.UseListBoxInQuickSearch = false;
                   StaticAccessor.Configuration.Save();

                   listDockPanel.Children.Clear();
                   listDockPanel.Children.Add(lvResultFound);

                   RefreshContextMenu();
                }

                if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
                {
                   PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
                   groupdesc.Converter = ConvertersHolder.SingerNameConverter;
                   cvs.GroupDescriptions.Add(groupdesc);
                   BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, binding);
                }
                else
                {
                   BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, binding);

                   //resize column
                   foreach (GridViewColumn column in (lvResultFound.View as GridView).Columns)
                   {
                      column.Width = column.ActualWidth;
                      column.Width = double.NaN;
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
                OrderByDateAdded = false;
            }
        }

        private void lbxResultFound_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
           object item = null;

           item = GetElementFromPoint(lbxResultFound, e.GetPosition(lbxResultFound));

           if (item == null || !(item is KTV))
              return;

           OnAddMediaToListCommand(this, null);
            //AppCommands.AddMediaToList.Execute(null, null);
        }

        private object GetElementFromPoint(ListBox box, Point point)
        {
           try
           {
              UIElement element = (UIElement)box.InputHitTest(point);
              if (element == null)
                 return null;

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

        private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
        {
            if (SelectedItems.Count() == 0)
                return;

            List<PlayItem> playItems = new List<PlayItem>();
            foreach (KTV ktv in SelectedItems)
            {
                PlayItem item = new PlayItem(_okeDBAccessor.CurrentOker, ktv);
                if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
                {
                    if (item.SelectedAudioTrack != null)
                    {
                        if (item.KTV.AidOrg != null)
                            item.SelectedAudioTrack = item.KTV.AidOrg.Value;
                    }
                    else if(item.SelectedAudioChannel!= null)
                    {
                        item.SelectedAudioChannel = item.SelectedAudioChannel == OkeOke.ZMPlayer.AudioChannel.Left ? OkeOke.ZMPlayer.AudioChannel.Right : OkeOke.ZMPlayer.AudioChannel.Left;
                    }
                }
                playItems.Add(item);

            }

            OnPlayItemsAdded(new PlayItemsAddedEventArgs(playItems));

           //refresh binding?
            //if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
            //{
            //   foreach(KTV ktv in lvResultFound.SelectedItems)
            //   {
            //      ListViewItem item = lvResultFound.ItemContainerGenerator.ContainerFromItem(ktv) as ListViewItem;

            //      UIElement element = item;
            //      while (!(element is Image))
            //      {
            //         element = VisualTreeHelper.GetChild(element, 0) as UIElement;
            //      }
                  
            //   }
            //}

        }

        private void Expander_Click(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is Button && (e.OriginalSource as Button).Name == "ClearButton")
            {
                SelectedKTVType = OkeDBHelper.AllKTVType;
                SelectedSingerType = OkeDBHelper.AllSingerType;
                SelectedLanguage = OkeDBHelper.AllLanguage;
                tagSelectionControl.SelectedTags.Clear();

                UpdateSearchOption();
            }
        }

        private void cboSingerType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSearchOption();
        }

        private void cboKTVType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSearchOption();
        }

        private void tagSelectionControl_SearchOptionChanged(object sender, EventArgs e)
        {
            UpdateSearchOption();
        }

        private void KTVDetailMenuItem_Click(object sender, RoutedEventArgs e)
        {
            KTV ktv = SelectedItem as KTV;
            if (ktv == null)
                return;

            KTVDetailWindow window = new KTVDetailWindow();
            window.Left = this.PointToScreen(new Point(0, 0)).X;
            window.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
            window.KTVDetailsControl.KTV = ktv;
            window.ShowDialog();
        }

        private void Preview_Click(object sender, RoutedEventArgs e)
        {
           if (SelectedItems.Count() != 1)
              return;

           KTV ktv = SelectedItems.First();
           if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
           {
              if (!StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
              {
                 StaticAccessor.Configuration.UseIntegratedPlayerToPreview = true;
                 StaticAccessor.Configuration.Save();

                 StaticAccessor.MainWindow.Configuration_EnablePreviewPlayerChanged(this, null);
              }
              StaticAccessor.PreviewPlayer.Play(ktv.Path);
           }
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
                foreach (KTV ktv in SelectedItems)
                {
                    var existedTagging = StaticAccessor.OkeDBAccessor.Database.KTVTag.Where(
                        tagging => tagging.KTVID == ktv.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
                    if (existedTagging.Count() > 0)
                        continue;

                    KTVTag ktvTag = new KTVTag()
                    {
                        OkerID = _okeDBAccessor.CurrentOker.ID,
                        KTVID = ktv.ID.Value,
                        TagID = tag.ID,
                    };
                    ktvTags.Add(ktvTag);
                }
                _okeDBAccessor.Database.KTVTag.InsertAllOnSubmit<KTVTag>(ktvTags);
                _okeDBAccessor.Database.SubmitChanges();
            }
            else
            {
                //remove tagging
                foreach (KTV ktv in SelectedItems)
                {
                    var existedTagging = StaticAccessor.OkeDBAccessor.Database.KTVTag.Where(
                        tagging => tagging.KTVID == ktv.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
                    if (existedTagging.Count() == 0)
                        continue;
                    ktvTags.AddRange(existedTagging);
                }
                _okeDBAccessor.Database.KTVTag.DeleteAllOnSubmit(ktvTags);
                _okeDBAccessor.Database.SubmitChanges();
            }

            RefreshContextMenu();
        }

        protected override void _accessor_TagChanged(object sender, EventArgs e)
        {
            RefreshContextMenu();
        }

        private void RefreshContextMenu()
        {
            lbxResultFound.ContextMenu = null;
            lvResultFound.ContextMenu = null;
           
            ContextMenu menu = new ContextMenu();

            MenuItem menuItem;

            if (SelectedItems.Count() == 1 &&
               !StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               menuItem = new MenuItem();
               menuItem.Header = Properties.Resources.N_Preview;
               menuItem.Click += new RoutedEventHandler(Preview_Click);
               menu.Items.Add(menuItem);
               menu.Items.Add(new Separator());
            }

            menuItem = new MenuItem();
            if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
            {
               menuItem.Header = Properties.Resources.N_SwitchToListView;
               menuItem.Click += new RoutedEventHandler(SwitchToListView_Click);
               menu.Items.Add(menuItem);
            }
            else
            {
               menuItem.Header = Properties.Resources.N_SwitchToListBox;
               menuItem.Click += new RoutedEventHandler(SwitchToListBox_Click);
               menu.Items.Add(menuItem);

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
            }
           
            if (SelectedItems.Count() == 0)
            {
               lbxResultFound.ContextMenu = menu;
               lvResultFound.ContextMenu = menu;
               return;
            }

            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_Tag;
            menu.Items.Add(menuItem);

            //get shown tags
            var allTags = from tag in _okeDBAccessor.Database.Tag
                          where (_okeDBAccessor.CurrentOker != null && (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null))
                            && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                          orderby tag.Name
                          select tag;

            var shownTags = from tag in _okeDBAccessor.Database.Tag
                            where (_okeDBAccessor.CurrentOker != null && (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null))
                              && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                            select tag;
            foreach (KTV ktv in SelectedItems)
            {
                var shownTagsForKTV = (from ktvTag in _okeDBAccessor.Database.KTVTag
                                       where ktvTag.KTVID == ktv.ID && ktvTag.Oker == _okeDBAccessor.CurrentOker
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

            lbxResultFound.ContextMenu = menu;
            lvResultFound.ContextMenu = menu;
        }

        void addNewTag_NewTagAdded(object sender, EventArgs e)
        {
            //hide context menu
           if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
              lbxResultFound.Focus();
           else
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
              worker.Show();
           }
        }

        private void cboLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
           UpdateSearchOption();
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

        private void SwitchToListView_Click(object sender, RoutedEventArgs e)
        {
           try
           {
              StaticAccessor.Configuration.UseListBoxInQuickSearch = false;
              StaticAccessor.Configuration.Save();

              listDockPanel.Children.Clear();
              listDockPanel.Children.Add(lvResultFound);

              CollectionViewSource cvs = new CollectionViewSource();
              cvs.Source = _ktvs;

              Binding binding = new Binding();
              binding.Source = cvs;

              if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
              {
                 PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
                 groupdesc.Converter = ConvertersHolder.SingerNameConverter;
                 cvs.GroupDescriptions.Add(groupdesc);
                 BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, binding);
              }
              else
              {
                 BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, binding);

                 //resize column
                 foreach (GridViewColumn column in (lvResultFound.View as GridView).Columns)
                 {
                    column.Width = column.ActualWidth;
                    column.Width = double.NaN;
                 }

              }

              RefreshContextMenu();
           }
           catch (Exception ex)
           {
              ExceptionHandler.HandleException(ex);
           }
        }

        private void SwitchToListBox_Click(object sender, RoutedEventArgs e)
        {
           try
           {
              StaticAccessor.Configuration.UseListBoxInQuickSearch = true;
              StaticAccessor.Configuration.Save();

              listDockPanel.Children.Clear();
              listDockPanel.Children.Add(lbxResultFound);

              CollectionViewSource cvs = new CollectionViewSource();
              cvs.Source = _ktvs;

              Binding binding = new Binding();
              binding.Source = cvs;

              if (StaticAccessor.Configuration.UseListBoxInQuickSearch)
              {
                 PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
                 groupdesc.Converter = ConvertersHolder.SingerNameConverter;
                 cvs.GroupDescriptions.Add(groupdesc);
                 BindingOperations.SetBinding(lbxResultFound, ListBox.ItemsSourceProperty, binding);
              }
              else
              {
                 BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, binding);

                 //resize column
                 foreach (GridViewColumn column in (lvResultFound.View as GridView).Columns)
                 {
                    column.Width = column.ActualWidth;
                    column.Width = double.NaN;
                 }
              }

              RefreshContextMenu();
           }
           catch (Exception ex)
           {
              ExceptionHandler.HandleException(ex);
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
                 column.Width = column.ActualWidth;
                 column.Width = double.NaN;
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

        private void lvResultFound_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {

        }
       
        private void ItemAddToPlayListButton_Click(object sender, RoutedEventArgs e)
        {
           Button button = sender as Button;
           KTV ktv = button.Tag as KTV;

           if (ktv == null)
              return;

           lvResultFound.SelectedItems.Clear();
           lvResultFound.SelectedItems.Add(ktv);

           OnAddMediaToListCommand(this, null);
        }

        private void ItemAddToPlayListButtonListBox_Click(object sender, RoutedEventArgs e)
        {
           Button button = sender as Button;
           KTV ktv = button.Tag as KTV;

           if (ktv == null)
              return;

           lbxResultFound.SelectedItems.Clear();
           lbxResultFound.SelectedItems.Add(ktv);

           OnAddMediaToListCommand(this, null);
        }
    }
}
