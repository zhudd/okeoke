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
using System.Windows.Shapes;
using System.Windows.Controls;
using OkeOke.Net;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net.Converters;
using System.Data.Linq.SqlClient;
using System.IO;
using System.Globalization;
using OkeOke.Net.Cultures;
using System.Diagnostics;
using System.ComponentModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DBManageWindow.xaml
   /// </summary>
   public partial class DBManageWindow : Window
   {
      public KeyValuePair<TagType, string> SelectedTagType { get; set; }
      public List<KeyValuePair<TagType, string>> TagTypes { get; set; }

      public bool LanguageNameChanged { get; private set; }

      public bool KTVTypeChanged { get; private set; }

      public bool RebuildSearchIndexPending { get; private set; }

      #region fields
      private string _firstTab = null;      
      private ObservableCollection<Tag> _tags;

      private ObservableCollection<KTV> _addedKTVs;
      private ObservableCollection<Singer> _addedSingers;

      private ObservableCollection<MediaClip> _addedMediaClips;


      ObservableCollection<KTV> _ktvs;

      ObservableCollection<Singer> _singers;

      ObservableCollection<MediaClip> _mediaClips;

      DataGridComboBoxColumn _ktvTypeCol = null;

      private bool _isKTVEditing = false;

      #endregion

      public DBManageWindow()
      {
         TagTypes = new List<KeyValuePair<TagType, string>>();
         TagTypes.Add(new KeyValuePair<TagType, string>(TagType.KTV, Properties.Resources.N_KTV));
         TagTypes.Add(new KeyValuePair<TagType, string>(TagType.MediaClip, Properties.Resources.N_MediaClip));
         TagTypes.Add(new KeyValuePair<TagType, string>(TagType.MyPerformance, Properties.Resources.N_MyPerformance));
         TagTypes.Add(new KeyValuePair<TagType, string>(TagType.Singer, Properties.Resources.N_Singer));
         SelectedTagType = TagTypes[0];

         _tags = new ObservableCollection<Common.Data.Tag>();

         InitializeComponent();

         this.ContentRendered += new EventHandler(DBManageWindow_ContentRendered);

         dgKTV.CanUserAddRows = false;
         dgKTVPick.CanUserAddRows = false;
         dgKTVTag.CanUserAddRows = false;
         dgSingerTag.CanUserAddRows = false;
         dgMediaClipTag.CanUserAddRows = false;
         dgMyPerformance.CanUserAddRows = false;
         dgMyPerformanceTag.CanUserAddRows = false;
         dgLanguageNameMapping.CanUserAddRows = false;

         //CanUserAddRows = true
         //dgSinger  dgMediaClip dgTag dgKTVType

         //can only add Tag through new tag dialog, can't edit properties except name after created
         dgTag.CanUserAddRows = false;

         dgSinger.CellEditEnding += new EventHandler<DataGridCellEditEndingEventArgs>(dgSinger_CellEditEnding);
         dgKTV.CellEditEnding += new EventHandler<DataGridCellEditEndingEventArgs>(dgKTV_CellEditEnding);
         dgLanguageNameMapping.CellEditEnding += new EventHandler<DataGridCellEditEndingEventArgs>(dgLanguageNameMapping_CellEditEnding);
         dgKTVType.CellEditEnding += new EventHandler<DataGridCellEditEndingEventArgs>(dgKTVType_CellEditEnding);

         StaticAccessor.OkeDBAccessor.DatabaseRebuilt += new EventHandler(OkeDBAccessor_DatabaseRebuilt);

         BuildKTVContextMenu();

         dgSinger.CanUserDeleteRows = false;
         dgKTV.CanUserDeleteRows = false;
         dgMediaClip.CanUserDeleteRows = false;
         dgTag.CanUserDeleteRows = false;
         dgLanguageNameMapping.CanUserDeleteRows = false;
         dgKTVType.CanUserDeleteRows = false;
         
         RebuildSearchIndexPending = false;

         string savedListFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"data\SavedDuplicatedKTV.xml");
         if (!File.Exists(savedListFile))
            mniRemoveDuplicatedKTV.Items.Clear();

         cboTagType.ItemsSource = TagTypes;
         Binding binding = new Binding("SelectedTagType");
         binding.Source = this;
         cboTagType.SetBinding(ComboBox.SelectedItemProperty, binding);         
      }

      public DBManageWindow(string selectedTab)
         : this()
      {
         _firstTab = selectedTab;
      }

      void BuildKTVContextMenu()
      {
         ContextMenu menu = new ContextMenu();
         dgKTV.ContextMenu = menu;

         try
         {
            MenuItem menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_Preview;
            menuItem.Click += new RoutedEventHandler(menuItemPreviewSelectedKTV_Click);
            menu.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_AdjustVolumeEllipses;
            menuItem.Click += new RoutedEventHandler(menuItemAdjustVolume_Click);
            menu.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_SetSingerToSelectedKTVs;
            menuItem.Click += new RoutedEventHandler(menuItemSetSingerToSelectedKTVs_Click);
            menu.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_AddSingerToSelectedKTVs;
            menuItem.Click += new RoutedEventHandler(menuItemAddSingerToSelectedKTVs_Click);
            menu.Items.Add(menuItem);

            menu.Items.Add(new Separator());

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_SetTypeToSelectedKTVs;

            foreach (KTVType type in StaticAccessor.OkeDBAccessor.Database.KTVType.ToList())
            {
               MenuItem subItem = new MenuItem();
               subItem.Header = ConvertersHolder.KTVTypeConverter.Convert(type.ID, null, null, null);
               subItem.Click += new RoutedEventHandler(menuItemSetTypeToSelectedKTVs_Click);
               subItem.Tag = type;
               menuItem.Items.Add(subItem);
            }
            menu.Items.Add(menuItem);

            menuItem = new MenuItem();
            menuItem.Header = Properties.Resources.N_SetLanguageToSelectedKTVs;
            foreach (var language in OkeDBHelper.KTVLanguageMap.Keys)
            {
               MenuItem subItem = new MenuItem();
               subItem.Header = ConvertersHolder.LanguageNameConverter.Convert(language, null, null, null);
               subItem.Click += new RoutedEventHandler(menuItemSetLanguageToSelectedKTVs_Click);
               subItem.Tag = language;
               menuItem.Items.Add(subItem);
            }
            menu.Items.Add(menuItem);
         }
         catch (Exception ex)
         {
            //some time exception (Attempted to read or write protected memory) was thrown
            LocalLog.WriteMessage(ex);
         }
      }

      void menuItemPreviewSelectedKTV_Click(object sender, RoutedEventArgs e)
      {
         if (dgKTV.SelectedItems.Count == 0)
            return;

         KTV ktv = dgKTV.SelectedItems[0] as KTV;

         if (string.IsNullOrEmpty(ktv.Path) || !File.Exists(ktv.Path))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FileNotFoundWarning, ktv.Path), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         else
         {
            StaticAccessor.Player.Play(ktv.Path);
         }
      }

      void menuItemSetTypeToSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         List<KTV> ktvs = new List<KTV>();
         foreach (KTV k in dgKTV.SelectedItems)
         {
            ktvs.Add(k);
         }

         if (ktvs.Count == 0)
            return;

         ktvs.ForEach(k => k.KTVType = ((sender as MenuItem).Tag as KTVType));
         //ktvs.ForEach(k => k.Type = ((sender as MenuItem).Tag as KTVType).ID);
         StaticAccessor.SubmitMyDBChanges();

         LuceneSearchKTV.Reload(ktvs);
      }

      void menuItemSetLanguageToSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         List<KTV> ktvs = new List<KTV>();
         foreach (KTV k in dgKTV.SelectedItems)
         {
            ktvs.Add(k);
         }

         if (ktvs.Count == 0)
            return;

         ktvs.ForEach(k => k.Language = (sender as MenuItem).Tag.ToString());
         StaticAccessor.SubmitMyDBChanges();

         LuceneSearchKTV.Reload(ktvs);
      }

      void menuItemAdjustVolume_Click(object sender, RoutedEventArgs e)
      {
         List<KTV> ktvs = new List<KTV>();
         foreach (KTV k in dgKTV.SelectedItems)
         {
            ktvs.Add(k);
         }

         if (ktvs.Count == 0)
            return;

         GroupVolumeAdjustWindow window = new GroupVolumeAdjustWindow(ktvs);
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.ShowDialog();
      }

      void menuItemAddSingerToSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            List<KTV> ktvs = new List<KTV>();
            foreach (KTV k in dgKTV.SelectedItems)
            {
               ktvs.Add(k);
            }

            if (ktvs.Count == 0)
               return;

            SelectSingerWindow window = new SelectSingerWindow();
            window.Owner = this;
            window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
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

               foreach (KTV ktv in ktvs)
               {
                  //check if record already existed
                  KTV exist = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == ktv.ID && k.SingerID == singer.ID);
                  if (exist == null)
                  {
                     KTV newItem = OkeDBHelper.CloneEntity(ktv) as KTV;
                     newItem.Singer = singer;
                     newItems.Add(newItem);
                  }
               }

               if (newItems.Count > 0)
               {
                  StaticAccessor.OkeDBAccessor.Database.KTV.InsertAllOnSubmit(newItems);
                  StaticAccessor.SubmitMyDBChanges();
                  DBUpdateManager.ChangeMade();

                  _ktvs = new ObservableCollection<KTV>(StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable());
                  dgKTV.DataContext = _ktvs;
                  txtKTVCount.Text = _ktvs.Count.ToString();
               }

               LuceneSearchKTV.AddKTVs(newItems);
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void menuItemSetSingerToSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            List<KTV> ktvs = new List<KTV>();
            foreach (KTV k in dgKTV.SelectedItems)
            {
               ktvs.Add(k);
            }

            if (ktvs.Count == 0)
               return;

            SelectSingerWindow window = new SelectSingerWindow();
            window.Owner = this;
            window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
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

               foreach (KTV ktv in ktvs)
               {
                  ktv.Singer = singer;
               }

               StaticAccessor.SubmitMyDBChanges();
               DBUpdateManager.ChangeMade();

               LuceneSearchKTV.Reload(ktvs);

               _ktvs = new ObservableCollection<KTV>(StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable());
               dgKTV.DataContext = _ktvs;
               txtKTVCount.Text = _ktvs.Count.ToString();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void OkeDBAccessor_DatabaseRebuilt(object sender, EventArgs e)
      {
         Execute.OnUIThread(() =>
         {
            if (_isKTVEditing)
               return;

            dgKTV.DataContext = null;
            dgMediaClip.DataContext = null;
            dgMyPerformance.DataContext = null;
            dgKTVPick.DataContext = null;
            dgKTVTag.DataContext = null;
            dgKTVType.DataContext = null;
            dgLanguageNameMapping.DataContext = null;
            dgMediaClipTag.DataContext = null;
            dgMyPerformanceTag.DataContext = null;
            dgSinger.DataContext = null;
            dgSingerTag.DataContext = null;
            dgTag.DataContext = null;
            dgWordDictionary.DataContext = null;

            if (tiCultureNameMapping.IsFocused)
               tiCultureNameMapping_GotFocus(this, null);
            else if (tiKTV.IsFocused)
               tiKTV_GotFocus(this, null);
            else if (tiKTVPick.IsFocused)
               tiKTVPick_GotFocus(this, null);
            else if (tiKTVTag.IsFocused)
               tiKTVTag_GotFocus(this, null);
            else if (tiKTVType.IsFocused)
               tiKTVType_GotFocus(this, null);
            else if (tiMediaClip.IsFocused)
               tiMediaClip_GotFocus(this, null);
            else if (tiMediaClipTag.IsFocused)
               tiMediaClipTag_GotFocus(this, null);
            else if (tiMyPerformance.IsFocused)
               tiMyPerformance_GotFocus(this, null);
            else if (tiMyPerformanceTag.IsFocused)
               tiMyPerformanceTag_GotFocus(this, null);
            else if (tiSinger.IsFocused)
               tiSinger_GotFocus(this, null);
            else if (tiSingerTag.IsFocused)
               tiSingerTag_GotFocus(this, null);
            else if (tiTag.IsFocused)
               tiTag_GotFocus(this, null);
            else if (tiWordDictionary.IsFocused)
               tiWordDictionary_GotFocus(this, null);

            //reload _addedSingers
            if (_addedSingers != null)
            {
               List<Singer> rebuiltList = ReloadSingers(_addedSingers);
               _addedSingers = new ObservableCollection<Singer>(rebuiltList);
            }

            //reload _addedKTVs
            //no need
            //if (_addedKTVs != null)
            //{
            //   List<KTV> rebuiltList = new List<KTV>();
            //   foreach (KTV ktv in _addedKTVs)
            //   {
 
            //   }
            //   _addedKTVs = new ObservableCollection<KTV>(rebuiltList);
            //}
         });
      }

      void dgKTVType_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
      {
         KTVTypeChanged = true;

         if (e.EditAction == DataGridEditAction.Commit)
         {
            StaticAccessor.SubmitMyDBChanges();
            RefreshKTVTypeList();

            StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();
         }
      }

      void dgLanguageNameMapping_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
      {
         LanguageNameChanged = true;
      }

      void dgKTV_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
      {
         _isKTVEditing = true;
         try
         {
            if (e.EditAction == DataGridEditAction.Commit)
            {
               bool changed = false;
               KTV ktv = e.Row.DataContext as KTV;
               switch (e.Column.SortMemberPath)
               {
                  case "SongName":
                     int length = System.Text.Encoding.UTF8.GetByteCount((e.EditingElement as TextBox).Text.ToCharArray());
                     if (length > 128)
                     {
                        MessageBox.Show(Properties.Resources.N_SongName + string.Format(Properties.Resources.P_CantBeLongerThan, 128),
                          Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        e.Cancel = true;
                     }
                     changed = !string.Equals(ktv.SongName, (e.EditingElement as TextBox).Text);
                     break;
                  case "SongAcronym":
                     length = System.Text.Encoding.UTF8.GetByteCount((e.EditingElement as TextBox).Text.ToCharArray());
                     if (length > 128)
                     {
                        MessageBox.Show(Properties.Resources.N_Acronym + string.Format(Properties.Resources.P_CantBeLongerThan, 128),
                           Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        e.Cancel = true;
                     }
                     changed = !string.Equals(ktv.SongAcronym, (e.EditingElement as TextBox).Text);
                     break;
                  case "Path":
                     length = System.Text.Encoding.UTF8.GetByteCount((e.EditingElement as TextBox).Text.ToCharArray());
                     if (length > 500)
                     {
                        MessageBox.Show(Properties.Resources.N_Path + string.Format(Properties.Resources.P_CantBeLongerThan, 500),
                          Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

                        e.Cancel = true;
                     }
                     changed = !string.Equals(ktv.Path, (e.EditingElement as TextBox).Text);
                     break;
                  case "Codec":
                     length = System.Text.Encoding.UTF8.GetByteCount((e.EditingElement as TextBox).Text.ToCharArray());
                     if (length > 10)
                     {
                        MessageBox.Show(Properties.Resources.N_Note + string.Format(Properties.Resources.P_CantBeLongerThan, 10),
                          Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        e.Cancel = true;
                     }
                     changed = !string.Equals(ktv.Codec, (e.EditingElement as TextBox).Text);
                     break;
                  case "Note":
                     length = System.Text.Encoding.UTF8.GetByteCount((e.EditingElement as TextBox).Text.ToCharArray());
                     if (length > 500)
                     {
                        MessageBox.Show(Properties.Resources.N_Note + string.Format(Properties.Resources.P_CantBeLongerThan, 500),
                          Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                        e.Cancel = true;
                     }
                     break;
                  case "Type":
                     try
                     {
                        if ((e.EditingElement as ComboBox).SelectedItem == null || !((e.EditingElement as ComboBox).SelectedItem is KTVType))
                        {
                           e.Cancel = true;
                        }
                        else
                        {
                           KTVType ktvType = ((KTVType)((e.EditingElement as ComboBox).SelectedItem));
                           changed = ktv.KTVType != ktvType;
                           if (changed)
                              ktv.KTVType = ktvType;
                        }
                     }
                     catch (Exception ex)
                     {
                        throw new Exception(string.Format("Set Type failed, {0}",(e.EditingElement as ComboBox).SelectedItem),  ex);
                     }
                     break;
                  case "SingerID":
                     Guid? oldSingerID = ktv.SingerID;
                     UpdateSinger(ktv, (e.EditingElement as TextBox).Text);
                     Guid? newSingerID = ktv.SingerID;
                     changed = oldSingerID != newSingerID;
                     if (!changed)
                     {
                        (e.EditingElement as TextBox).Text = ktv.Singer != null ? ktv.Singer.Name : "";
                        e.Cancel = true;
                     }
                     break;
                  case "Language":
                     try
                     {
                        if ((e.EditingElement as ComboBox).SelectedItem is KeyValuePair<string, string>)
                           ktv.Language = ((KeyValuePair<string, string>)((e.EditingElement as ComboBox).SelectedItem)).Key;
                        else if ((e.EditingElement as ComboBox).SelectedItem == null)
                           ktv.Language = null;
                        else
                           throw new Exception(string.Format("SelectedItem does not have not desired type. {0}",
                              (e.EditingElement as ComboBox).SelectedItem));
                     }
                     catch (Exception ex)
                     {
                        throw new Exception(string.Format("Set Language failed, {0}", (e.EditingElement as ComboBox).SelectedItem), ex);
                     }
                     changed = true;
                     break;
                  default:
                     changed = true;
                     break;
               }
               if (e.Cancel)
                  return;

               if (changed)
               {
                  try
                  {
                     ktv.Version = ktv.Version == null ? -1 : -Math.Abs(ktv.Version.Value) - 1;
                  }
                  catch
                  {
                     ktv.Version = -1;
                  }
                  Debug.WriteLine("KTV changed version: " + ktv.Version);
                  StaticAccessor.SubmitMyDBChanges();

                  LuceneSearchKTV.Reload((new KTV[] { ktv }).ToList());
               }
            }
         }
         catch (Exception ex)
         {
            if (ex is NullReferenceException)
            {
               try
               {
                  string message = string.Format("ktv is null? {0}. EditingElement control type: {1}. ",
                    e.Row.DataContext == null || !(e.Row.DataContext is KTV),
                    e.EditingElement.GetType());
                  if (e.Row.DataContext != null)
                     message += string.Format("DataContaxt Type {0}", e.Row.DataContext.GetType());
                  else
                     message += string.Format("DataContaxt is null");
                  Exception ex2 = new Exception(message, ex);
                  ex = ex2;
               }
               catch { }
            }

            ExceptionHandler.HandleException(ex);

            if (ex is System.Data.Linq.ChangeConflictException)
            {
               StaticAccessor.OkeDBAccessor.ReloadMyDB(false);
               this.Close();
            }
         }

         _isKTVEditing = false;
      }

      void UpdateSinger(KTV ktv, string singerName)
      {
         if (string.IsNullOrEmpty(singerName) ||
            string.IsNullOrEmpty(singerName.Trim()))
            return;

         singerName = singerName.Trim();

         bool reloadSingerList = false;

         Execute.OnUIThread(new Action(() =>
         {
            if (StaticAccessor.OkeDBAccessor != null)
            {
               Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, singerName);

               if (singer != null)
                  ktv.Singer = singer;
               else
               {
                  singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, singerName);

                  if (singer != null)
                  {
                     singer = OkeDBHelper.CloneEntity(singer) as Singer;
                     if (StaticAccessor.Configuration.IsUITraditionalChinese)
                     {
                        singer.Name = string.IsNullOrEmpty(singer.Name) ? singer.Name : singer.Name.ToTraditionalChinese();
                        singer.Alias = string.IsNullOrEmpty(singer.Alias) ? singer.Alias : singer.Alias.ToTraditionalChinese();
                     }
                     singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
                     StaticAccessor.SubmitMyDBChanges();
                     ktv.Singer = singer;
                     StaticAccessor.SubmitMyDBChanges();
                     StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();
                     reloadSingerList = true;
                  }
                  else
                  {
                     singer = new Singer()
                     {
                        ID = Guid.NewGuid(),
                        Name = singerName,
                        Acronym = OkeOke.SDK.chs2py.ConvertToAcr(singerName),
                        Version = -1,
                     };
                     singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
                     StaticAccessor.SubmitMyDBChanges();
                     ktv.Singer = singer;
                     StaticAccessor.SubmitMyDBChanges();
                     StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();

                     SingerDetailWindow window = new SingerDetailWindow(false);
                     window.Owner = this;
                     window.SingerDetailsControl.Singer = singer;
                     window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                     window.ShowDialog();
                     StaticAccessor.SubmitMyDBChanges();

                     reloadSingerList = true;
                  }
               }

               if (reloadSingerList)
               {
                  //force to reload
                  dgSinger.CancelEdit();
                  dgSinger.DataContext = null;
                  tiSinger_GotFocus(this, null);
               }
            }
         }));
      }

      void dgSinger_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
      {
         if (e.EditAction == DataGridEditAction.Commit)
         {
            Singer singer = e.Row.DataContext as Singer;
            try
            {
               singer.Version = singer.Version == null ? -1 : -Math.Abs(singer.Version.Value) - 1;
            }
            catch
            {
               singer.Version = -1;
            }

            RebuildSearchIndexPending = true;

            Debug.WriteLine(singer.Version.ToString());
         }
      }

      public DBManageWindow(ObservableCollection<KTV> addedKTVs)
         : this()
      {
         this.Title = string.Format(Properties.Resources.P_FoundFiles, addedKTVs.Count);

         _addedKTVs = addedKTVs;
       
         List<Singer> rebuiltList = GetSingers(_addedKTVs);

         _addedSingers = new ObservableCollection<Singer>(rebuiltList);

         tiCultureNameMapping.Visibility = Visibility.Collapsed;
         tiKTVPick.Visibility = Visibility.Collapsed;
         tiKTVTag.Visibility = Visibility.Collapsed;
         tiKTVType.Visibility = Visibility.Collapsed;
         tiMediaClip.Visibility = Visibility.Collapsed;
         tiMediaClipTag.Visibility = Visibility.Collapsed;
         tiTag.Visibility = Visibility.Collapsed;
         tiWordDictionary.Visibility = Visibility.Collapsed;
         tiMyPerformanceTag.Visibility = Visibility.Collapsed;
         tiMyPerformance.Visibility = Visibility.Collapsed;
         tiSingerTag.Visibility = Visibility.Collapsed;
      }

      private List<Singer> GetSingers(ObservableCollection<KTV> ktvs)
      {
         List<Singer> rebuiltList = new List<Singer>();
         if (!StaticAccessor.OkeDBAccessor.UseMyOkeDBSingerCache)
            StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();

         HashSet<Guid> singerIDs = new HashSet<Guid>();
         foreach (KTV ktv in ktvs)
         {
            if (!ktv.SingerID.HasValue || singerIDs.Contains(ktv.SingerID.Value))
               continue;

            Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, ktv.SingerID.Value);
            singerIDs.Add(singer.ID);
            rebuiltList.Add(singer);
         }

         return rebuiltList;
      }

      private List<Singer> ReloadSingers(ObservableCollection<Singer> singers)
      {
         List<Singer> rebuiltList = new List<Singer>();
         StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
         foreach (Singer singer in singers)
         {
            Singer s2 = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, singer.ID);
            if (s2 != null)
               rebuiltList.Add(s2);
         }
          
         return rebuiltList;
      }

      public DBManageWindow(ObservableCollection<MediaClip> addedMediaClips)
         : this()
      {
         this.Title = string.Format(Properties.Resources.P_FoundFiles, addedMediaClips.Count);

         _addedMediaClips = addedMediaClips;

         tiCultureNameMapping.Visibility = Visibility.Collapsed;
         tiKTVPick.Visibility = Visibility.Collapsed;
         tiKTVTag.Visibility = Visibility.Collapsed;
         tiKTVType.Visibility = Visibility.Collapsed;
         tiKTV.Visibility = Visibility.Collapsed;
         tiMediaClipTag.Visibility = Visibility.Collapsed;
         tiSinger.Visibility = Visibility.Collapsed;
         tiSingerTag.Visibility = Visibility.Collapsed;
         tiTag.Visibility = Visibility.Collapsed;
         tiWordDictionary.Visibility = Visibility.Collapsed;
         tiMyPerformanceTag.Visibility = Visibility.Collapsed;
         tiMyPerformance.Visibility = Visibility.Collapsed;
      }

      void DBManageWindow_ContentRendered(object sender, EventArgs e)
      {
         if (!string.IsNullOrEmpty(_firstTab))
         {
            switch (_firstTab)
            {
               case "Tag4KTV":
                  cboTagType.SelectedItem = TagTypes.First(t => t.Key == TagType.KTV);
                  tiTag.Focus();
                  break;
               case "Tag4MediaClip":
                  cboTagType.SelectedItem = TagTypes.First(t => t.Key == TagType.MediaClip);
                  tiTag.Focus();
                  break;
               case "Tag4Singer":
                  cboTagType.SelectedItem = TagTypes.First(t => t.Key == TagType.Singer);
                  tiTag.Focus();
                  break;
               case "Tag4MyPerformance":
                  cboTagType.SelectedItem = TagTypes.First(t => t.Key == TagType.MyPerformance);
                  tiTag.Focus();
                  break;
               default:
                  if (tiKTV.Visibility != Visibility.Collapsed)
                     tiKTV.Focus();
                  else
                     tiMediaClip.Focus();
                  break;
            }
         }
         else
         {
            if (tiKTV.Visibility != Visibility.Collapsed)
               tiKTV.Focus();
            else
               tiMediaClip.Focus();
         }

         dgLanguageNameMapping.InitializingNewItem += new InitializingNewItemEventHandler(dgLanguageNameMapping_InitializingNewItem);
         dgWordDictionary.InitializingNewItem += new InitializingNewItemEventHandler(dgWordDictionary_InitializingNewItem);
         dgKTVType.InitializingNewItem += new InitializingNewItemEventHandler(dgKTVType_InitializingNewItem);
         dgSinger.InitializingNewItem += new InitializingNewItemEventHandler(dgSinger_InitializingNewItem);
         dgMediaClip.InitializingNewItem += new InitializingNewItemEventHandler(dgMediaClip_InitializingNewItem);

         try 
         {
            this.Owner = StaticAccessor.KTVRoom;
         }
         catch { }
      }

      void dgMediaClip_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
      {
         MediaClip clip = e.NewItem as MediaClip;
         clip.ID = Guid.Empty;
         clip.Name = string.Empty;
         StaticAccessor.OkeDBAccessor.Database.MediaClip.InsertOnSubmit(clip);

         RebuildSearchIndexPending = true;
      }

      void dgSinger_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
      {
         Singer singer = e.NewItem as Singer;
         singer.Name = string.Empty;
         singer.Acronym = string.Empty;
         singer.ID = Guid.NewGuid();
         singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
         StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();

         RebuildSearchIndexPending = true;
      }

      void dgKTVType_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
      {
         KTVType ktvType = e.NewItem as KTVType;
         ktvType.ID = Guid.NewGuid();
         ktvType.Name = Properties.Resources.N_NewType;
         StaticAccessor.OkeDBAccessor.Database.KTVType.InsertOnSubmit(ktvType);
         StaticAccessor.SubmitMyDBChanges();
         StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();
      }

      void dgWordDictionary_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
      {
         WordDictionary wordDict = e.NewItem as WordDictionary;
         wordDict.ID = Guid.NewGuid();
         wordDict.Source = "en";
         wordDict.Target = "en";
         wordDict.OriginalWord = "  ";
         wordDict.TranslatedWord = "  ";
         StaticAccessor.OkeDBAccessor.Database.WordDictionary.InsertOnSubmit(wordDict);
      }

      void dgLanguageNameMapping_InitializingNewItem(object sender, InitializingNewItemEventArgs e)
      {
         btnAddCulture_Click(this, null);
         //LanguageNameMapping mapping = e.NewItem as LanguageNameMapping;
         //mapping.ID = Guid.NewGuid();
         //mapping.Source = "en";
         //mapping.Target = "en";
         //mapping.TranslatedName = "English";
         //StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.InsertOnSubmit(mapping);
      }

      void InitDataGridTextColumn(DataGrid dataGrid)
      {
         if (dataGrid.Columns.Count > 0)
            return;

         DataGridTextColumn txtCol;
         DataGridComboBoxColumn cboCol;
         Binding binding;

         if (dataGrid == dgKTV)
         {
            #region dgKTV
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_KTVName;
            txtCol.Binding = new Binding("SongName");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Acronym;
            txtCol.Binding = new Binding("SongAcronym");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Singer;
            binding = new Binding("SingerID");
            binding.Mode = BindingMode.OneTime;
            binding.Converter = ConvertersHolder.SingerNameConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            dataGrid.Columns.Add(txtCol);

            cboCol = new DataGridComboBoxColumn();
            _ktvTypeCol = cboCol;
            cboCol.Header = Properties.Resources.N_Type;
            binding = new Binding("KTVType");
            //binding.Converter = ConvertersHolder.KTVTypeConverter;
            cboCol.SelectedItemBinding = binding;
            //cboCol.TextBinding = binding;
            cboCol.ItemsSource = StaticAccessor.OkeDBAccessor.Database.KTVType.ToList();
            cboCol.DisplayMemberPath = "Name";
            cboCol.SortMemberPath = "Type";
            dataGrid.Columns.Add(cboCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_Language;
            binding = new Binding("Language");
            binding.Converter = ConvertersHolder.LanguageNameConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.KTVLanguageMap;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Length;
            txtCol.Binding = new Binding("Length");
            dataGrid.Columns.Add(txtCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_OriginalAudio;
            binding = new Binding("AidOrg");
            binding.Converter = ConvertersHolder.AudioIDConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.AudioChannelMapNoVocalRemoval;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_AccompanimentAudio;
            binding = new Binding("AidAcc");
            binding.Converter = ConvertersHolder.AudioIDConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.AudioChannelMap;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_AudioTrackNum;
            txtCol.Binding = new Binding("AudioTrackNum");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_AudioTrack;
            txtCol.Binding = new Binding("AudioTracks");
            dataGrid.Columns.Add(txtCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_VolumeAdjust;
            binding = new Binding("VolumeAdjust");
            binding.Converter = Double2RoundedStringConverter.Instance;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = StaticAccessor.VolumeAdjustOptions;
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_AudioDelay;
            txtCol.Binding = new Binding("AudioDelay");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_FrameRate;
            txtCol.Binding = new Binding("FPS");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Codec;
            txtCol.Binding = new Binding("Codec");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Width;
            txtCol.Binding = new Binding("Width");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Height;
            txtCol.Binding = new Binding("Height");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_HitCount;
            txtCol.Binding = new Binding("HitCount");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_DateLastHit;
            txtCol.Binding = new Binding("DateLastHit");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_DateCreated;
            txtCol.Binding = new Binding("DateCreated");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Path;
            txtCol.Binding = new Binding("Path");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Note;
            txtCol.Binding = new Binding("Note");
            dataGrid.Columns.Add(txtCol);

            #endregion
         }
         else if (dataGrid == dgKTVType)
         {
            #region dgKTVType
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            txtCol.Binding = new Binding("Name");
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgKTVPick)
         {
            #region dgKTVPick
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_KTVName;
            binding = new Binding("KTVID");
            binding.Converter = ConvertersHolder.KTVID2KTVConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_PickCount;
            txtCol.Binding = new Binding("PickCount");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_LastPickedDateTime;
            txtCol.Binding = new Binding("LastPickedDateTime");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgSinger)
         {
            #region dgSinger
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            txtCol.Binding = new Binding("Name");
            dataGrid.Columns.Add(txtCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_Type;
            binding = new Binding("Type");
            binding.Converter = ConvertersHolder.SingerTypeConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.SingerTypes;
            cboCol.DisplayMemberPath = "Key";
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Acronym;
            txtCol.Binding = new Binding("Acronym");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Note;
            txtCol.Binding = new Binding("Note");
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgMyPerformance)
         {
            #region dgMyPerformance
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_KTVName;
            binding = new Binding("KTVID");
            binding.Converter = ConvertersHolder.KTVID2SongNameConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Length;
            txtCol.Binding = new Binding("Length");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Path;
            txtCol.Binding = new Binding("Path");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_DateRecorded;
            txtCol.Binding = new Binding("DateRecorded");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            //col = new DataGridTextColumn();
            //col.Header = Properties.Resources.N_Uploaded;
            //col.Binding = new Binding("Uploaded");

            //col = new DataGridTextColumn();
            //col.Header = Properties.Resources.N_Url;
            //col.Binding = new Binding("Url");

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Rating;
            txtCol.Binding = new Binding("Rating");

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Note;
            txtCol.Binding = new Binding("Note");
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgMediaClip)
         {
            #region dgMediaClip
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            txtCol.Binding = new Binding("Name");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Alias;
            txtCol.Binding = new Binding("Alias");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Acronym;
            txtCol.Binding = new Binding("Acronym");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_DateRecorded;
            txtCol.Binding = new Binding("DateRecorded");
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_Language;
            binding = new Binding("Language");
            binding.Converter = ConvertersHolder.LanguageNameConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.KTVLanguageMap;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_AudioTrack;
            txtCol.Binding = new Binding("AudioTracks");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Codec;
            txtCol.Binding = new Binding("Codec");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Width;
            txtCol.Binding = new Binding("Width");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Height;
            txtCol.Binding = new Binding("Height");
            dataGrid.Columns.Add(txtCol);

            //replaced by a combobox
            //txtCol = new DataGridTextColumn();
            //txtCol.Header = Properties.Resources.N_VolumeAdjust;
            //txtCol.Binding = new Binding("VolumeAdjust");
            //dataGrid.Columns.Add(txtCol);
            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_VolumeAdjust;
            binding = new Binding("VolumeAdjust");
            cboCol.TextBinding = binding;
            List<int> vols = new List<int>();
            for (int i = 10; i >= -10; i--)
               vols.Add(i);
            cboCol.ItemsSource = vols;
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_AudioDelay;
            txtCol.Binding = new Binding("AudioDelay");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Path;
            txtCol.Binding = new Binding("Path");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Note;
            txtCol.Binding = new Binding("Note");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Rating;
            txtCol.Binding = new Binding("Rating");
            dataGrid.Columns.Add(txtCol);

            #endregion
         }
         else if (dataGrid == dgTag)
         {
            #region dgTag
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            binding.ConverterParameter = StaticAccessor.OkeDBAccessor;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            txtCol.Binding = new Binding("Name");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Type;
            binding = new Binding("Type");
            binding.Converter = ConvertersHolder.TagTypeConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            //txtCol = new DataGridTextColumn();
            //txtCol.Header = Properties.Resources.N_Culture;
            //txtCol.Binding = new Binding("Culture");
            //dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgKTVTag)
         {
            #region dgKTVTag
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_KTVName;
            binding = new Binding("KTVID");
            binding.Converter = ConvertersHolder.KTVID2SongNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Tag;
            binding = new Binding("TagID");
            binding.Converter = ConvertersHolder.TagNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgSingerTag)
         {
            #region dgSingerTag
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            binding = new Binding("SingerID");
            binding.Converter = ConvertersHolder.SingerNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Tag;
            binding = new Binding("TagID");
            binding.Converter = ConvertersHolder.TagNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgMediaClipTag)
         {
            #region dgMediaClipTag
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            binding = new Binding("MediaClipID");
            binding.Converter = ConvertersHolder.MediaClipNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Tag;
            binding = new Binding("TagID");
            binding.Converter = ConvertersHolder.TagNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgMyPerformanceTag)
         {
            #region dgMyPerformanceTag
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_User;
            binding = new Binding("OkerID");
            binding.Converter = ConvertersHolder.OkerNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Name;
            binding = new Binding("MyPerformanceID");
            binding.Converter = ConvertersHolder.MyPerformNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_Tag;
            binding = new Binding("TagID");
            binding.Converter = ConvertersHolder.TagNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgLanguageNameMapping)
         {
            #region dgLanguageNameMapping
            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_SourceLanguageName;
            binding = new Binding("Source");
            binding.Converter = ConvertersHolder.CultureNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_TargetLanguageName;
            binding = new Binding("Target");
            binding.Converter = ConvertersHolder.CultureNameConverter;
            txtCol.Binding = binding;
            txtCol.IsReadOnly = true;
            dataGrid.Columns.Add(txtCol);

            //cboCol = new DataGridComboBoxColumn();
            //cboCol.Header = Properties.Resources.N_Target;
            //binding = new Binding("Target");
            //binding.Converter = ConvertersHolder.CultureNameConverter;
            //binding.ConverterParameter = OkeDBHelper.KnownCultures;
            //cboCol.TextBinding = binding;
            //cboCol.ItemsSource = OkeDBHelper.KnownCultures;
            //cboCol.DisplayMemberPath = "FullName";
            //dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_TranslatedName;
            txtCol.Binding = new Binding("TranslatedName");
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else if (dataGrid == dgWordDictionary)
         {
            #region dgWordDictionary
            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_SourceLanguageName;
            binding = new Binding("Source");
            binding.Converter = ConvertersHolder.CultureNameConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.KnownCultures;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            cboCol = new DataGridComboBoxColumn();
            cboCol.Header = Properties.Resources.N_TargetLanguageName;
            binding = new Binding("Target");
            binding.Converter = ConvertersHolder.CultureNameConverter;
            cboCol.TextBinding = binding;
            cboCol.ItemsSource = OkeDBHelper.KnownCultures;
            cboCol.DisplayMemberPath = "Value";
            dataGrid.Columns.Add(cboCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_OriginalWord;
            txtCol.Binding = new Binding("OriginalWord");
            dataGrid.Columns.Add(txtCol);

            txtCol = new DataGridTextColumn();
            txtCol.Header = Properties.Resources.N_TranslatedWord;
            txtCol.Binding = new Binding("TranslatedWord");
            dataGrid.Columns.Add(txtCol);
            #endregion
         }
         else
         {
            throw new NotImplementedException();
         }

      }

      #region Event Handlers
      private void Close_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void tiKTV_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgKTV.DataContext == null)
         {
            try { dgKTV.CancelEdit(); }
            catch { }

            InitDataGridTextColumn(dgKTV);
            if (_addedKTVs == null)
            {
               _ktvs = new ObservableCollection<KTV>(StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable());
               dgKTV.DataContext = _ktvs;
               txtKTVCount.Text = _ktvs.Count.ToString();
            }
            else
            {
               dgKTV.DataContext = _addedKTVs;
               txtKTVCount.Text = _addedKTVs.Count.ToString();
            }
         }
      }

      private void tiKTVPick_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgKTVPick.DataContext == null)
         {
            InitDataGridTextColumn(dgKTVPick);
            dgKTVPick.DataContext = new ObservableCollection<KTVPick>(StaticAccessor.OkeDBAccessor.Database.KTVPick.AsEnumerable());
         }
      }

      private void tiKTVTag_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgKTVTag.DataContext == null)
         {
            InitDataGridTextColumn(dgKTVTag);
            dgKTVTag.DataContext = new ObservableCollection<KTVTag>(StaticAccessor.OkeDBAccessor.Database.KTVTag.AsEnumerable());
         }
      }

      private void tiKTVType_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgKTVType.DataContext == null)
         {
            InitDataGridTextColumn(dgKTVType);
            dgKTVType.DataContext = new ObservableCollection<KTVType>(StaticAccessor.OkeDBAccessor.Database.KTVType.AsEnumerable());
         }
      }

      private void tiSinger_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgSinger.DataContext == null || dgSinger.Columns.Count == 0)
         {
            InitDataGridTextColumn(dgSinger);

            if (_addedKTVs == null)
               _singers = new ObservableCollection<Singer>(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable());
            else
            {
               _singers = _addedSingers;
                  //new ObservableCollection<Singer>((from k in _addedKTVs
                  //                                          where k.Singer != null
                  //                                          select k.Singer).Distinct().ToList());
            }

            dgSinger.DataContext = _singers;

            txtSingerCount.Text = _singers.Count.ToString();
         }
      }

      private void tiSingerTag_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgSingerTag.DataContext == null)
         {
            InitDataGridTextColumn(dgSingerTag);
            dgSingerTag.DataContext = new ObservableCollection<SingerTag>(StaticAccessor.OkeDBAccessor.Database.SingerTag.AsEnumerable());
         }
      }

      private void tiMediaClip_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgMediaClip.DataContext == null)
         {
            InitDataGridTextColumn(dgMediaClip);
            if (_addedMediaClips == null)
            {
               dgMediaClip.DataContext = new ObservableCollection<MediaClip>(StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable());
               txtMediaClipCount.Text = StaticAccessor.OkeDBAccessor.Database.MediaClip.Count().ToString();
            }
            else
            {
               dgMediaClip.DataContext = _addedMediaClips;
               txtMediaClipCount.Text = _addedMediaClips.Count.ToString();
            }
         }
      }

      private void tiMediaClipTag_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgMediaClipTag.DataContext == null)
         {
            InitDataGridTextColumn(dgMediaClipTag);
            dgMediaClipTag.DataContext = new ObservableCollection<MediaClipTag>(StaticAccessor.OkeDBAccessor.Database.MediaClipTag.AsEnumerable());
         }

      }

      private void tiMyPerformance_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgMyPerformance.DataContext == null)
         {
            InitDataGridTextColumn(dgMyPerformance);
            dgMyPerformance.DataContext = new ObservableCollection<MyPerformance>(StaticAccessor.OkeDBAccessor.Database.MyPerformance.AsEnumerable());
         }
      }

      private void tiMyPerformanceTag_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgMyPerformanceTag.DataContext == null)
         {
            InitDataGridTextColumn(dgMyPerformanceTag);
            dgMyPerformanceTag.DataContext = new ObservableCollection<MyPerformanceTag>(StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.AsEnumerable());
         }
      }

      private void tiTag_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgTag.DataContext == null)
         {
            InitDataGridTextColumn(dgTag);

            LoadTags();
            dgTag.DataContext = _tags;
         }
      }

      private void tiCultureNameMapping_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgLanguageNameMapping.DataContext == null)
         {
            InitDataGridTextColumn(dgLanguageNameMapping);
            dgLanguageNameMapping.DataContext = new ObservableCollection<LanguageNameMapping>(StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.AsEnumerable());
         }
      }

      private void tiWordDictionary_GotFocus(object sender, RoutedEventArgs e)
      {
         if (dgWordDictionary.DataContext == null)
         {
            InitDataGridTextColumn(dgWordDictionary);
            dgWordDictionary.DataContext = new ObservableCollection<WordDictionary>(StaticAccessor.OkeDBAccessor.Database.WordDictionary.AsEnumerable());
         }
      }

      private void btnDiskLabelTool_Click(object sender, RoutedEventArgs e)
      {
         DiskLabelToolWindow window = new DiskLabelToolWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         bool result = window.ShowDialog() ?? true;

         if (result)
         {
            Cursor currentCursor = this.Cursor;
            Cursor = Cursors.Wait;
            try
            {
               dgKTV.CancelEdit();
               dgMediaClip.CancelEdit();
               dgMyPerformance.CancelEdit();

               dgKTV.DataContext = null;
               dgMediaClip.DataContext = null;
               dgMyPerformance.DataContext = null;

               int modifiedKTV;
               int modifiedMediaClips;
               int modifiedMyPerf;
               int numUpdated = StaticAccessor.OkeDBAccessor.SwapDiskLabel(window.OldLabel, window.NewLabel, out modifiedKTV, out modifiedMediaClips, out modifiedMyPerf);
               Cursor = currentCursor;
               string msg = string.Format(Properties.Resources.P_EntriesUpdatedWithNewDiskLabel, numUpdated);
               msg += "\n" + string.Format(Properties.Resources.P_KTVUpdatedWithNewDiskLabel, modifiedKTV);
               msg += "\n" + string.Format(Properties.Resources.P_MediaClipUpdatedWithNewDiskLabel, modifiedMediaClips);
               msg += "\n" + string.Format(Properties.Resources.P_MyPerfUpdatedWithNewDiskLabel, modifiedMyPerf);

               MessageBox.Show(msg,
                  Properties.Resources.N_ActionFinished, MessageBoxButton.OK, MessageBoxImage.Information);

               if (tiKTV.IsSelected)
                  _UpdateKTVs();
               else if (tiMediaClip.IsSelected)
                  _UpdateMediaClips();
               else if (tiMyPerformance.IsSelected)
                  dgMyPerformance.DataContext = StaticAccessor.OkeDBAccessor.Database.MyPerformance;
            }
            catch (Exception ex)
            {
               Cursor = currentCursor;
               ExceptionHandler.HandleException(ex);
               //MessageBox.Show(ex.Message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
      }
      #endregion

      private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         try
         {
            if (StaticAccessor.OkeDBAccessor != null &&
               StaticAccessor.OkeDBAccessor.Database != null)
               StaticAccessor.SubmitMyDBChanges();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      #region KTV
      private void btnAddKTV_Click(object sender, RoutedEventArgs e)
      {

      }

      private void btnRemoveSelectedKTV_Click(object sender, RoutedEventArgs e)
      {
         if (dgKTV.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SureToDelectKTVs, Properties.Resources.N_DeleteSelectedItems, MessageBoxButton.YesNo, MessageBoxImage.Question);
         if (result == MessageBoxResult.Yes)
         {
            List<KTV> selectedKTVs = new List<KTV>();
            foreach (KTV k in dgKTV.SelectedItems)
               selectedKTVs.Add(k);

            try
            {
               //force to end cell editing
               txtSearchKTV.Focus();
               dgKTV.CancelEdit();
               dgKTV.DataContext = null;
            }
            catch (Exception ex)
            {
               if (StaticAccessor.Configuration.IsDebugEnabled)
                  ExceptionHandler.HandleException(ex);
            }

            if (_addedKTVs != null)
            {
               selectedKTVs.ForEach(k => _addedKTVs.Remove(k));
            }

            StaticAccessor.OkeDBAccessor.DeleteSelectedKTVs(selectedKTVs);

            _UpdateKTVs();
            _UpdateSingers();

            RebuildSearchIndexPending = true;
         }
      }

      private void btnRemoveSelectedKTVAndFile_Click(object sender, RoutedEventArgs e)
      {
         if (dgKTV.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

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
            List<KTV> ktvs = new List<KTV>();
            foreach (KTV k in dgKTV.SelectedItems)
               ktvs.Add(k);

            try
            {
               //force to end cell editing
               txtSearchKTV.Focus();
               dgKTV.CancelEdit();
               dgKTV.DataContext = null;
            }
            catch (Exception ex)
            {
               if (StaticAccessor.Configuration.IsDebugEnabled)
                  ExceptionHandler.HandleException(ex);
            }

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

            if (_addedKTVs != null)
            {
               ktvs.ForEach(k => _addedKTVs.Remove(k));
            }

            _UpdateKTVs();

            RebuildSearchIndexPending = true;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      private void txtSearchKTV_TextChanged(object sender, TextChangedEventArgs e)
      {
         _UpdateKTVs();
      }
      #endregion

      #region Singer
      private void btnAddSinger_Click(object sender, RoutedEventArgs e)
      {
         Singer singer = new Singer()
         {
            ID = Guid.NewGuid(),
            Name = string.Empty,
            Acronym = string.Empty,
            Type = 1,
            Version = -1,
         };
         SingerDetailWindow window = new SingerDetailWindow(false);
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.SingerDetailsControl.Singer = singer;
         window.ShowDialog();
         if (window.ChangeSaved)
         {
            try
            {
               //force to end cell editing
               txtSearchSinger.Focus();
               dgSinger.CancelEdit();
               dgSinger.DataContext = null;
            }
            catch (Exception ex)
            {
               if (StaticAccessor.Configuration.IsDebugEnabled)
                  ExceptionHandler.HandleException(ex);
            }

            //try to find singer in current db
            List<Singer> singers = StaticAccessor.OkeDBAccessor.FindSingersByName(StaticAccessor.OkeDBAccessor.Database, singer.Name);
            bool sInMasterDB = false;
            bool duplicateSingerFound = false;
            Singer singerInMasterDB = null;
            Singer singerInDBDuplicated = null;
            if (singers.Count == 0)
            {
               singerInMasterDB = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, singer.Name);
               sInMasterDB = singerInMasterDB != null;
            }
            else if (singers.Count > 0)
            {
               duplicateSingerFound = true;
               singerInDBDuplicated = singers[0];
            }

            if (sInMasterDB || duplicateSingerFound)
            {
               MessageBox.Show(sInMasterDB ? Properties.Resources.N_SingerExistInMasterDB : Properties.Resources.N_SingerExistInDB,
                  Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Question);
               if (sInMasterDB)
               {
                  singerInDBDuplicated = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, singerInMasterDB.ID);
                  if (singerInDBDuplicated == null)
                  {
                     Singer cloneSinger = OkeDBHelper.CloneEntity(singerInMasterDB) as Singer;
                     if (StaticAccessor.Configuration.IsUITraditionalChinese)
                     {
                        cloneSinger.Name = string.IsNullOrEmpty(cloneSinger.Name) ? cloneSinger.Name : cloneSinger.Name.ToTraditionalChinese();
                        cloneSinger.Alias = string.IsNullOrEmpty(cloneSinger.Alias) ? cloneSinger.Alias : cloneSinger.Alias.ToTraditionalChinese();
                     }
                     singer = StaticAccessor.OkeDBAccessor.AddSinger(cloneSinger, false, true);
                     StaticAccessor.SubmitMyDBChanges();
                     StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();
                     singer = cloneSinger;
                  }
                  else
                     singer = singerInDBDuplicated;
               }
               else
               {
                  singer = singerInDBDuplicated;
               }
               window = new SingerDetailWindow(true);
               window.Owner = this;
               window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
               window.SingerDetailsControl.Singer = singer;
               window.ShowDialog();
            }
            else
            {
               singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
               StaticAccessor.SubmitMyDBChanges();
            }

            LuceneSearchSinger.AddSingers((new Singer[] { singer }).ToList());

            _UpdateSingers();

            RebuildSearchIndexPending = true;
         }
      }

      private void btnRemoveSelectedSinger_Click(object sender, RoutedEventArgs e)
      {
         List<Singer> selectedSingers = new List<Singer>();
         foreach (object item in dgSinger.SelectedItems)
         {
            if (item is Singer)
               selectedSingers.Add(item as Singer);
         }

         if (selectedSingers.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         bool hasUnknown = false;
         foreach (Singer s in selectedSingers)
         {
            if (s.ID == OkeDBHelper.UnknowSingerID)
               hasUnknown = true;
         }
         if (hasUnknown)
         {
            MessageBox.Show(Properties.Resources.N_CannotDeleteUnknownSinger,
               Properties.Resources.N_DeleteSelectedItems, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
         }

         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SureToDelectSingers, Properties.Resources.N_DeleteSelectedItems, MessageBoxButton.YesNo, MessageBoxImage.Question);
         if (result == MessageBoxResult.Yes)
         {
            try
            {
               //force to end cell editing
               txtSearchSinger.Focus();
               dgSinger.CancelEdit();
               dgSinger.DataContext = null;
            }
            catch (Exception ex)
            {
               if (StaticAccessor.Configuration.IsDebugEnabled)
                  ExceptionHandler.HandleException(ex);
            }

            txtSearchSinger.Focus();
            dgKTV.CancelEdit();
            dgSinger.CancelEdit();

            dgKTV.DataContext = null;
            dgSinger.DataContext = null;

            List<SingerTag> tags = new List<SingerTag>();
            List<SingerRating> ratings = new List<SingerRating>();

            Singer unknownSinger = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, OkeDBHelper.UnknowSingerID);
            List<KTV> modifiedKTVs = new List<KTV>();
            foreach (Singer s in selectedSingers)
            {
               tags.AddRange(StaticAccessor.OkeDBAccessor.Database.SingerTag.Where(t => t.SingerID == s.ID).ToList());
               ratings.AddRange(StaticAccessor.OkeDBAccessor.Database.SingerRating.Where(t => t.SingerID == s.ID).ToList());

               var ktvs = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.SingerID == s.ID);
               foreach (KTV k in ktvs)
                  k.Singer = unknownSinger;
               modifiedKTVs.AddRange(ktvs.ToList());
            }

            StaticAccessor.OkeDBAccessor.Database.SingerTag.DeleteAllOnSubmit(tags);
            StaticAccessor.OkeDBAccessor.Database.SingerRating.DeleteAllOnSubmit(ratings);
            StaticAccessor.OkeDBAccessor.Database.Singer.DeleteAllOnSubmit(selectedSingers);
            StaticAccessor.SubmitMyDBChanges();
            StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();

            if (_addedSingers != null)
               selectedSingers.ForEach(s => _addedSingers.Remove(s));

            _UpdateSingers();

            LuceneSearchSinger.DeleteDocs((from s in selectedSingers select s.ID).ToList());
            LuceneSearchKTV.Reload(modifiedKTVs);

            RebuildSearchIndexPending = true;

            dgKTV.CancelEdit();
            dgKTV.DataContext = null;

            try
            {
               IEditableCollectionView collection = dgKTV.Items as IEditableCollectionView;

               if (collection.IsEditingItem)
               {
                  collection.CancelEdit();
               }
               else if (collection.IsAddingNew)
               {
                  collection.CancelNew();
               }
            }
            catch { }

            tiKTV_GotFocus(this, null);
         }
      }

      private void txtSearchSinger_TextChanged(object sender, TextChangedEventArgs e)
      {
         _UpdateSingers();
      }
      #endregion

      private void _UpdateKTVs()
      {
         string searchTxt = txtSearchKTV.Text.Trim();
         IEnumerable<KTV> ktvs = null;
         string[] filters = searchTxt.ToUpperInvariant().Split(new char[] { ' ', ',' });
         var trimmedFilters = filters.Where(s => !string.IsNullOrEmpty(s.Trim())).ToList();
         ktvs = _addedKTVs != null ? _addedKTVs.AsEnumerable() : StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable();
         if (trimmedFilters.Count > 0)
         {
            foreach (string filter in trimmedFilters)
            {
               ktvs = ktvs.Where(
                   k => (k.SongName != null && k.SongName.ToUpper().Contains(filter)) ||
                      (k.SongAcronym != null && k.SongAcronym.ToUpper().Contains(filter)));
            }
         }
         _ktvs = new ObservableCollection<KTV>(ktvs.ToList());

         dgKTV.CancelEdit();
         dgKTV.DataContext = null;
         dgKTV.DataContext = _ktvs;

         txtKTVCount.Text = _ktvs.Count.ToString();
      }

      private void _UpdateSingers()
      {
         string searchTxt = txtSearchSinger.Text.Trim();
         IEnumerable<Singer> singers = null;
         string[] filters = searchTxt.ToUpperInvariant().Split(new char[] { ' ', ',' });
         var trimmedFilters = filters.Where(s => !string.IsNullOrEmpty(s.Trim())).ToList();

         if (_addedKTVs == null)
            singers = new ObservableCollection<Singer>(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable());
         else
         {
            singers = _addedSingers;
               //new ObservableCollection<Singer>((from k in _addedKTVs
               //                                          where k.Singer != null
               //                                          select k.Singer).Distinct().ToList());
         }

         if (trimmedFilters.Count > 0)
         {
            foreach (string filter in trimmedFilters)
            {
               string paddedFilter = string.Format("%{0}%", filter);

               if (singers is System.Data.Linq.Table<Singer>)
               {
                  singers = (singers as System.Data.Linq.Table<Singer>).Where(
                      s => SqlMethods.Like(s.Name, paddedFilter) || SqlMethods.Like(s.Acronym, paddedFilter));
               }
               else
               {
                  singers = singers.Where(s =>
                     (s.Name != null && s.Name.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                     (s.Acronym != null && s.Acronym.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0));
               }
            }
         }

         dgSinger.CancelEdit();
         _singers = new ObservableCollection<Singer>(singers);
         dgSinger.DataContext = _singers;
         txtSingerCount.Text = _singers.Count.ToString();
      }

      private void _UpdateMediaClips()
      {
         string searchTxt = txtSearchMediaClips.Text.Trim();
         IEnumerable<MediaClip> MediaClips = null;
         string[] filters = searchTxt.ToUpperInvariant().Split(new char[] { ' ', ',' });
         var trimmedFilters = filters.Where(s => !string.IsNullOrEmpty(s.Trim())).ToList();
         MediaClips = _addedMediaClips != null ? _addedMediaClips.AsEnumerable() : StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable();
         if (trimmedFilters.Count > 0)
         {
            foreach (string filter in trimmedFilters)
            {
               MediaClips = MediaClips.Where(
                   m => (m.Name != null && m.Name.ToUpper().Contains(filter)) ||
                      (m.Acronym != null && m.Acronym.ToUpper().Contains(filter)) ||
                      (m.Path != null && m.Path.ToUpper().Contains(filter)));
            }
         }

         dgMediaClip.CancelEdit();
         _mediaClips = new ObservableCollection<MediaClip>(MediaClips);
         dgMediaClip.DataContext = _mediaClips;

         txtMediaClipCount.Text = _mediaClips.Count.ToString();
      }

      private void btnExportSelectedKTV_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (dgKTV.SelectedItems.Count == 0)
            {
               MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
            dlg.Title = Properties.Resources.N_FileName;
            dlg.DefaultExt = "txt";
            dlg.Filter = "Text file (*.txt)|*.txt";

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
               Dictionary<Guid, string> ktvTypes = new Dictionary<Guid, string>();
               foreach (KTVType type in StaticAccessor.OkeDBAccessor.Database.KTVType)
               {
                  ktvTypes.Add(type.ID, type.Name);
               }
               using (StreamWriter writer = new StreamWriter(dlg.FileName))
               {
                  writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}",
                     "ID",
                     Properties.Resources.N_SongName,
                     Properties.Resources.N_Acronym,
                      Properties.Resources.N_Singer,
                       Properties.Resources.N_Acronym,
                       Properties.Resources.N_Type,
                       Properties.Resources.N_Language,
                       Properties.Resources.N_AudioTrackNum,
                       Properties.Resources.N_AccompanimentAudio,
                       Properties.Resources.N_OriginalAudio,
                       Properties.Resources.N_Path);
                  foreach (KTV k in dgKTV.SelectedItems)
                  {
                     writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}",
                        k.SID,
                        k.SongName,
                        k.SongAcronym,
                        k.Singer == null ? " " : k.Singer.Name,
                        k.Singer == null ? " " : k.Singer.Acronym,
                        k.Type == null ? " " : (ktvTypes.ContainsKey(k.Type.Value) ? ktvTypes[k.Type.Value] : " "),
                        string.IsNullOrEmpty(k.Language) ? " " : k.Language,
                        k.AudioTrackNum == null ? " " : k.AudioTrackNum.Value.ToString(),
                        k.AidAcc == null ? " " : k.AidAcc.Value.ToString(),
                        k.AidOrg == null ? " " : k.AidOrg.Value.ToString(),
                        k.Path);
                  }
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnRemoveSelectedMediaClips_Click(object sender, RoutedEventArgs e)
      {
         List<MediaClip> selectedMediaClips = new List<MediaClip>();
         foreach (object item in dgMediaClip.SelectedItems)
         {
            if (item is MediaClip)
               selectedMediaClips.Add(item as MediaClip);
         }

         if (selectedMediaClips.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SureToDelectMediaClips, Properties.Resources.N_DeleteSelectedItems, MessageBoxButton.YesNo, MessageBoxImage.Question);
         if (result == MessageBoxResult.Yes)
         {
            txtSearchMediaClips.Focus();

            List<MediaClipTag> tags = new List<MediaClipTag>();
            List<MediaClipRating> raitings = new List<MediaClipRating>();

            foreach (MediaClip m in selectedMediaClips)
            {
               tags.AddRange(StaticAccessor.OkeDBAccessor.Database.MediaClipTag.Where(t => t.MediaClipID == m.ID.Value).ToList());
               raitings.AddRange(StaticAccessor.OkeDBAccessor.Database.MediaClipRating.Where(t => t.MediaClipID == m.ID.Value).ToList());
            }

            if (_addedMediaClips != null)
            {
               selectedMediaClips.ForEach(k => _addedMediaClips.Remove(k));
            }
            //delete tag and rating
            StaticAccessor.OkeDBAccessor.Database.MediaClipTag.DeleteAllOnSubmit(tags);
            StaticAccessor.OkeDBAccessor.Database.MediaClipRating.DeleteAllOnSubmit(raitings);
            StaticAccessor.OkeDBAccessor.Database.MediaClip.DeleteAllOnSubmit(selectedMediaClips);

            StaticAccessor.SubmitMyDBChanges();
            _UpdateMediaClips();

            StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
         }
      }

      private void btnRemoveSelectedMediaClipsAndFiles_Click(object sender, RoutedEventArgs e)
      {
         List<MediaClip> selectedMediaClips = new List<MediaClip>();
         foreach (object item in dgMediaClip.SelectedItems)
         {
            if (item is MediaClip)
               selectedMediaClips.Add(item as MediaClip);
         }

         if (selectedMediaClips.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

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

         txtSearchMediaClips.Focus();

         try
         {
            List<string> files = (from k in selectedMediaClips select k.Path).ToList();
            selectedMediaClips.ForEach(c => StaticAccessor.OkeDBAccessor.DeleteMediaClip(c, true));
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

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFinished, selectedMediaClips.Count,
               selectedMediaClips.Count, deletedFileCount);

            if (selectedMediaClips.Count != deletedFileCount)
            {
               message += "\n" + string.Format(Properties.Resources.P_FailedToDeleteFileCount,
                  selectedMediaClips.Count - deletedFileCount);
            }

            MessageBox.Show(message, Properties.Resources.N_Result, MessageBoxButton.OK, MessageBoxImage.Information);

            _UpdateMediaClips();

            StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }


      private void txtSearchMediaClips_TextChanged(object sender, TextChangedEventArgs e)
      {
         _UpdateMediaClips();
      }

      private void btnConvertDBToZhHant_Click(object sender, RoutedEventArgs e)
      {
         Cursor = Cursors.Wait;
         if (_addedKTVs != null || _addedMediaClips != null)
         {
            if (_addedKTVs != null)
               StaticAccessor.OkeDBAccessor.ConvertKTVsToZhHant(_addedKTVs.ToList());
            else
               StaticAccessor.OkeDBAccessor.ConvertMediaClipsToZhHant(_addedMediaClips.ToList());
         }
         else
         {
            StaticAccessor.OkeDBAccessor.ConvertDBToZhHant();
         }
         Cursor = Cursors.Arrow;

         RebuildSearchIndexPending = true;
      }

      private void btnConvertDBToZhHans_Click(object sender, RoutedEventArgs e)
      {
         Cursor = Cursors.Wait;
         if (_addedKTVs != null || _addedMediaClips != null)
         {
            if (_addedKTVs != null)
               StaticAccessor.OkeDBAccessor.ConvertKTVsToZhHans(_addedKTVs.ToList());
            else
               StaticAccessor.OkeDBAccessor.ConvertMediaClipsToZhHans(_addedMediaClips.ToList());
         }
         else
         {
            StaticAccessor.OkeDBAccessor.ConvertDBToZhHans();
         }
         Cursor = Cursors.Arrow;

         RebuildSearchIndexPending = true;
      }

      #region add/remove language
      private void btnAddCulture_Click(object sender, RoutedEventArgs e)
      {
         AddLanguageWindow window = new AddLanguageWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.ShowDialog();

         if (!string.IsNullOrEmpty(window.AddedLanguage))
         {
            //check if culture is in list already
            if (StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.FirstOrDefault(l => SqlMethods.Like(l.Source, window.AddedLanguage)) != null)
            {
               MessageBox.Show(string.Format(Properties.Resources.E_LanguageAlreadyExisted, ConvertersHolder.LanguageNameConverter.Convert(window.AddedLanguage, typeof(string), null, null)),
                  Properties.Resources.N_LanguageAlreadyExisted, MessageBoxButton.OK, MessageBoxImage.Warning);
               return;
            }

            CultureInfo ci = CultureInfo.GetCultureInfo(window.AddedLanguage);

            //add culture in db one entry per ui language
            List<LanguageNameMapping> newMappings = new List<LanguageNameMapping>();
            foreach (var cultureMap in CultureResources.SupportedCultures)
            {
               if (cultureMap.Culture == null)
                  continue;
               LanguageNameMapping languageMap = new LanguageNameMapping()
               {
                  ID = Guid.NewGuid(),
                  Source = window.AddedLanguage,
                  Target = cultureMap.Culture.IetfLanguageTag,
                  TranslatedName = ci.EnglishName
               };
               newMappings.Add(languageMap);
            }
            StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.InsertAllOnSubmit(newMappings);
            StaticAccessor.SubmitMyDBChanges();

            LanguageNameChanged = true;
            OkeDBHelper.RebuildKTVLanguageMap(CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo), StaticAccessor.OkeDBAccessor.Database);

            dgLanguageNameMapping.CancelEdit();
            dgLanguageNameMapping.DataContext = null;
            dgLanguageNameMapping.DataContext = new ObservableCollection<LanguageNameMapping>(StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.AsEnumerable());

            MessageBox.Show(string.Format(Properties.Resources.N_UpdateLanguageNameInOtherUILanguage, ConvertersHolder.LanguageNameConverter.Convert(window.AddedLanguage, typeof(string), null, null)),
                  Properties.Resources.N_UpdateLanguageName, MessageBoxButton.OK, MessageBoxImage.Information);
         }
      }

      private void btnRemoveCulture_Click(object sender, RoutedEventArgs e)
      {
         RemoveLanguageWindow window = new RemoveLanguageWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.ShowDialog();

         if (!string.IsNullOrEmpty(window.SelectedLanguage))
         {
            btnAddCulture.Focus();
            dgLanguageNameMapping.CancelEdit();
            dgLanguageNameMapping.DataContext = null;

            IEnumerable<LanguageNameMapping> mappings = from m in StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping
                                                        where m.Source == window.SelectedLanguage
                                                        select m;

            StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.DeleteAllOnSubmit(mappings);
            StaticAccessor.SubmitMyDBChanges();

            LanguageNameChanged = true;
            OkeDBHelper.RebuildKTVLanguageMap(CultureInfo.GetCultureInfo(StaticAccessor.Configuration.CultureInfo), StaticAccessor.OkeDBAccessor.Database);

            dgLanguageNameMapping.DataContext = new ObservableCollection<LanguageNameMapping>(StaticAccessor.OkeDBAccessor.Database.LanguageNameMapping.AsEnumerable());
         }
      }
      #endregion

      #region remove tagging
      private void btnRemoveMyPerfmTag_Click(object sender, RoutedEventArgs e)
      {
         if (dgMyPerformanceTag.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         btnRemoveMyPerfmTag.Focus();

         List<MyPerformanceTag> taggings = new List<MyPerformanceTag>();
         foreach (MyPerformanceTag tagging in dgMyPerformanceTag.SelectedItems)
            taggings.Add(tagging);
         StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.DeleteAllOnSubmit(taggings);
         StaticAccessor.SubmitMyDBChanges();

         dgMyPerformance.CancelEdit();
         dgMyPerformanceTag.DataContext = null;
         dgMyPerformanceTag.DataContext = new ObservableCollection<MyPerformanceTag>(StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.AsEnumerable());
      }

      private void btnRemoveKTVTag_Click(object sender, RoutedEventArgs e)
      {
         if (dgKTVTag.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         btnRemoveKTVTag.Focus();

         List<KTVTag> taggings = new List<KTVTag>();
         foreach (KTVTag tagging in dgKTVTag.SelectedItems)
            taggings.Add(tagging);
         StaticAccessor.OkeDBAccessor.Database.KTVTag.DeleteAllOnSubmit(taggings);
         StaticAccessor.SubmitMyDBChanges();

         dgKTVTag.CancelEdit();
         dgKTVTag.DataContext = null;
         dgKTVTag.DataContext = new ObservableCollection<KTVTag>(StaticAccessor.OkeDBAccessor.Database.KTVTag.AsEnumerable());
      }

      private void btnRemoveSingerTag_Click(object sender, RoutedEventArgs e)
      {
         if (dgSingerTag.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         btnRemoveSingerTag.Focus();

         List<SingerTag> taggings = new List<SingerTag>();
         foreach (SingerTag tagging in dgSingerTag.SelectedItems)
            taggings.Add(tagging);
         StaticAccessor.OkeDBAccessor.Database.SingerTag.DeleteAllOnSubmit(taggings);
         StaticAccessor.SubmitMyDBChanges();

         dgSingerTag.CancelEdit();
         dgSingerTag.DataContext = null;
         dgSingerTag.DataContext = new ObservableCollection<SingerTag>(StaticAccessor.OkeDBAccessor.Database.SingerTag.AsEnumerable());
      }

      private void btnRemoveMediaClipTag_Click(object sender, RoutedEventArgs e)
      {
         if (dgMediaClipTag.SelectedItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         btnRemoveMediaClipTag.Focus();

         List<MediaClipTag> taggings = new List<MediaClipTag>();
         foreach (MediaClipTag tagging in dgMediaClipTag.SelectedItems)
            taggings.Add(tagging);
         StaticAccessor.OkeDBAccessor.Database.MediaClipTag.DeleteAllOnSubmit(taggings);
         StaticAccessor.SubmitMyDBChanges();

         dgMediaClipTag.CancelEdit();
         dgMediaClipTag.DataContext = null;
         dgMediaClipTag.DataContext = new ObservableCollection<MediaClipTag>(StaticAccessor.OkeDBAccessor.Database.MediaClipTag.AsEnumerable());
      }
      #endregion

      private void btnRemoveTag_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (dgTag.SelectedItems.Count == 0)
               return;

            btnRemoveTag.Focus();

            List<Tag> tags = new List<Tag>();
            foreach (var item in dgTag.SelectedItems)
               tags.Add(item as Tag);

            List<KTVTag> ktvTags = new List<KTVTag>();
            List<MyPerformanceTag> myPerfTags = new List<MyPerformanceTag>();
            List<MediaClipTag> mediaClipTags = new List<MediaClipTag>();
            List<SingerTag> singerTags = new List<SingerTag>();

            foreach (Tag tag in tags)
            {
               switch ((TagType)tag.Type)
               {
                  case TagType.KTV:
                     ktvTags.AddRange(tag.KTVTag);
                     break;
                  case TagType.MediaClip:
                     mediaClipTags.AddRange(tag.MediaClipTag);
                     break;
                  case TagType.MyPerformance:
                     myPerfTags.AddRange(tag.MyPerformanceTag);
                     break;
                  case TagType.Singer:
                     singerTags.AddRange(tag.SingerTag);
                     break;
                  case TagType.Any:
                     ktvTags.AddRange(tag.KTVTag);
                     mediaClipTags.AddRange(tag.MediaClipTag);
                     myPerfTags.AddRange(tag.MyPerformanceTag);
                     singerTags.AddRange(tag.SingerTag);
                     break;
               }
            }

            if (ktvTags.Count > 0)
               StaticAccessor.OkeDBAccessor.Database.KTVTag.DeleteAllOnSubmit(ktvTags);

            if (myPerfTags.Count > 0)
               StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.DeleteAllOnSubmit(myPerfTags);

            if (mediaClipTags.Count > 0)
               StaticAccessor.OkeDBAccessor.Database.MediaClipTag.DeleteAllOnSubmit(mediaClipTags);

            if (singerTags.Count > 0)
               StaticAccessor.OkeDBAccessor.Database.SingerTag.DeleteAllOnSubmit(singerTags);

            StaticAccessor.OkeDBAccessor.Database.Tag.DeleteAllOnSubmit(tags);

            StaticAccessor.SubmitMyDBChanges();

            dgTag.CancelEdit();
            dgTag.DataContext = null;
            tiTag_GotFocus(this, null);

            //TODO other table not refreshed in datagrid
            if (ktvTags.Count > 0)
            {
               dgKTVTag.CancelEdit();
               dgKTVTag.DataContext = null;
               dgKTVTag.DataContext = StaticAccessor.OkeDBAccessor.Database.KTVTag.ToList();
            }

            if (myPerfTags.Count > 0)
            {
               dgMyPerformanceTag.CancelEdit();
               dgMyPerformanceTag.DataContext = null;
               dgMyPerformanceTag.DataContext = StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.ToList();
            }

            if (mediaClipTags.Count > 0)
            {
               dgMediaClipTag.CancelEdit();
               dgMediaClipTag.DataContext = null;
               dgMediaClipTag.DataContext = StaticAccessor.OkeDBAccessor.Database.MediaClipTag.ToList();
            }

            if (singerTags.Count > 0)
            {
               dgSingerTag.CancelEdit();
               dgSingerTag.DataContext = null;
               dgSingerTag.DataContext = StaticAccessor.OkeDBAccessor.Database.SingerTag.ToList();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void mniRemoveItemsWithFileDeleted_Click(object sender, RoutedEventArgs e)
      {
         //#region delete ktv
         //List<KTV> ktvTobeRemoved = new List<KTV>();
         //List<Guid> ktvIDs = new List<Guid>();

         //var pairredKTVs = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
         //                   where k.ID != null && k.Path != null && k.Path != string.Empty
         //                   select new { ID = k.ID.Value, Path = k.Path, K = k }).ToList();

         //foreach (var pair in pairredKTVs)
         //{
         //   if (!File.Exists(pair.Path))
         //   {
         //      ktvIDs.Add(pair.ID);
         //      //Debug.WriteLine("{0}", pair.Path);
         //      ktvTobeRemoved.Add(pair.K);
         //   }
         //}

         //StaticAccessor.OkeDBAccessor.DeleteSelectedKTVs(ktvTobeRemoved);

         //_UpdateKTVs();

         ////if (ktvIDs.Count > 0)
         ////{
         ////   if (ktvIDs.Count > 100)
         ////      StaticAccessor.OkeDBAccessor.BuildMyOkeDBKTVCache();

         ////   ktvIDs.ForEach(id => ktvTobeRemoved.AddRange(StaticAccessor.OkeDBAccessor.FindKTVByID(StaticAccessor.OkeDBAccessor.Database, id)));
         ////}

         ////ktvTobeRemoved.ForEach(k => StaticAccessor.OkeDBAccessor.DeleteKTV(k, true));
         ////StaticAccessor.SubmitMyDBChanges();

         ////StaticAccessor.OkeDBAccessor.TriggerKTVAddedRemovedEvent();
         //#endregion

         //#region delete mediaclips

         //List<MediaClip> mediaClipTobeRemoved = new List<MediaClip>();
         //List<int> mediaClipIDs = new List<int>();

         //var pairredMedia = (from m in StaticAccessor.OkeDBAccessor.Database.MediaClip
         //                    where m.Path != null && m.Path != string.Empty
         //                    select new { ID = m.SID, Path = m.Path }).ToList();

         //foreach (var pair in pairredMedia)
         //{
         //   if (!File.Exists(pair.Path))
         //   {
         //      mediaClipIDs.Add(pair.ID);
         //      Debug.WriteLine("{0}", pair.Path);
         //   }
         //}

         //if (mediaClipIDs.Count > 0)
         //{
         //   mediaClipIDs.ForEach(id => mediaClipTobeRemoved.Add(StaticAccessor.OkeDBAccessor.Database.MediaClip.First(m => m.SID == id)));
         //}

         //mediaClipTobeRemoved.ForEach(m => StaticAccessor.OkeDBAccessor.DeleteMediaClip(m, true));
         //StaticAccessor.SubmitMyDBChanges();

         //StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
         //#endregion

         DeleteKTVWithMissingFileWindow window = new DeleteKTVWithMissingFileWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         bool? result = window.ShowDialog();

         if (result.HasValue && result.Value)
         {
            //Console.WriteLine("??{0}?KTV??", window.KTVTobeRemoved.Count);
            //Console.WriteLine("??{0}???????", window.MediaClipTobeRemoved.Count);
            //Console.WriteLine("?????,???...");
            StaticAccessor.SubmitMyDBChanges();

            if (window.KTVTobeRemoved.Count > 0)
               _UpdateKTVs();
            if (window.MediaClipTobeRemoved.Count > 0)
               _UpdateMediaClips();

            string message = string.Format(Properties.Resources.P_RemoveKTVRecords, window.KTVTobeRemoved.Count);
            message += "\n" + string.Format(Properties.Resources.P_RemoveMediaClipRecords, window.MediaClipTobeRemoved.Count);

            MessageBox.Show(message, Properties.Resources.N_Result, MessageBoxButton.OK, MessageBoxImage.Information);

            RebuildSearchIndexPending = true;
         }
      }

      private void MenuItemReplaceStringInFilePath_Click(object sender, RoutedEventArgs e)
      {
         ReplaceStringWindow window = new ReplaceStringWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         bool result = window.ShowDialog() ?? true;

         if (result)
         {
            Cursor currentCursor = this.Cursor;
            Cursor = Cursors.Wait;
            try
            {
               dgKTV.CancelEdit();
               dgMediaClip.CancelEdit();
               dgMyPerformance.CancelEdit();

               dgKTV.DataContext = null;
               dgMediaClip.DataContext = null;
               dgMyPerformance.DataContext = null;

               int modifiedKTV;
               int modifiedMediaClips;
               int modifiedMyPerf;
               int numUpdated = StaticAccessor.OkeDBAccessor.ReplaceStringInPath(window.OldString, window.NewString, out modifiedKTV, out modifiedMediaClips, out modifiedMyPerf);
               Cursor = currentCursor;
               string msg = string.Format(Properties.Resources.P_EntriesUpdatedWithNewStringInPath, numUpdated);
               msg += "\n" + string.Format(Properties.Resources.P_KTVUpdatedWithNewDiskLabel, modifiedKTV);
               msg += "\n" + string.Format(Properties.Resources.P_MediaClipUpdatedWithNewDiskLabel, modifiedMediaClips);
               msg += "\n" + string.Format(Properties.Resources.P_MyPerfUpdatedWithNewDiskLabel, modifiedMyPerf);

               _UpdateKTVs();
               _UpdateMediaClips();

               dgMyPerformance.DataContext = StaticAccessor.OkeDBAccessor.Database.MyPerformance;

               MessageBox.Show(msg,
                  Properties.Resources.N_ActionFinished, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
               Cursor = currentCursor;
               ExceptionHandler.HandleException(ex);
            }
         }
      }

      private void MenuItemReplaceStringInKTVName_Click(object sender, RoutedEventArgs e)
      {
         ReplaceStringWindow window = new ReplaceStringWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.Title = Properties.Resources.N_ReplaceStringInKTVName;
         bool result = window.ShowDialog() ?? true;

         if (result)
         {
            Cursor currentCursor = this.Cursor;
            Cursor = Cursors.Wait;
            try
            {
               dgKTV.CancelEdit();
               dgKTV.DataContext = null;

               int modifiedKTV;
               int numUpdated = StaticAccessor.OkeDBAccessor.ReplaceStringInKTVName(window.OldString, window.NewString, out modifiedKTV);
               Cursor = currentCursor;
               string msg = string.Format(Properties.Resources.P_KTVNameUpdatedWithNewString, modifiedKTV);

               _ktvs = new ObservableCollection<KTV>(StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable());
               dgKTV.DataContext = _ktvs;

               if (modifiedKTV > 0)
               {
                  RebuildSearchIndexPending = true;
               }

               MessageBox.Show(msg,
                  Properties.Resources.N_ActionFinished, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
               Cursor = currentCursor;
               ExceptionHandler.HandleException(ex);
            }
         }
      }

      private void MenuItemReplaceStringInSingerName_Click(object sender, RoutedEventArgs e)
      {
         ReplaceStringWindow window = new ReplaceStringWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.Title = Properties.Resources.N_ReplaceStringInKTVName;
         bool result = window.ShowDialog() ?? true;

         if (result)
         {
            Cursor currentCursor = this.Cursor;
            Cursor = Cursors.Wait;
            try
            {
               dgSinger.CancelEdit();
               dgSinger.DataContext = null;

               int modifiedSinger;
               int numUpdated = StaticAccessor.OkeDBAccessor.ReplaceStringInSingerName(window.OldString, window.NewString, out modifiedSinger);
               Cursor = currentCursor;
               string msg = string.Format(Properties.Resources.P_KTVNameUpdatedWithNewString, modifiedSinger);

               _singers = new ObservableCollection<Singer>(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable());
               dgSinger.DataContext = _singers;

               if (modifiedSinger > 0)
               {
                  RebuildSearchIndexPending = true;
               }

               MessageBox.Show(msg,
                  Properties.Resources.N_ActionFinished, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
               Cursor = currentCursor;
               ExceptionHandler.HandleException(ex);
            }
         }
      }

      private void mniRemoveDuplicatedKTV_Click(object sender, RoutedEventArgs e)
      {
         DeleteDuplicatedKTVWindow window = new DeleteDuplicatedKTVWindow();
         window.Owner = this;
         window.ShowDialog();

         e.Handled = true;
      }

      private void mniRemoveDuplicatedKTVByLoadFromSaved_Click(object sender, RoutedEventArgs e)
      {
         DeleteDuplicatedKTVWindow window = new DeleteDuplicatedKTVWindow(true);
         if (window.PreviouslySavedLoaded)
         {
            window.Owner = this;
            window.ShowDialog();
         }

         e.Handled = true;
      }

      private void mniMoveEncryptedKTVFile_Click(object sender, RoutedEventArgs e)
      {
         MoveEncryptedKTVFileWindow window = new MoveEncryptedKTVFileWindow();
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         window.Show();
      }

      private void btnAddSelectedKTVType_Click(object sender, RoutedEventArgs e)
      {
         KTVType newType = new KTVType()
         {
            ID = Guid.NewGuid(),
            Name = Properties.Resources.N_NewType,
         };
         StaticAccessor.OkeDBAccessor.Database.KTVType.InsertOnSubmit(newType);
         StaticAccessor.SubmitMyDBChanges();
         RefreshKTVTypeList();
      }

      private void btnRemoveSelectedKTVType_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            List<KTVType> selectedTypes = new List<KTVType>();
            foreach (object item in dgKTVType.SelectedItems)
            {
               if (item is KTVType)
                  selectedTypes.Add(item as KTVType);
            }

            if (selectedTypes.Count == 0)
            {
               MessageBox.Show(Properties.Resources.N_SelectOneItemAtLeast, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SureToDelectKTVTypes,
               Properties.Resources.N_DeleteSelectedItems, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
               btnRemoveSelectedKTV.Focus();

               foreach (KTVType type in selectedTypes)
               {
                  StaticAccessor.OkeDBAccessor.DeleteKTVType(type);
               }

               StaticAccessor.OkeDBAccessor.ReloadMyDB();

               //force to reload
               dgKTV.CancelEdit();
               dgKTVType.CancelEdit();

               dgKTV.DataContext = null;
               dgKTVType.DataContext = null;
               tiKTVType_GotFocus(this, null);
               StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();
               RefreshKTVTypeList();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnAddNewKTVType_Click(object sender, RoutedEventArgs e)
      {
         KTVType ktvType = new KTVType();
         ktvType.ID = Guid.NewGuid();
         ktvType.Name = Properties.Resources.N_NewType;

         KTVTypeWindow window = new KTVTypeWindow(ktvType);
         window.Owner = this;
         window.WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner;
         bool? result = window.ShowDialog();
         if (result.HasValue && result.Value)
         {
            StaticAccessor.OkeDBAccessor.Database.KTVType.InsertOnSubmit(ktvType);
            StaticAccessor.SubmitMyDBChanges();
            StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();

            RefreshKTVTypeList();
            dgKTVType.DataContext = new ObservableCollection<KTVType>(StaticAccessor.OkeDBAccessor.Database.KTVType.AsEnumerable());
         }
      }

      private void RefreshKTVTypeList()
      {
         if (_ktvTypeCol != null)
         {
            Binding binding = new Binding("KTVType");
            //binding.Converter = ConvertersHolder.KTVTypeConverter;
            _ktvTypeCol.SelectedItemBinding = binding;
            _ktvTypeCol.ItemsSource = StaticAccessor.OkeDBAccessor.Database.KTVType.ToList();
            _ktvTypeCol.DisplayMemberPath = "Name";
         }

         BuildKTVContextMenu();
      }

      private void mniCompressDatabase_Click(object sender, RoutedEventArgs e)
      {
         //cancel edit
         dgKTV.CancelEdit();
         dgMediaClip.CancelEdit();
         dgMyPerformance.CancelEdit();

         dgKTV.DataContext = null;
         dgMediaClip.DataContext = null;
         dgMyPerformance.DataContext = null;

         string error;
         StaticAccessor.OkeDBAccessor.CompactDB(false, false, out error);

         if (!string.IsNullOrEmpty(error))
         {
            MessageBox.Show(Properties.Resources.P_FailedToCompactDatabase, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }

         //reload datagrid
         if (tiKTV.IsSelected)
            _UpdateKTVs();
         else if (tiMediaClip.IsSelected)
            _UpdateMediaClips();
         else if (tiMyPerformance.IsSelected)
            dgMyPerformance.DataContext = StaticAccessor.OkeDBAccessor.Database.MyPerformance;
      }

      private void MenuItemDeleteSingerWithNumber_Click(object sender, RoutedEventArgs e)
      {
         List<KTV> modifiedKTVs;
         StaticAccessor.OkeDBAccessor.DeleteSingerWithNameInNumbers(out modifiedKTVs);
         string error;
         StaticAccessor.OkeDBAccessor.CompactDB(false, false, out error);
      }

      #region single click edit
      //
      // SINGLE CLICK EDITING
      //
      private void DataGridCell_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         DataGridCell cell = sender as DataGridCell;
         if (cell != null && !cell.IsEditing && !cell.IsReadOnly)
         {
            if (!cell.IsFocused)
            {
               cell.Focus();
            }
            DataGrid dataGrid = FindVisualParent<DataGrid>(cell);
            if (dataGrid != null)
            {
               if (dataGrid.SelectionUnit != DataGridSelectionUnit.FullRow)
               {
                  if (!cell.IsSelected)
                     cell.IsSelected = true;
               }
               else
               {
                  DataGridRow row = FindVisualParent<DataGridRow>(cell);
                  if (row != null && !row.IsSelected)
                  {
                     row.IsSelected = true;
                  }
               }
            }
         }
      }

      static T FindVisualParent<T>(UIElement element) where T : UIElement
      {
         UIElement parent = element;
         while (parent != null)
         {
            T correctlyTyped = parent as T;
            if (correctlyTyped != null)
            {
               return correctlyTyped;
            }

            parent = VisualTreeHelper.GetParent(parent) as UIElement;
         }
         return null;
      }
      #endregion

      private void mniRebuildSearchIndex_Click(object sender, RoutedEventArgs e)
      {
         LuceneSearchHelper.RebuildIndex();
         this.Close();
      }
      
      private void mniClearHitCount_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.OkeDBAccessor.ClearHitCount();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void mniExportKTV_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
            dlg.Title = Properties.Resources.N_FileName;
            dlg.DefaultExt = "txt";
            dlg.Filter = "Text file (*.txt)|*.txt";

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
               Dictionary<Guid, string> ktvTypes = new Dictionary<Guid, string>();
               foreach (KTVType type in StaticAccessor.OkeDBAccessor.Database.KTVType)
               {
                  ktvTypes.Add(type.ID, type.Name);
               }
               using (StreamWriter writer = new StreamWriter(dlg.FileName))
               {
                  writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}",
                     "ID",
                     Properties.Resources.N_SongName,
                     Properties.Resources.N_Acronym,
                      Properties.Resources.N_Singer,
                       Properties.Resources.N_Acronym,
                       Properties.Resources.N_Type,
                       Properties.Resources.N_Language,
                       Properties.Resources.N_AudioTrackNum,
                       Properties.Resources.N_AccompanimentAudio,
                       Properties.Resources.N_OriginalAudio,
                       Properties.Resources.N_Path);
                  foreach (KTV k in StaticAccessor.OkeDBAccessor.Database.KTV)
                  {
                     writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}",
                        k.SID,
                        k.SongName,
                        k.SongAcronym,
                        k.Singer == null ? " " : k.Singer.Name,
                        k.Singer == null ? " " : k.Singer.Acronym,
                        k.Type == null ? " " : (ktvTypes.ContainsKey(k.Type.Value) ? ktvTypes[k.Type.Value] : " "),
                        string.IsNullOrEmpty(k.Language) ? " " : k.Language,
                        k.AudioTrackNum == null ? " " : k.AudioTrackNum.Value.ToString(),
                        k.AidAcc == null ? " " : k.AidAcc.Value.ToString(),
                        k.AidOrg == null ? " " : k.AidOrg.Value.ToString(),
                        k.Path);
                  }
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void mniExportMediaClip_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
            dlg.Title = Properties.Resources.N_FileName;
            dlg.DefaultExt = "txt";
            dlg.Filter = "Text file (*.txt)|*.txt";

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {                
               using (StreamWriter writer = new StreamWriter(dlg.FileName))
               {
                  writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}",
                     "ID",
                     Properties.Resources.N_Name,
                     Properties.Resources.N_Acronym,
                     Properties.Resources.N_Language,
                      Properties.Resources.N_Alias,
                       Properties.Resources.N_Codec,
                       Properties.Resources.N_DateRecorded,
                       Properties.Resources.N_Height,
                       Properties.Resources.N_Width,
                       Properties.Resources.N_Path);
                  foreach (MediaClip m in StaticAccessor.OkeDBAccessor.Database.MediaClip)
                  {
                     writer.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}",
                        m.SID,
                        m.Name,
                        m.Acronym,
                        m.Language,
                        m.Alias,
                        m.Codec,
                        m.DateRecorded,
                        m.Height,
                        m.Width,
                        m.Path
                        );
                  }
               }
            }

         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnAddTag_Click(object sender, RoutedEventArgs e)
      {
         Tag tag = new Tag() 
         {     
            Name = Properties.Resources.N_Tag,
            Type = (int)SelectedTagType.Key,
            ID = Guid.NewGuid(),
            Culture = StaticAccessor.Configuration.CultureInfo,
            Oker = StaticAccessor.OkeDBAccessor.CurrentOker
         };
         StaticAccessor.OkeDBAccessor.Database.Tag.InsertOnSubmit(tag);
         StaticAccessor.OkeDBAccessor.Database.SubmitChanges();
         StaticAccessor.OkeDBAccessor.TriggerTagChangedEvent();

         //reload tag list
         LoadTags();
      }

      private void cboTagType_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         LoadTags();
      }

      private void LoadTags()
      {
         List<Tag> tags = (from t in StaticAccessor.OkeDBAccessor.Database.Tag
                           where t.Type == (int)SelectedTagType.Key
                           select t).ToList();
         _tags.Clear();
         tags.ForEach(t => _tags.Add(t));
      }
   }
}

