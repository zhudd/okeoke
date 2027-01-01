using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Timers;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.Net.Converters;
using System.ComponentModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for KTVAdvancedSearchPanel.xaml
   /// </summary>
   public partial class KTVSearchSearchBySingerPanel : MediaSelectionBase
   {
      public List<KTVType> KTVTypes = new List<KTVType>();
      public List<Tag> SingerTags = new List<Tag>();
      public List<Tag> KTVTags = new List<Tag>();

      private ObservableCollection<KTV> _ktvs = new ObservableCollection<KTV>();
      private ObservableCollection<Singer> _singers = new ObservableCollection<Singer>();

      private System.Timers.Timer _startSearchSingerTimer;
      private System.Timers.Timer _startSearchKTVTimer;

      private DragHelper _listboxDragHelper;
      private DragHelper _listviewDragHelper;
      
      private IEnumerable<KTV> SelectedKTVs
      {
         get
         {
            if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
               return lvKTVResultFound.SelectedItems.Cast<KTV>();
            else
               return lbxKTVForSingerFound.SelectedItems.Cast<KTV>();
         }
      }

      private IEnumerable<Singer> SelectedSingers
      {
         get
         {
            if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
               return lvSingerResultFound.SelectedItems.Cast<Singer>();
            else
               return lbxSingerResultFound.SelectedItems.Cast<Singer>();
         }
      }

      public KTVSearchSearchBySingerPanel()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         SelectedKTVType = OkeDBHelper.AllKTVType;
         SelectedSingerType = OkeDBHelper.AllSingerType;

         OkeDBHelper.SingerTypesNameChanged += new EventHandler(OkeDBHelper_SingerTypesNameChanged);

         searchKTV.FiltersChanged += new EventHandler(searchKTV_FiltersChanged);
         searchKTV.btnShowAll.Click += new RoutedEventHandler(searchKTV_btnShowAll_Click);

         searchSinger.FiltersChanged += new EventHandler(searchSinger_FiltersChanged);
         searchSinger.btnShowAll.Click += new RoutedEventHandler(searchSinger_btnShowAll_Click);

         StaticAccessor.Configuration.VKeyboardVisibilityChanged += new EventHandler(Configuration_VKeyboardVisibilityChanged);
         StaticAccessor.OkeDBAccessor.KTVTypeAddedRemoved += new EventHandler(OkeDBAccessor_KTVTypeAddedRemoved);

         BuildDataBinding();

         _startSearchSingerTimer = new System.Timers.Timer(250);
         _startSearchSingerTimer.Elapsed += new ElapsedEventHandler(_startSearchSingerTimer_Elapsed);

         _startSearchKTVTimer = new System.Timers.Timer(250);
         _startSearchKTVTimer.Elapsed += new ElapsedEventHandler(_startSearchKTVTimer_Elapsed);

         this.Loaded += new RoutedEventHandler(KTVSearchSearchBySingerPanel_Loaded);

         if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
         {
            lbxSingerResultFound.Visibility = System.Windows.Visibility.Collapsed;
            lvSingerResultFound.Visibility = System.Windows.Visibility.Visible;
         }
         else
         {
            lbxSingerResultFound.Visibility = System.Windows.Visibility.Visible;
            lvSingerResultFound.Visibility = System.Windows.Visibility.Collapsed;
         }

         if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
         {
            lbxKTVForSingerFound.Visibility = System.Windows.Visibility.Collapsed;
            lvKTVResultFound.Visibility = System.Windows.Visibility.Visible;
         }
         else
         {
            lbxKTVForSingerFound.Visibility = System.Windows.Visibility.Visible;
            lvKTVResultFound.Visibility = System.Windows.Visibility.Collapsed;
         }

         RefreshColumnVisibility();
      }

      void KTVSearchSearchBySingerPanel_Loaded(object sender, RoutedEventArgs e)
      {
         ListBoxDragDropDataProvider callback = new ListBoxDragDropDataProvider(lbxKTVForSingerFound);
         _listboxDragHelper = new DragHelper(lbxKTVForSingerFound, callback, StaticAccessor.MainWindow.backgroundPanel);

         ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lvKTVResultFound);
         _listviewDragHelper = new DragHelper(lvKTVResultFound, callback2, StaticAccessor.MainWindow.backgroundPanel);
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

      void Configuration_VKeyboardVisibilityChanged(object sender, EventArgs e)
      {
         searchSinger.txtFilter.SetValue(VirtualKeyboard.AttachVirtualKeyboardProperty, StaticAccessor.Configuration.EnableVirtualKeyboard);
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

         KTVTags.Clear();
         KTVTags.AddRange(_okeDBAccessor.Database.Tag.Where((t) => t.Oker == null || t.Oker == _okeDBAccessor.CurrentOker).ToArray());

         SingerTags.Clear();
         SingerTags.AddRange(_okeDBAccessor.Database.Tag.Where((t) => t.Oker == null || t.Oker == _okeDBAccessor.CurrentOker).ToArray());

         cboKTVType.SelectedIndex = 0;
         cboSingerType.SelectedIndex = 0;

         //force to load
         searchSinger.SearchString = string.Empty;
      }

      protected override void _UpdateTagSelectionControl()
      {
         singerTagSelectionControl.OkeDBAccessor = _okeDBAccessor;
         ktvTagSelectionControl.OkeDBAccessor = _okeDBAccessor;
      }

      protected override void _accessor_TagChanged(object sender, EventArgs e)
      {
         RefreshSingerContextMenu();
         RefreshKTVContextMenu();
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
      }

      void searchSinger_FiltersChanged(object sender, EventArgs e)
      {
         _startSearchSingerTimer.Stop();
         _startSearchSingerTimer.Start();
      }

      void searchKTV_FiltersChanged(object sender, EventArgs e)
      {
         _startSearchKTVTimer.Stop();
         _startSearchKTVTimer.Start();
      }

      void _startSearchSingerTimer_Elapsed(object sender, ElapsedEventArgs e)
      {
         _startSearchSingerTimer.Stop();
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            RefreshSingerList(false);
         }));
      }

      void _startSearchKTVTimer_Elapsed(object sender, ElapsedEventArgs e)
      {
         _startSearchKTVTimer.Stop();
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            RefreshKTVList(false);
         }));
      }

      void searchSinger_btnShowAll_Click(object sender, RoutedEventArgs e)
      {
         RefreshSingerList(true);
      }

      void searchKTV_btnShowAll_Click(object sender, RoutedEventArgs e)
      {
         RefreshKTVList(true);
      }

      private void RefreshKTVList(bool loadAll)
      {
         try
         {
            if (_okeDBAccessor == null)
               return;

            StaticAccessor.PlayListManager.RebuildCacheIDs();

            if (searchKTV.Filters.Count == 0 &&
                ktvTagSelectionControl.SelectedTags.Count == 0 &&
                SelectedKTVType == OkeDBHelper.AllKTVType &&
                SelectedSingerType.Value == OkeDBHelper.AllSingerType.Value)
            {
               //Binding nullbinding = new Binding();
               //nullbinding.Source = null;
               //BindingOperations.SetBinding(lbxKTVForSingerFound, ListBox.ItemsSourceProperty, nullbinding);
               //searchKTV.lblResultCount.Text = "0";
               //return;

               //force to load
               if (!searchKTV.txtFilter.IsFocused)
               {
                  searchKTV.SearchString = string.Empty;
                  return;
               }
            }

            if (searchKTV.Filters.Count == 0)
            {

            }

            Cursor = Cursors.Wait;

            //get tags
            List<Tag> ktvTags = ktvTagSelectionControl.SelectedTags.ToList();
            List<Tag> singerTags = singerTagSelectionControl.SelectedTags.ToList();

            List<KTV> ktvForSingers = new List<KTV>();

            foreach (Singer singer in SelectedSingers)
            {
               ktvForSingers.AddRange(singer.KTV);
            }

            //TODO: error
            List<KTV> results = _okeDBAccessor.FindKTVs_old(
                ktvForSingers,
                searchKTV.Filters,
                ktvTags,
                SelectedKTVType == OkeDBHelper.AllKTVType ? null : SelectedKTVType,
                searchKTV.Filters.Count > 0 ? searchKTV.Filters : new List<string>(new string[] { "*" }),
                singerTags,
                SelectedSingerType.Value,
                null,
                StaticAccessor.Configuration.QuickSearchOption,
                true,
                false,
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

            PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
            groupdesc.Converter = ConvertersHolder.SingerNameConverter;
            cvs.GroupDescriptions.Add(groupdesc);

            Binding binding = new Binding();
            binding.Source = cvs;
            BindingOperations.SetBinding(lbxKTVForSingerFound, ListBox.ItemsSourceProperty, binding);
            BindingOperations.SetBinding(lvKTVResultFound, ListView.ItemsSourceProperty, binding);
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

      public void RefreshSingerList(bool loadAll)
      {
         try
         {
            if (_okeDBAccessor == null)
               return;

            if (searchSinger.Filters.Count == 0 &&
                singerTagSelectionControl.SelectedTags.Count == 0 &&
                SelectedSingerType.Value == OkeDBHelper.AllSingerType.Value)
            {
               Binding nullbinding = new Binding();
               nullbinding.Source = null;
               BindingOperations.SetBinding(lbxSingerResultFound, ListBox.ItemsSourceProperty, nullbinding);
               BindingOperations.SetBinding(lvSingerResultFound, ListView.ItemsSourceProperty, nullbinding);
               searchKTV.lblResultCount.Text = "0";
               return;
            }

            Cursor = Cursors.Wait;

            //get tags
            List<Tag> singerTags = singerTagSelectionControl.SelectedTags.ToList();

            List<Singer> results = _okeDBAccessor.FindSingers(
                _okeDBAccessor.Database.Singer.AsEnumerable<Singer>(),
                searchSinger.Filters,
                singerTags,
                SelectedSingerType.Value,
                StaticAccessor.Configuration.QuickSearchOption,
                loadAll ? int.MaxValue : StaticAccessor.Configuration.MaxSearchResultsNum).ToList();

            if (!loadAll && results.Count == StaticAccessor.Configuration.MaxSearchResultsNum)
            {
               searchSinger.lblResultCount.Text = string.Format(">{0}", results.Count);
               searchSinger.btnShowAll.Visibility = Visibility.Visible;
            }
            else
            {
               searchSinger.lblResultCount.Text = results.Count.ToString();
               searchSinger.btnShowAll.Visibility = Visibility.Collapsed;
            }

            _singers = new ObservableCollection<Singer>(results);

            CollectionViewSource cvs = new CollectionViewSource();
            cvs.Source = _singers;

            Binding binding = new Binding();
            binding.Source = cvs;
            BindingOperations.SetBinding(lbxSingerResultFound, ListBox.ItemsSourceProperty, binding);
            BindingOperations.SetBinding(lvSingerResultFound, ListView.ItemsSourceProperty, binding);
            RefreshKTVList(false);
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

      private void SingerExpander_Click(object sender, RoutedEventArgs e)
      {
         if (e.OriginalSource.GetType() == typeof(Button))
         {
            SelectedSingerType = OkeDBHelper.AllSingerType;
            singerTagSelectionControl.SelectedTags.Clear();

            UpdateSingerSearchOption();
         }
      }

      private void UpdateSingerSearchOption()
      {
         StringBuilder option = new StringBuilder();

         if (SelectedSingerType.Key != null &&
             SelectedSingerType.Key != Properties.Resources.N_All)
         {
            option.AppendFormat("{0}, ", SelectedSingerType.Key);
         }

         if (singerTagSelectionControl.SelectedTags.Count != 0)
         {
            //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
            foreach (Tag tag in singerTagSelectionControl.SelectedTags)
            {
               option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
            }
         }

         this.SearchOption = option.ToString();

         if (searchSinger.Filters.Count > 0)
         {
            RefreshSingerList(false);
         }
      }

      private void KTVExpander_Click(object sender, RoutedEventArgs e)
      {
         if (e.OriginalSource.GetType() == typeof(Button))
         {
            SelectedKTVType = OkeDBHelper.AllKTVType;
            ktvTagSelectionControl.SelectedTags.Clear();

            UpdateKTVSearchOption();
         }
      }

      private void UpdateKTVSearchOption()
      {
         StringBuilder option = new StringBuilder();

         if (SelectedKTVType != OkeDBHelper.AllKTVType)
         {
            option.AppendFormat("{0}, ", SelectedKTVType.Name);
         }

         if (ktvTagSelectionControl.SelectedTags.Count != 0)
         {
            //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
            foreach (Tag tag in ktvTagSelectionControl.SelectedTags)
            {
               option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
            }
         }

         this.SearchOption = option.ToString();

         if (searchKTV.Filters.Count > 0)
         {
            RefreshKTVList(false);
         }
      }

      private void singerTagSelectionControl_SearchOptionChanged(object sender, EventArgs e)
      {
         UpdateSingerSearchOption();
      }

      private void ktvTagSelectionControl_SearchOptionChanged(object sender, EventArgs e)
      {
         StringBuilder option = new StringBuilder();

         if (SelectedKTVType != null && SelectedKTVType != OkeDBHelper.AllKTVType)
         {
            option.AppendFormat("{0}, ", SelectedKTVType.Name);
         }

         if (ktvTagSelectionControl.SelectedTags.Count != 0)
         {
            //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
            foreach (Tag tag in ktvTagSelectionControl.SelectedTags)
            {
               option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
            }
         }

         ktvSelectControl.SearchOption = option.ToString();

         RefreshKTVList(false);
      }

      private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
      {
         if (SelectedKTVs.Count() == 0)
            return;

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (KTV ktv in SelectedKTVs)
         {
            PlayItem item = new PlayItem(_okeDBAccessor.CurrentOker, ktv);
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

         OnPlayItemsAdded(new PlayItemsAddedEventArgs(playItems));
      }

      private void lbxSingerResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshSingerContextMenu();

         if (SelectedSingers.Count() > 0)
            RefreshKTVList(false);
      }

      private void RefreshSingerContextMenu()
      {
         lvSingerResultFound.ContextMenu = null;
         lbxSingerResultFound.ContextMenu = null;
         ContextMenu menu = new ContextMenu();
         menu.Opened += new RoutedEventHandler(menu_Opened);
         MenuItem menuItem = new MenuItem();
         if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
         {
            menuItem.Header = Properties.Resources.N_SwitchToListBox;
            menuItem.Click += new RoutedEventHandler(SwitchToSingerListBox_Click);
            menu.Items.Add(menuItem);
         }
         else
         {
            menuItem.Header = Properties.Resources.N_SwitchToListView;
            menuItem.Click += new RoutedEventHandler(SwitchToSingerListView_Click);
            menu.Items.Add(menuItem);
         }

         if (SelectedSingers.Count() == 0)
         {
            if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
               lvSingerResultFound.ContextMenu = menu;
            else
               lbxSingerResultFound.ContextMenu = menu;

            return;
         }
         else
         {
            menu.Items.Add(new Separator());
         }

         menuItem = new MenuItem();
         menuItem.Header = Properties.Resources.N_Tag;
         menu.Items.Add(menuItem);

         //get shown tags
         var allTags = (from tag in _okeDBAccessor.Database.Tag
                        where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                          && (tag.Type == (int)TagType.Singer || tag.Type == (int)TagType.Any)
                        orderby tag.Name
                        select tag);

         var shownTags = (from tag in _okeDBAccessor.Database.Tag
                          where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                            && (tag.Type == (int)TagType.Singer || tag.Type == (int)TagType.Any)
                          select tag);

         foreach (Singer singer in SelectedSingers)
         {
            var shownTagsForSinger = (from singerTag in _okeDBAccessor.Database.SingerTag
                                      where singerTag.SingerID == singer.ID && singerTag.OkerID == _okeDBAccessor.CurrentOker.ID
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

         if (SelectedSingers.Count() == 1)
         {
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(SingerDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }

         if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
            lvSingerResultFound.ContextMenu = menu;
         else
            lbxSingerResultFound.ContextMenu = menu;
      }

      void menu_Opened(object sender, RoutedEventArgs e)
      {
         Console.WriteLine((sender as ContextMenu).PlacementTarget.ToString());
      }

      void addNewSingerTag_NewTagAdded(object sender, EventArgs e)
      {
         lbxSingerResultFound.Focus();
         RefreshSingerContextMenu();
      }

      private void SingerTagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedSingers.Count() == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         List<SingerTag> singerTags = new List<SingerTag>();
         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            foreach (Singer singer in SelectedSingers)
            {
               SingerTag singerTag = new SingerTag()
               {
                  OkerID = _okeDBAccessor.CurrentOker.ID,
                  SingerID = singer.ID,
                  TagID = tag.ID,
               };
               singerTags.Add(singerTag);
            }
            _okeDBAccessor.Database.SingerTag.InsertAllOnSubmit(singerTags);
            _okeDBAccessor.Database.SubmitChanges();
         }
         else
         {
            //remove tagging
            foreach (Singer singer in SelectedSingers)
            {
               var existedTagging = StaticAccessor.OkeDBAccessor.Database.SingerTag.Where(
                   tagging => tagging.SingerID == singer.ID && tagging.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID && tagging.TagID == tag.ID);
               if (existedTagging.Count() == 0)
                  continue;
               singerTags.AddRange(existedTagging);
            }
            _okeDBAccessor.Database.SingerTag.DeleteAllOnSubmit(singerTags);
            _okeDBAccessor.Database.SubmitChanges();
         }

         RefreshSingerContextMenu();
      }

      private void SingerDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         Singer singer = SelectedSingers.FirstOrDefault();
         if (singer == null)
            return;

         SingerDetailWindow window = new SingerDetailWindow(true);
         window.Left = this.PointToScreen(new Point(0, 0)).X;
         window.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
         window.SingerDetailsControl.Singer = singer;
         window.ShowDialog();
      }

      private void lbxKTVForSingerFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshKTVContextMenu();
      }

      private void RefreshKTVContextMenu()
      {
         lbxKTVForSingerFound.ContextMenu = null;
         lvKTVResultFound.ContextMenu = null;

         ContextMenu menu = new ContextMenu();
         menu.Opened += new RoutedEventHandler(menu_Opened);
         MenuItem menuItem;

         menuItem = new MenuItem();
         if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
         {
            menuItem.Header = Properties.Resources.N_SwitchToListBox;
            menuItem.Click += new RoutedEventHandler(SwitchToKTVListBox_Click);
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
         else
         {
            menuItem.Header = Properties.Resources.N_SwitchToListView;
            menuItem.Click += new RoutedEventHandler(SwitchToKTVListView_Click);
            menu.Items.Add(menuItem);
         }

         if (SelectedKTVs.Count() == 0)
         {
            if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
               lvKTVResultFound.ContextMenu = menu;
            else
               lbxKTVForSingerFound.ContextMenu = menu;

            return;
         }
         else
         {
            menu.Items.Add(new Separator());
         }

         if (SelectedKTVs.Count() == 1 &&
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
                         && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                       orderby tag.Name
                       select tag;

         var shownTags = from tag in _okeDBAccessor.Database.Tag
                         where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                           && (tag.Type == (int)TagType.KTV || tag.Type == (int)TagType.Any)
                         select tag;
         foreach (KTV ktv in SelectedKTVs)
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

            tagMenuItem.Click += new RoutedEventHandler(KTVTagMenuItem_Click);
            tagMenuItem.IsCheckable = true;
            tagMenuItem.IsChecked = shownTags.Contains(tag);
            tagMenuItem.Tag = tag;
            menuItem.Items.Add(tagMenuItem);
         }

         //new tag
         AddNewTag addNewTag = new AddNewTag() { TagType = TagType.KTV };
         List<KTV> ktvs = new List<KTV>();
         foreach (KTV ktv in SelectedKTVs)
         {
            ktvs.Add(ktv);
         }
         addNewTag.KTVs = ktvs;
         addNewTag.NewTagAdded += new EventHandler(addNewKTVTag_NewTagAdded);
         menuItem.Items.Add(addNewTag);

         if (SelectedKTVs.Count() == 1)
         {
            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_DetailsEllipsis;
            menuItem.Click += new RoutedEventHandler(KTVDetailMenuItem_Click);
            menu.Items.Add(menuItem);
         }

         lbxKTVForSingerFound.ContextMenu = menu;
         lvKTVResultFound.ContextMenu = menu;
      }

      private void Preview_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedKTVs.Count() != 1)
            return;

         KTV ktv = SelectedKTVs.FirstOrDefault() as KTV;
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

      void addNewKTVTag_NewTagAdded(object sender, EventArgs e)
      {
         if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
            lvKTVResultFound.Focus();
         else
            lbxKTVForSingerFound.Focus();

         RefreshKTVContextMenu();
      }

      private void KTVTagMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (SelectedKTVs.Count() == 0)
            return;

         Tag tag = ((MenuItem)sender).Tag as Tag;
         if (tag == null)
            return;

         List<KTVTag> ktvTags = new List<KTVTag>();
         if (((MenuItem)sender).IsChecked)
         {
            //add tagging
            foreach (KTV ktv in SelectedKTVs)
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
            foreach (KTV ktv in SelectedKTVs)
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

         RefreshKTVContextMenu();
      }

      private void KTVDetailMenuItem_Click(object sender, RoutedEventArgs e)
      {
         KTV ktv = SelectedKTVs.First() as KTV;
         if (ktv == null)
            return;

         KTVDetailWindow window = new KTVDetailWindow();
         window.Left = this.PointToScreen(new Point(0, 0)).X;
         window.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
         window.KTVDetailsControl.KTV = ktv;
         window.ShowDialog();
      }

      private void lbxKTVForSingerFound_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         object item = null;

         item = GetElementFromPoint(lbxKTVForSingerFound, e.GetPosition(lbxKTVForSingerFound));

         if (item == null || !(item is KTV))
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

      private void cboSingerType_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         UpdateSingerSearchOption();
      }

      private void cboKTVType_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         UpdateKTVSearchOption();
      }

      #region switch listview/listbox
      private void SwitchToSingerListView_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.Configuration.UseSingerListViewInSearchBySinger = true;
            StaticAccessor.Configuration.Save();

            lvSingerResultFound.Visibility = System.Windows.Visibility.Visible;
            lbxSingerResultFound.Visibility = System.Windows.Visibility.Collapsed;

            CollectionViewSource cvs = new CollectionViewSource();
            cvs.Source = _singers;

            Binding binding = new Binding();
            binding.Source = cvs;

            if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
            {
               BindingOperations.SetBinding(lvSingerResultFound, ListView.ItemsSourceProperty, binding);
               //resize column
               foreach (GridViewColumn column in (lvSingerResultFound.View as GridView).Columns)
               {
                  column.Width = column.ActualWidth;
                  column.Width = double.NaN;
               }
            }
            else
            {
               BindingOperations.SetBinding(lbxSingerResultFound, ListView.ItemsSourceProperty, binding);
            }

            RefreshSingerContextMenu();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void SwitchToSingerListBox_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.Configuration.UseSingerListViewInSearchBySinger = false;
            StaticAccessor.Configuration.Save();

            lvSingerResultFound.Visibility = System.Windows.Visibility.Collapsed;
            lbxSingerResultFound.Visibility = System.Windows.Visibility.Visible;

            CollectionViewSource cvs = new CollectionViewSource();
            cvs.Source = _singers;

            Binding binding = new Binding();
            binding.Source = cvs;

            if (StaticAccessor.Configuration.UseSingerListViewInSearchBySinger)
            {
               BindingOperations.SetBinding(lvSingerResultFound, ListView.ItemsSourceProperty, binding);
               //resize column
               foreach (GridViewColumn column in (lvSingerResultFound.View as GridView).Columns)
               {
                  column.Width = column.ActualWidth;
                  column.Width = double.NaN;
               }
            }
            else
            {
               BindingOperations.SetBinding(lbxSingerResultFound, ListView.ItemsSourceProperty, binding);
            }

            RefreshSingerContextMenu();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void SwitchToKTVListView_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.Configuration.UseKTVListViewInSearchBySinger = true;
            StaticAccessor.Configuration.Save();

            lvKTVResultFound.Visibility = System.Windows.Visibility.Visible;
            lbxKTVForSingerFound.Visibility = System.Windows.Visibility.Collapsed;

            CollectionViewSource cvs = new CollectionViewSource();
            cvs.Source = _ktvs;

            Binding binding = new Binding();
            binding.Source = cvs;

            if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
            {
               BindingOperations.SetBinding(lvKTVResultFound, ListView.ItemsSourceProperty, binding);
               //resize column
               foreach (GridViewColumn column in (lvKTVResultFound.View as GridView).Columns)
               {
                  column.Width = column.ActualWidth;
                  column.Width = double.NaN;
               }
            }
            else
            {
               BindingOperations.SetBinding(lbxKTVForSingerFound, ListView.ItemsSourceProperty, binding);
            }

            RefreshKTVContextMenu();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void SwitchToKTVListBox_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.Configuration.UseKTVListViewInSearchBySinger = false;
            StaticAccessor.Configuration.Save();

            lvKTVResultFound.Visibility = System.Windows.Visibility.Collapsed;
            lbxKTVForSingerFound.Visibility = System.Windows.Visibility.Visible;

            CollectionViewSource cvs = new CollectionViewSource();
            cvs.Source = _ktvs;

            Binding binding = new Binding();
            binding.Source = cvs;

            if (StaticAccessor.Configuration.UseKTVListViewInSearchBySinger)
            {
               BindingOperations.SetBinding(lvKTVResultFound, ListView.ItemsSourceProperty, binding);
               //resize column
               foreach (GridViewColumn column in (lvKTVResultFound.View as GridView).Columns)
               {
                  column.Width = column.ActualWidth;
                  column.Width = double.NaN;
               }
            }
            else
            {
               BindingOperations.SetBinding(lbxKTVForSingerFound, ListView.ItemsSourceProperty, binding);
            }

            RefreshKTVContextMenu();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      #endregion

      private void OnListViewItemPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
      {
         //avoid right click select
         e.Handled = true;
      }

      private void lvKTVResultFound_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         object item = null;

         item = GetElementFromPoint(lvKTVResultFound, e.GetPosition(lvKTVResultFound));

         if (item == null || !(item is KTV))
            return;

         //AppCommands.AddMediaToList.Execute(null, null);
         OnAddMediaToListCommand(this, null);
      }

      private void lvSingerResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshSingerContextMenu();

         if (lvSingerResultFound.SelectedItems.Count > 0)
            RefreshKTVList(false);
      }

      private void lvKTVResultFound_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         RefreshKTVContextMenu();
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
         GridView view = (lvKTVResultFound.View as GridView);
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
               //column.Width = double.NaN;
            }
         }
      }

      void RefreshColumnVisibility()
      {
         GridView view = (lvKTVResultFound.View as GridView);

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
      #endregion

      private void ItemAddToPlayListButton_Click(object sender, RoutedEventArgs e)
      {
         Button button = sender as Button;
         KTV ktv = button.Tag as KTV;

         if (ktv == null)
            return;

         lvKTVResultFound.SelectedItems.Clear();
         lvKTVResultFound.SelectedItems.Add(ktv);

         OnAddMediaToListCommand(this, null);
      }

      private void ItemAddToPlayListButtonListBox_Click(object sender, RoutedEventArgs e)
      {
         Button button = sender as Button;
         KTV ktv = button.Tag as KTV;

         if (ktv == null)
            return;

         lbxKTVForSingerFound.SelectedItems.Clear();
         lbxKTVForSingerFound.SelectedItems.Add(ktv);

         OnAddMediaToListCommand(this, null);
      }
   }
}