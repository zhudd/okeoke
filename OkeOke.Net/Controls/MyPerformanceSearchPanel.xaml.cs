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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for MyPerformanceSearchPanel.xaml
    /// </summary>
    public partial class MyPerformanceSearchPanel : MediaSelectionBase
    {
        public List<Tag> Tags = new List<Tag>();

        private ObservableCollection<MyPerformance> _myPerformances = new ObservableCollection<MyPerformance>();

        private UploadWindow _uploadWindow;

        public MyPerformanceSearchPanel()
        {
            InitializeComponent();

            if (DesignerProperties.GetIsInDesignMode(this))
               return;

            searchMyPerformance.FiltersChanged += new EventHandler(searchMyPerformance_FiltersChanged);
            searchMyPerformance.btnShowAll.Click += new RoutedEventHandler(btnShowAll_Click);

            lvResultFound.ContextMenuOpening += new ContextMenuEventHandler(lvResultFound_ContextMenuOpening);
           
            StaticAccessor.Configuration.VKeyboardVisibilityChanged += new EventHandler(Configuration_VKeyboardVisibilityChanged);

            lvResultFound.ContextMenu = new ContextMenu();

            lvResultFound.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);

            this.Loaded += new RoutedEventHandler(MyPerformanceSearchPanel_Loaded);
        }

        DragHelper dragHelper;
        void MyPerformanceSearchPanel_Loaded(object sender, RoutedEventArgs e)
        {
           ListViewDragDropDataProvider callback2 = new ListViewDragDropDataProvider(lvResultFound);
           dragHelper = new DragHelper(lvResultFound, callback2, StaticAccessor.MainWindow.backgroundPanel);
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
            RefreshList(false);
        }

        void Configuration_VKeyboardVisibilityChanged(object sender, EventArgs e)
        {
            searchMyPerformance.txtFilter.SetValue(VirtualKeyboard.AttachVirtualKeyboardProperty, StaticAccessor.Configuration.EnableVirtualKeyboard);
        }

        protected override void _UpdateTagSelectionControl()
        {
            myPerformTagSelectionControl.OkeDBAccessor = _okeDBAccessor;
        }

        protected override void _accessor_TagChanged(object sender, EventArgs e)
        {
            //RefreshContextMenu();
        }

        private void Expander_Click(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is Button && (e.OriginalSource as Button).Name == "ClearButton")
            {
                myPerformTagSelectionControl.SelectedTags.Clear();

                UpdateSearchOption();
            }
        }

        public override void UpdateSearchOption()
        {
            StringBuilder option = new StringBuilder();

            if (myPerformTagSelectionControl.SelectedTags.Count != 0)
            {
                //option.AppendFormat("{0}: ", Properties.Resources.N_Tag);
                foreach (Tag tag in myPerformTagSelectionControl.SelectedTags)
                {
                    option.Append(string.Format("{0}, ", ConvertersHolder.LocalizedTagNameConverter.Convert(tag, typeof(string), null, null)));
                }
            }

            this.SearchOption = option.ToString();

            if (searchMyPerformance.Filters.Count > 0)
            {
                RefreshList(false);
            }
        }

        private void myPerformTagSelectionControl_SearchOptionChanged(object sender, EventArgs e)
        {
            UpdateSearchOption();
        }

        public void RefreshList(bool loadAll)
        {
            try
            {
                if (_okeDBAccessor == null)
                    return;

                if (searchMyPerformance.Filters.Count == 0 &&
                    myPerformTagSelectionControl.SelectedTags.Count == 0)
                {
                    Binding nullbinding = new Binding();
                    nullbinding.Source = null;
                    BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, nullbinding);
                    searchMyPerformance.lblResultCount.Text = "0";
                    return;
                }

                Cursor = Cursors.Wait;

               var myPerformances = from m in _okeDBAccessor.Database.MyPerformance
                                    where m.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID
                                    select m;
                List<MyPerformance> results = _okeDBAccessor.FindMyPerformances(
                    myPerformances,
                    searchMyPerformance.Filters,
                    myPerformTagSelectionControl.SelectedTags.ToList(),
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

                if (!loadAll && results.Count == StaticAccessor.Configuration.MaxSearchResultsNum)
                {
                    searchMyPerformance.lblResultCount.Text = string.Format(">{0}", results.Count);
                    searchMyPerformance.btnShowAll.Visibility = Visibility.Visible;
                }
                else
                {
                    searchMyPerformance.lblResultCount.Text = results.Count.ToString();
                    searchMyPerformance.btnShowAll.Visibility = Visibility.Collapsed;
                }

                _myPerformances = new ObservableCollection<MyPerformance>(results);

                CollectionViewSource cvs = new CollectionViewSource();
                cvs.Source = _myPerformances;

                //PropertyGroupDescription groupdesc = new PropertyGroupDescription("SingerID");
                //groupdesc.Converter = ConvertersHolder.SingerNameConverter;
                //cvs.GroupDescriptions.Add(groupdesc);

                Binding binding = new Binding();
                binding.Source = cvs;
                BindingOperations.SetBinding(lvResultFound, ListView.ItemsSourceProperty, binding);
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

        private void OnAddMediaToListCommand(object sender, ExecutedRoutedEventArgs e)
        {
            if (lvResultFound.SelectedItems.Count == 0)
                return;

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

                playItems.Add(new PlayItem(_okeDBAccessor.CurrentOker, ktv, myPerform));
            }

            OnPlayItemsAdded(new PlayItemsAddedEventArgs(playItems));
        }

        private void RefreshContextMenu()
        {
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
            var allTags = from tag in _okeDBAccessor.Database.Tag
                          where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                            && (tag.Type == (int)TagType.MyPerformance || tag.Type == (int)TagType.Any)
                          orderby tag.Name
                          select tag;

            var shownTags = from tag in _okeDBAccessor.Database.Tag
                            where (tag.OkerID == _okeDBAccessor.CurrentOker.ID || tag.OkerID == null)
                              && (tag.Type == (int)TagType.MyPerformance || tag.Type == (int)TagType.Any)
                            select tag;
            foreach (MyPerformance myPerformance in lvResultFound.SelectedItems)
            {
                var shownTagsForMyPerformance = (from myPerformanceTag in _okeDBAccessor.Database.MyPerformanceTag
                                             where myPerformanceTag.MyPerformanceID == myPerformance.ID && myPerformanceTag.Oker == _okeDBAccessor.CurrentOker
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

                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_MergeWithKTVVideoFile;
                  menuItem.Click += new RoutedEventHandler(MergeWithVideoFileMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);

                  menuItem = new MenuItem();
                  menuItem.Header = Properties.Resources.N_MergeWithOtherVideoFile;
                  menuItem.Click += new RoutedEventHandler(MergeWithOtherVideoFileMenuItem_Click);
                  actionMenuItem.Items.Add(menuItem);
               }

               if (lvResultFound.SelectedItems.Count == 1 || StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
                  actionMenuItem.Items.Add(new Separator());
                  
               menuItem = new MenuItem();
               menuItem.Header = Properties.Resources.N_DeleteSelectedItems;
               menuItem.Click += new RoutedEventHandler(DeleteSelectedItemsMenuItem_Click);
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
                 _myPerformances.Remove(perf);
                 try
                 {
                    File.Delete(perf.Path);
                 }
                 catch (Exception ex)
                 {
                    MessageBox.Show(string.Format(Properties.Resources.P_FailedToDelete, perf.Path), Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Question);
                    LocalLog.WriteMessage(string.Format(Properties.Resources.P_FailedToDelete, perf.Path) + ex.Message);
                 }

                 StaticAccessor.OkeDBAccessor.DeleteMyPerformance(perf);
              }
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
           Clipboard.SetText(((MyPerformance)lvResultFound.SelectedItems[0]).Path);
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

                    AddOkerWindow window = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, 1);
                    bool result = window.ShowDialog() ?? false;
                    if (!result)
                    {
                       return;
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

              if (dbChanged)
              {
                 StaticAccessor.OkeDBAccessor.Database.SubmitChanges();
              }
           }
        }

        void UploadMenuItem_Click(object sender, RoutedEventArgs e)
        {
           try
           {
              OkerIdentity identity = null;
              ReasonCode code = ReasonCode.ServiceException;
              bool success = false;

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
                    //log in with pswd
                    MessageBox.Show(Properties.Resources.N_LoginFist, Properties.Resources.N_NotLoginYet, MessageBoxButton.OK, MessageBoxImage.Information);

                    AddOkerWindow window = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, 1);
                    bool result = window.ShowDialog() ?? false;
                    if (!result)
                    {
                       return;
                    }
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
            window.Left = this.PointToScreen(new Point(0, 0)).X;
            window.Top = this.PointToScreen(new Point(0, 0)).Y + 32;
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
                        OkerID = _okeDBAccessor.CurrentOker.ID,
                        MyPerformanceID = myPerformance.ID,
                        TagID = tag.ID,
                    };
                    myPerformanceTags.Add(myPerformanceTag);
                }
                _okeDBAccessor.Database.MyPerformanceTag.InsertAllOnSubmit<MyPerformanceTag>(myPerformanceTags);
                _okeDBAccessor.Database.SubmitChanges();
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
                _okeDBAccessor.Database.MyPerformanceTag.DeleteAllOnSubmit(myPerformanceTags);
                _okeDBAccessor.Database.SubmitChanges();
            }

            //RefreshContextMenu();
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
            //RefreshContextMenu();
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

           MixerWindow mixerWindow = new MixerWindow(myPerf);
           mixerWindow.Show();
        }

        void MergeWithVideoFileMenuItem_Click(object sender, RoutedEventArgs e)
        {
           if (lvResultFound.SelectedItems.Count != 1)
              return;

           MyPerformance myPerf = lvResultFound.SelectedItems[0] as MyPerformance;

           if (!File.Exists(myPerf.Path))
           {
              MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
           }

           List<KTV> ktvs = StaticAccessor.OkeDBAccessor.FindKTVByID(StaticAccessor.OkeDBAccessor.Database, myPerf.KTVID);
           if (ktvs == null || ktvs.Count == 0 || !File.Exists(ktvs[0].Path))
           {
              MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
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

           if (!File.Exists(myPerf.Path))
           {
              MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, myPerf.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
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
    }
}
