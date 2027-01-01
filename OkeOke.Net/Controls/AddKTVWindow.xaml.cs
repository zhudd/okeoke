using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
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
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net;
using OkeOke.Net.ValidationRules;
using OkeOke.Net.Converters;
using OkeOke.Net.Utilities;
using System.IO;
using System.Diagnostics;
using System.Data.Linq.SqlClient;
using System.Data.Linq;
using System.Data.SqlServerCe;
using System.Data;
using System.Windows.Media.Animation;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for AddKTVWindow.xaml
    /// </summary>
    public partial class AddKTVWindow : Window
    {
       public bool KTVTypeChanged { get; private set; }

       public bool IsAddingKTV
       {
          get
          {
             return _isAddingKTV;
          }
          set
          {
             _isAddingKTV = value;
             _UpdateUI();
          }
       }
         private bool _isAddingKTV;

        //public bool IsAddingMediaClip { 
        //    get
        //    {
        //        return !_isAddingKTV;
        //    } 
        //    set
        //    {
        //        _isAddingKTV = !value;
        //        _UpdateUI();
        //    }
        //}

        public bool ItemsAdded
        {
           get { return IsAddingKTV ? AddedKTVs.Count > 0 : AddedMediaClips.Count > 0; }
        }

        public bool AddTried = false;        

        public bool IgnoreExisting { get; set; }
        public bool HideDiskLabel { get; set; }
        public bool AddFileNotInMasterDB { get; set; }

        public ObservableCollection<Folder> SelectedFolders { get; set; }

        public ObservableCollection<string> SelectedFiles { get; set; }

        private BackgroundWorker _worker;
        private List<string> _extensions = new List<string>();

        public ObservableCollection<KTV> AddedKTVs { get; set; }
        public List<Singer> AddedSingers { get; set; }
        public List<KTVTag> AddedKTVTaggings { get; set; }
        public List<KTVType> AddedKTVTypes { get; set; }
        public ObservableCollection<MediaClip> AddedMediaClips { get; set; }
        
        /// <summary>
        /// Selected KTV importer
        /// </summary>
        private IImporter _selectedImporter = null;

        private bool _delayGetMediaDetail;

        private int _fileProcessed = 0;
        private int _totalFileTobeProcessed = 100;
        private int _found = 0;

       //temp store for accessor
        private OkeDBAccessor _storedOkeDBAccessor;

        public AddKTVWindow(bool addingKTV)
        {
            SelectedFolders = new ObservableCollection<Folder>();
            SelectedFiles = new ObservableCollection<string>();

            AddedKTVs = new ObservableCollection<KTV>();
            AddedSingers = new List<Singer>();
            AddedKTVTaggings = new List<KTVTag>();
            AddedKTVTypes = new List<KTVType>();
            AddedMediaClips = new ObservableCollection<MediaClip>();

            InitializeComponent();

            IgnoreExisting = true;
            HideDiskLabel = true;
            AddFileNotInMasterDB = true;
 
            IsAddingKTV = addingKTV;

            Binding binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("SelectedFolders");
            binding.Mode = BindingMode.TwoWay;
            lvFolders.SetBinding(ListView.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("SelectedFiles");
            binding.Mode = BindingMode.TwoWay;
            lvFiles.SetBinding(ListView.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("IgnoreExisting");
            binding.Mode = BindingMode.TwoWay;
            chkIgnoreExisting.SetBinding(CheckBox.IsCheckedProperty, binding);

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("HideDiskLabel");
            binding.Mode = BindingMode.TwoWay;
            chkHideDiskLabel.SetBinding(CheckBox.IsCheckedProperty, binding);

            binding = new Binding();
            binding.Source = this;
            binding.Path = new PropertyPath("AddFileNotInMasterDB");
            binding.Mode = BindingMode.TwoWay;
            chkAddFileNotInMasterDB.SetBinding(CheckBox.IsCheckedProperty, binding);

            #region default KTV setting
            if (!IsAddingKTV)
            {
               gpbDefaultKTVSetting.Visibility = System.Windows.Visibility.Collapsed;
               
               binding = new Binding();
               binding.Path = new PropertyPath("SelectedRecordingDevice");
               binding.Mode = BindingMode.TwoWay;
               cboRecordDeviceType.SetBinding(ComboBox.TextProperty, binding);
               cboRecordDeviceType.ItemsSource = StaticAccessor.Configuration.DateRecordedFormats;
               cboRecordDeviceType.DisplayMemberPath = "Key";

            }
            else
            {
               gpbHomeVideoSetting.Visibility = System.Windows.Visibility.Collapsed;

               binding = new Binding();
               binding.Path = new PropertyPath("AccAid");
               binding.Converter = ConvertersHolder.AudioIDConverter;
               binding.Mode = BindingMode.TwoWay;
               cboDefaultAccAid.SetBinding(ComboBox.TextProperty, binding);
               cboDefaultAccAid.ItemsSource = OkeDBHelper.AudioChannelMap;
               cboDefaultAccAid.DisplayMemberPath = "Value";

               binding = new Binding("OrgAid");
               binding.Converter = ConvertersHolder.AudioIDConverter;
               binding.Mode = BindingMode.TwoWay;
               cboDefaultOrgAid.SetBinding(ComboBox.TextProperty, binding);
               cboDefaultOrgAid.ItemsSource = OkeDBHelper.AudioChannelMapNoVocalRemoval;
               cboDefaultOrgAid.DisplayMemberPath = "Value";

               binding = new Binding("Type");
               binding.Converter = ConvertersHolder.KTVTypeConverter;
               binding.Mode = BindingMode.TwoWay;
               cboDefaultType.SetBinding(ComboBox.TextProperty, binding);
               cboDefaultType.ItemsSource = StaticAccessor.OkeDBAccessor.Database.KTVType;
               cboDefaultType.DisplayMemberPath = "Name";

               binding = new Binding("Language");
               binding.Converter = ConvertersHolder.LanguageNameConverter;
               binding.Mode = BindingMode.TwoWay;
               cboDefaultLanguage.SetBinding(ComboBox.TextProperty, binding);
               cboDefaultLanguage.ItemsSource = OkeDBHelper.KTVLanguageMap;
               cboDefaultLanguage.DisplayMemberPath = "Value";
            }
            #endregion

            _worker = new BackgroundWorker();
            _worker.WorkerReportsProgress = true;
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += new DoWorkEventHandler(_worker_DoWork);

            _fileProcessed = 0;
            _worker.ProgressChanged += delegate(object s, ProgressChangedEventArgs args)
            {
               if (_totalFileTobeProcessed > 0 &&
                  (_fileProcessed + 1) * 100 / _totalFileTobeProcessed > _fileProcessed * 100 / _totalFileTobeProcessed)
               {
                  pgbScanProgress.Value = _fileProcessed;
                  lblFoundNumber.Content = _found.ToString();
               }

               _fileProcessed++;
            };

            _worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_worker_RunWorkerCompleted);
            
            pgbScanProgress.Minimum = 0;

            //StringBuilder types = new StringBuilder();
            //foreach(string type in StaticAccessor.Configuration.MediaFileExtensions)
            //{
            //    types.AppendFormat("{0}, ", type);
            //}
            //txtFileTypes.Text = types.ToString();

            fileTypeSelector.Extentions = StaticAccessor.Configuration.MediaFileExtensions;

            if (_isAddingKTV)
            {
                cboImporterPlugin.Items.Add(Properties.Resources.N_None);
                foreach (IImporter importer in ImporterAccessor.Importers)
                    cboImporterPlugin.Items.Add(importer.Name);
                cboImporterPlugin.SelectedIndex = 0;
                chkDelayGetMediaDetail.IsChecked = true;
            }

            chkDelayGetMediaDetail.IsChecked = !StaticAccessor.Configuration.NotDelayGetMediaDetail;

            _delayGetMediaDetail = !StaticAccessor.Configuration.NotDelayGetMediaDetail;

            if (_isAddingKTV)
            {
               if (StaticAccessor.Configuration.LastScannedKTVFolders != null)
                  StaticAccessor.Configuration.LastScannedKTVFolders.ForEach(f => SelectedFolders.Add(f));
            }
            else
            {
               if (StaticAccessor.Configuration.LastScannedMediaClipFolders != null)
                  StaticAccessor.Configuration.LastScannedMediaClipFolders.ForEach(f => SelectedFolders.Add(f));
            }

            DrawCanvas();

            canvas2.Visibility = System.Windows.Visibility.Collapsed;

            this.Owner = StaticAccessor.KTVRoom;
        }

        void _worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
           Execute.OnUIThread(() =>
           {
              try
              {
                 btnStart.Visibility = Visibility.Hidden;
                 btnStop.Visibility = Visibility.Hidden;
                 btnClose.Visibility = Visibility.Visible;

                 pgbScanProgress.Visibility = Visibility.Hidden;

                 btnAdd.IsEnabled = true;
                 btnRemove.IsEnabled = true;
                 //txtFileTypes.IsEnabled = true;
                 chkHideDiskLabel.IsEnabled = true;
                 chkAddFileNotInMasterDB.IsEnabled = true;
                 chkIgnoreExisting.IsEnabled = true;
                 lvFolders.IsEnabled = true;
                 cboImporterPlugin.IsEnabled = true;
                 btnAddFiles.IsEnabled = true;
                 btnRemoveFiles.IsEnabled = true;
                 lvFiles.IsEnabled = true;
                 chkDelayGetMediaDetail.IsEnabled = true;

                 //rebuild StaticAccessor.OkeDBAccessor in UI thread
                 StaticAccessor.OkeDBAccessor = _storedOkeDBAccessor;

                 StaticAccessor.OkeDBAccessor.UseMasterDBSingerCache = false;
                 StaticAccessor.OkeDBAccessor.UseMyOkeDBSingerCache = false;

                 bool insertFailedWarned = false;
                 if (_isAddingKTV && AddedKTVs.Count > 0)
                 {
                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = Properties.Resources.N_UpdatingDatabase;
                    }));

                    //insert added ktvs to database, and rebuild AddedKTV collection
                    #region insert new singer and ktvs
                    //add new KTVTypes
                    if (AddedKTVTypes.Count > 0)
                    {
                       StaticAccessor.OkeDBAccessor.Database.KTVType.InsertAllOnSubmit(AddedKTVTypes);
                       StaticAccessor.OkeDBAccessor.Database.SubmitChanges();
                    }

                    //other import plugin may need to refresh the list as well.
                    StaticAccessor.OkeDBAccessor.TriggerKTVTypeAddedRemovedEvent();
                    
                    string connectionString = StaticAccessor.OkeDBAccessor.Database.Connection.ConnectionString;

                    SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                    if (targetConnection.State != ConnectionState.Open)
                       targetConnection.Open();

                    bool modified;
                    string message;

                    SqlCeCommand writerCmd = new SqlCeCommand("Singer", targetConnection);
                    writerCmd.CommandType = CommandType.TableDirect;
                    SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                    HashSet<Guid> addedSingerIDs = new HashSet<Guid>();
                    HashSet<Guid> failedSingerIDs = new HashSet<Guid>();
                    foreach (Singer singer in AddedSingers)
                    {
                       if (addedSingerIDs.Contains(singer.ID) ||
                          failedSingerIDs.Contains(singer.ID))
                          continue;

                       SqlCeUpdatableRecord record = set.CreateRecord();
                       OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                       try
                       {
                          set.Insert(record);
                          addedSingerIDs.Add(singer.ID);
                       }
                       catch (Exception ex)
                       {
                          if (ex.Message.Contains("There is not enough disk space left for the database"))
                          {
                             MessageBox.Show(Properties.Resources.N_NotEnoughDiskSpace, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                             return;
                          }

                          //string error = string.Format("\n{0} {1}, {2} {3}", singer.ID, singer.Name, addedSingerIDs.Count, addedSingerIDs.Contains(singer.ID));
                          //ExceptionHandler.HandleException(new Exception(ex.Message + "\n" + ex.StackTrace + error));
                          Exception ex2 = ex;

                          if (ex.Message.Contains("A duplicate value cannot be inserted into a unique index"))
                          {
                             if (!failedSingerIDs.Contains(singer.ID))
                                failedSingerIDs.Add(singer.ID);
                          }

                          bool singerInMyDB = false;
                          try
                          {
                             singerInMyDB = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == singer.ID) != null;
                             ex2 = new Exception(string.Format("Failed to check in Singer {0} (ID: {1}, in mydb? {4}, selectedImporter: {5}), please try again later.\nError: {2}\n{3}",
                                singer.Name, singer.ID, ex.Message, ex.StackTrace,
                                singerInMyDB,
                                _selectedImporter == null ? string.Empty : _selectedImporter.Name));
                          }
                          catch { }

                          if (!singerInMyDB)
                             ExceptionHandler.HandleException(ex2);
                       }

                       if (modified)
                       {
                          LocalLog.WriteMessage(message);
                       }
                    }

                    StaticAccessor.SubmitMyDBChanges();
                    if (AddedSingers.Count > 0)
                       StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();

                    writerCmd = new SqlCeCommand("KTV", targetConnection);
                    writerCmd.CommandType = CommandType.TableDirect;
                    set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                    foreach (KTV ktv in AddedKTVs)
                    {
                       if (ktv.SongName == null)
                          ktv.SongName = string.Empty;

                       if (ktv.SongAcronym == null)
                          ktv.SongAcronym = string.Empty;

                       if (ktv.SingerID == null)
                          ktv.SingerID = OkeDBHelper.UnknowSingerID;
 
                       SqlCeUpdatableRecord record = set.CreateRecord();
                       OkeDBHelper.UpdateKTVRecord(ref record, ktv, true, out modified, out message);
                       if (modified && !string.IsNullOrEmpty(message))
                       {
                          LocalLog.WriteMessage(message);

                          lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                          {
                             if (lblMessage.Visibility != Visibility.Visible)
                                lblMessage.Visibility = Visibility.Visible;
                             lblMessage.Content = message;
                          }));
                       }

                       try
                       {
                          set.Insert(record);
                       }
                       catch (Exception ex)
                       {
                          bool retryOK = false;
                          if (ex.Message.Contains("String truncation: max="))
                          {
                             string shortName = null;
                             //try to short path, and try insert again
                             try
                             {
                                int length = Math.Max(1000, ktv.Path.Length * 2);
                                //StringBuilder sb = new StringBuilder(length);
                                byte[] sb = new byte[length];

                                int n = OkeOke.ZMPlayer.Api.GetShortPathNameW(Encoding.Unicode.GetBytes(ktv.Path), sb, length);
                                if (n != 0) // check for errors                                   
                                   shortName = Encoding.Unicode.GetString(sb, 0, n * 2);
                             }
                             catch { }

                             ktv.Path = shortName;
                             OkeDBHelper.UpdateKTVRecord(ref record, ktv, true, out modified, out message);

                             try 
                             {
                                set.Insert(record);
                                retryOK = true;
                             }
                             catch { }
                          }

                          if (!retryOK)
                          {
                             if (ex.Message.Contains("There is not enough disk space left for the database"))
                             {
                                MessageBox.Show(Properties.Resources.N_NotEnoughDiskSpace, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                                return;
                             }

                             Exception ex2 = ex;

                             try
                             {
                                bool singerAdded = addedSingerIDs.Contains(ktv.SingerID.GetValueOrDefault(Guid.Empty));
                                bool singerInMyDB = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == ktv.SingerID) != null;
                                bool inAddedList = AddedSingers.FirstOrDefault(s => s.ID == ktv.SingerID.GetValueOrDefault(Guid.Empty)) != null;
                                ex2 = new Exception(string.Format("Failed to check in KTV \"{0}\" (Singer: \"{1}\"({5}, added? {6}, in the list? {8}, in MyDB? {11}) Type: {2} File: {7}, SelectedImporter: {12} ktv index {13}) (AddedSinger count: {9}, AddedKTV count: {10}), please try again later.\nError: {3}\n{4}",
                                   ktv.SongName,
                                   ktv.Singer == null ? string.Empty : ktv.Singer.Name,
                                   ktv.Type,
                                   ex.Message,
                                   ex.StackTrace,
                                   ktv.SingerID,
                                   singerAdded,
                                   ktv.Path,
                                   inAddedList,
                                   AddedSingers.Count,
                                   AddedKTVs.Count,
                                   singerInMyDB,
                                   _selectedImporter == null ? string.Empty : _selectedImporter.Name,
                                   AddedKTVs.IndexOf(ktv)));

                                //try to locate singer in master db
                                if (ktv.SingerID != null && !singerInMyDB && !singerInMyDB)
                                {
                                   Singer singerInMasterDB = StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.FirstOrDefault(s => s.ID == ktv.SingerID);
                                   //Singer clone = OkeDBHelper.CloneEntity(singerInMasterDB) as Singer;
                                   //StaticAccessor.OkeDBAccessor.Database.Singer.InsertOnSubmit(clone);
                                   StaticAccessor.OkeDBAccessor.AddSinger(singerInMasterDB, false);
                                   StaticAccessor.SubmitMyDBChanges();
                                   set.Insert(record);
                                }
                             }
                             catch { }

                             if (!insertFailedWarned)
                             {
                                ExceptionHandler.HandleException(ex2);

                                insertFailedWarned = true;
                             }
                             else
                             {
                                LocalLog.WriteMessage(ex2);
                             }
                          }
                       }
                    }

                    writerCmd = new SqlCeCommand("KTVTag", targetConnection);
                    writerCmd.CommandType = CommandType.TableDirect;
                    set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                    foreach (KTVTag tagging in AddedKTVTaggings)
                    {
                       SqlCeUpdatableRecord record = set.CreateRecord();
                       OkeDBHelper.UpdateKTVTagRecord(ref record, tagging);

                       set.Insert(record);
                    }

                    targetConnection.Close();
                    #endregion

                    #region rebuild AddKTVs

                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = Properties.Resources.N_RefreshingAddedKTV;
                    }));

                    List<KTV> rebuiltList = new List<KTV>();
                    if (AddedKTVs.Count < 100)
                    {
                       List<Guid> searchedKTVIDs = new List<Guid>();
                       foreach (KTV ktv in AddedKTVs)
                       {
                          if (searchedKTVIDs.Contains(ktv.ID.Value))
                             continue;

                          var ktvs = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.ID.HasValue && k.ID == ktv.ID);
                          rebuiltList.AddRange(ktvs);
                          searchedKTVIDs.Add(ktv.ID.Value);
                       }
                    }
                    else
                    {
                       List<Guid> searchedKTVIDs = new List<Guid>();
                       foreach (KTV ktv in AddedKTVs)
                       {
                          searchedKTVIDs.Add(ktv.ID.Value);
                       }

                       foreach (KTV ktv in StaticAccessor.OkeDBAccessor.Database.KTV)
                       {
                          if (searchedKTVIDs.Contains(ktv.ID.Value))
                          {
                             rebuiltList.Add(ktv);
                          }
                       }
                    }

                    AddedKTVs = new ObservableCollection<KTV>(rebuiltList);

                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       lblMessage.Visibility = Visibility.Hidden;
                    }));
                    #endregion

                    //if (AddedKTVs.Count > 0)
                    //{
                    //    try
                    //    {
                    //        ObservableCollection<KTV> newList = new ObservableCollection<KTV>();
                    //        foreach (KTV ktv in AddedKTVs)
                    //        {
                    //            newList.Add(StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID == ktv.ID));
                    //        }
                    //        AddedKTVs = newList;
                    //    }
                    //    catch (Exception ex)
                    //    {
                    //        Debug.WriteLine(string.Format("{0} {1}", ex.Message, ex.StackTrace));
                    //        LocalLog.WriteMessage(ex);
                    //    }
                    //}
                    btnViewDetails.Visibility = AddedKTVs.Count > 0 ? Visibility.Visible : Visibility.Hidden;

                    StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
                 }
                 else
                 {
                    StaticAccessor.SubmitMyDBChanges();
                    if (AddedMediaClips.Count > 0)
                    {
                       #region insert media clip
                       string connectionString = StaticAccessor.OkeDBAccessor.Database.Connection.ConnectionString;

                       SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                       if (targetConnection.State != ConnectionState.Open)
                          targetConnection.Open();

                       bool modified;
                       string message;

                       SqlCeCommand writerCmd = new SqlCeCommand("MediaClip", targetConnection);
                       writerCmd.CommandType = CommandType.TableDirect;
                       SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                       foreach (MediaClip media in AddedMediaClips)
                       {
                          SqlCeUpdatableRecord record = set.CreateRecord();
                          OkeDBHelper.UpdateMediaClipRecord(ref record, media, true, out modified, out message);

                          if (modified)
                          {
                             LocalLog.WriteMessage(message);
                          }

                          try
                          {
                             set.Insert(record);
                          }
                          catch (Exception ex)
                          {
                             bool retryOK = false;
                             if (ex.Message.Contains("String truncation: max="))
                             {
                                string shortName = null;
                                //try to short path, and try insert again
                                try
                                {
                                   int length = Math.Max(1000, media.Path.Length * 2);
                                   //StringBuilder sb = new StringBuilder(length);
                                   byte[] sb = new byte[length];

                                   int n = OkeOke.ZMPlayer.Api.GetShortPathNameW(Encoding.Unicode.GetBytes(media.Path), sb, length);
                                   if (n != 0) // check for errors                                   
                                      shortName = Encoding.Unicode.GetString(sb, 0, n * 2);
                                }
                                catch { }

                                media.Path = shortName;
                                OkeDBHelper.UpdateMediaClipRecord(ref record, media, true, out modified, out message);

                                try 
                                {
                                   set.Insert(record);
                                   retryOK = true;
                                }
                                catch { }
                             }

                             if (!retryOK)
                             {
                                if (ex.Message.Contains("There is not enough disk space left for the database"))
                                {
                                   MessageBox.Show(Properties.Resources.N_NotEnoughDiskSpace, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                                   return;
                                }

                                Exception ex2 = new Exception(StaticAccessor.GetObjectDetails(media), ex);

                                if (!insertFailedWarned)
                                {
                                   ExceptionHandler.HandleException(ex2);

                                   insertFailedWarned = true;
                                }
                                else
                                {
                                   LocalLog.WriteMessage(ex2);
                                }
                             }
                          }
                       }
                       #endregion

                       try
                       {
                          ObservableCollection<MediaClip> newList = new ObservableCollection<MediaClip>();
                          foreach (MediaClip media in AddedMediaClips)
                          {
                             newList.Add(StaticAccessor.OkeDBAccessor.Database.MediaClip.First(m => m.ID == media.ID));
                          }
                          AddedMediaClips = newList;
                       }
                       catch (Exception ex)
                       {
                          Debug.WriteLine(string.Format("{0} {1}", ex.Message, ex.StackTrace));
                          LocalLog.WriteMessage(ex);
                       }
                    }
                    btnViewDetails.Visibility = AddedMediaClips.Count > 0 ? Visibility.Visible : Visibility.Hidden;
                 }

                 this.Close();
              }
              catch (Exception ex)
              {
                 ExceptionHandler.HandleException(ex);
              }
           });
        }

        void _worker_DoWork(object sender, DoWorkEventArgs e)
        {
           bool masterDBLocked = false;
           try
           {
              //rebuild StaticAccessor.OkeDBAccessor in this thread
              Guid okerID = Guid.Empty; ;
              Execute.OnUIThread(() => { okerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID; });
              _storedOkeDBAccessor = StaticAccessor.OkeDBAccessor;
              StaticAccessor.OkeDBAccessor = new OkeDBAccessor(StaticAccessor.Configuration.MyDatabasePath, StaticAccessor.Configuration.MasterDatabasePath);
              StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => o.ID == okerID);

              if (_selectedImporter != null)
              {
                 _selectedImporter.OkeDBAccessor = StaticAccessor.OkeDBAccessor;
              }
              
              foreach (var folder in SelectedFolders)
              {
                 LocalLog.Trace(string.Format("{0} include subfolder? {1}", folder.Path, folder.SubFolderIncluded));
              }

              List<string> files = null;

              if (_selectedImporter != null)
              {
                 try
                 {
                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = Properties.Resources.N_InitializeImporterPlugin;
                    }));

                    //always init, as singer list might be changed
                    _selectedImporter.Initialize();
                    _selectedImporter.NewMessage += new EventHandler<MessageEventArgs>(_selectedImporter_OnNewMessage);
                 }
                 catch (Exception ex)
                 {
                    MessageBox.Show(string.Format(Properties.Resources.EP_PluginInitFailed, ex.Message),
                        Properties.Resources.EP_PluginInitFailedTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                    LocalLog.WriteMessage(ex);
                 }

                 if (_selectedImporter.FolderReprocessRequired)
                 {
                    try
                    {
                       //always init, as singer list might be changed
                       files = _selectedImporter.ReprocessFolder(SelectedFolders.ToList());

                       lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                       {
                          if (lblMessage.Visibility != Visibility.Hidden)
                             lblMessage.Visibility = Visibility.Hidden;
                       }));
                    }
                    catch (Exception ex)
                    {
                       MessageBox.Show(ex.Message, "", MessageBoxButton.OK, MessageBoxImage.Error);
                       LocalLog.WriteMessage(ex);
                    }
                 }
                 else
                 {
                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = Properties.Resources.N_SearchingForFiles;
                    }));
                    files = FileSystemHelper.GetFiles(SelectedFolders.ToList(), _extensions);
                    files.AddRange(SelectedFiles);

                    lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = string.Format(Properties.Resources.P_FoundFiles, files.Count);
                    }));

                    LocalLog.Trace(string.Format("{0}> {1} Files to be added", DateTime.Now.ToLocalTime(), files.Count));
                 }

                 if (_worker.CancellationPending)
                    return;

                 if (!_selectedImporter.InitializationSucceed)
                 {
                    LocalLog.Trace("Importer failed to initialize");
                 }
              }
              else
              {
                 lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                 {
                    if (lblMessage.Visibility != Visibility.Visible)
                       lblMessage.Visibility = Visibility.Visible;
                    lblMessage.Content = Properties.Resources.N_SearchingForFiles;
                 }));

                 files = FileSystemHelper.GetFiles(SelectedFolders.ToList(), _extensions);
                 files.AddRange(SelectedFiles);

                 lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                 {
                    if (lblMessage.Visibility != Visibility.Visible)
                       lblMessage.Visibility = Visibility.Visible;
                    lblMessage.Content = string.Format(Properties.Resources.P_FoundFiles, files.Count);
                 }));

                 LocalLog.Trace(string.Format("{0} Files to be added", files.Count));
              }

              _found = 0;
              if (files != null)
                 pgbScanProgress.Dispatcher.BeginInvoke(new Action(() =>
                 { pgbScanProgress.Maximum = files.Count; _totalFileTobeProcessed = files.Count; }));

              string appDisk = AppDomain.CurrentDomain.BaseDirectory[0].ToString();

              List<string> fileInDB;

              if (_isAddingKTV)
              {
                 fileInDB = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
                             where k.Path != null && k.Path != string.Empty
                             select System.IO.Path.GetFullPath(k.Path).ToUpperInvariant()).ToList();
              }
              else
              {
                 fileInDB = (from k in StaticAccessor.OkeDBAccessor.Database.MediaClip
                             where k.Path != null && k.Path != string.Empty
                             select System.IO.Path.GetFullPath(k.Path).ToUpperInvariant()).ToList();
              }

              //try to get hold on master db
              lblMessage.Dispatcher.BeginInvoke(new Action(() =>
              {
                 if (lblMessage.Visibility != Visibility.Visible)
                    lblMessage.Visibility = Visibility.Visible;
                 lblMessage.Content = Properties.Resources.N_WaitingForMasterDBFinishUpdating;
              }));
              if (!StaticAccessor.OkeDBAccessor.MasterDBLock.TryEnterWriteLock(TimeSpan.FromMinutes(1)))
              {
                 lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                 {
                    if (lblMessage.Visibility != Visibility.Visible)
                       lblMessage.Visibility = Visibility.Visible;
                    lblMessage.Content = Properties.Resources.N_WaitingForMasterDBFinishUpdatingFailed;
                    MessageBox.Show(Properties.Resources.N_WaitingForMasterDBFinishUpdatingFailed, Properties.Resources.N_Failed, MessageBoxButton.OK, MessageBoxImage.Error);
                 }));
                 return;
              }
              else
              {
                 masterDBLocked = true;
                 lblMessage.Dispatcher.BeginInvoke(new Action(() =>
                 {
                    if (lblMessage.Visibility != Visibility.Visible)
                       lblMessage.Visibility = Visibility.Visible;
                    lblMessage.Content = string.Empty;
                 }));
              }

              Dictionary<string, bool> filesToImported = new Dictionary<string, bool>();

              lblMessage.Dispatcher.BeginInvoke(new Action(() =>
              {
                 if (lblMessage.Visibility != Visibility.Hidden)
                    lblMessage.Visibility = Visibility.Hidden;
              }));

//#if DEBUG
              ////create sample files for test
              //List<string> testFiles = new List<string>();
              //List<string> singerNames = (from s in  StaticAccessor.OkeDBAccessor.MasterDatabase.Singer
              //                           select s.Name).Take(8000).ToList();
              //foreach (string s in singerNames)
              //{
              //   for (int i = 0; i < 5; i++)
              //   {
              //      testFiles.Add(string.Format(@"f:\ktv\a\{1}-{0}.mkv", System.IO.Path.GetRandomFileName(), s));
              //   }
              //}
              //testFiles = (from s in testFiles
              //             orderby s[s.Length - 5]
              //             select s).ToList();
              //files.AddRange(testFiles);

              //string myokedb = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"data\myokedb_err2.sdf");
              //string connstring = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(myokedb).Replace("'", "''"));
              //OkeOke.Common.Data.OkeDB okeDB = new Common.Data.OkeDB(connstring);
              //files.Clear();
              //files.AddRange((from k in okeDB.KTV select k.Path).Distinct().ToList());
              //files.Add(@"E:\SONG\MKV1-178\050\88\朱晓琳\朱晓琳-梦江南(怀旧歌).MKV");
              //files.Add(@"H:\BUKU BARU\06- INDONESIA\NAGASWARA (BAND INDO CAMPURAN)\Perjuangan cinta (hello).DAT");
              //files.Add(@"G:\barat\1 2 3 4#PLAIN WHITE TS#BARAT#POP#LEFT.mpg");
//#endif

              LocalLog.Trace(string.Format("Before starting processing file, MyOkeDB ktv:{0} singer: {1}",
                 StaticAccessor.OkeDBAccessor.Database.KTV.Count(), StaticAccessor.OkeDBAccessor.Database.Singer.Count()));

              files = files.Distinct().ToList();

              foreach (string file in files)
              {
                 LocalLog.Trace(string.Format("Checking if File in DB {0}", file));

                 if (_worker.CancellationPending)
                    break;

                 bool fileInDBAlready = fileInDB.Contains(file.ToUpperInvariant());

                 if (fileInDBAlready)
                    LocalLog.Trace(string.Format("File {0} is already in database", file));

                 if (IgnoreExisting)
                 {
                    try
                    {
                       if (fileInDBAlready)
                       {
                          LocalLog.Trace("File found in DB, skip");

                          _worker.ReportProgress(1);
                          continue;
                       }
                    }
                    catch (Exception ex)
                    {
                       //more than one entry has the same path
                       LocalLog.WriteMessage(ex);
                       _worker.ReportProgress(1);
                       continue;
                    }
                 }

                 LocalLog.Trace(string.Format("File added to queue: {0}", file));

                 if (!filesToImported.ContainsKey(file))
                    filesToImported.Add(file, fileInDBAlready);
              }

              if (filesToImported.Count < 50 && _delayGetMediaDetail)
                 _delayGetMediaDetail = false;

              if (_selectedImporter != null)
                 _selectedImporter.StartBatchImport();
              else
                 DBManageHelper.NewSingers4NoImporterPlugin.Clear();

              if (_isAddingKTV)
              {
                 if (filesToImported.Count > 50)
                 {
                    Execute.OnUIThread(new Action(() =>
                    {
                       if (lblMessage.Visibility != Visibility.Visible)
                          lblMessage.Visibility = Visibility.Visible;
                       lblMessage.Content = Properties.Resources.N_BuildDatabaseCache;
                    }));
                    StaticAccessor.OkeDBAccessor.BuildMasterDBSingerCache();
                    StaticAccessor.OkeDBAccessor.BuildMyOkeDBSingerCache();
                    StaticAccessor.OkeDBAccessor.BuildMyOkeDBKTVTypeCache();

                    StaticAccessor.OkeDBAccessor.BuildMasterDBKTVCache();
                    StaticAccessor.OkeDBAccessor.BuildMyOkeDBKTVCache();

                    Execute.OnUIThread(new Action(() =>
                    {
                       lblMessage.Content = string.Empty;
                    }));
                 }
                 else
                 {
                    StaticAccessor.OkeDBAccessor.UseMasterDBSingerCache = false;
                    StaticAccessor.OkeDBAccessor.UseMyOkeDBSingerCache = false;
                    StaticAccessor.OkeDBAccessor.UseMyOkeDBKTVTypeCache = false;

                    StaticAccessor.OkeDBAccessor.UseMasterDBKTVCache = false;
                    StaticAccessor.OkeDBAccessor.UseMyOkeDBKTVCache = false;
                 }
              }

              //test
//#if DEBUG
              //filesToImported.Clear();
              //using (StreamReader reader = new StreamReader(File.OpenRead("path.txt")))
              //{
              //   while (!reader.EndOfStream)
              //   {
              //      string path = reader.ReadLine();
              //      if (!filesToImported.ContainsKey(path))
              //         filesToImported.Add(path, false);
              //   }
              //}
//#endif

              foreach (var file in filesToImported)
              {
                 if (_worker.CancellationPending)
                    break;

                 LocalLog.Trace(string.Format("Adding File {0}", file));

                 bool addingSucceeded = false;
                 if (_isAddingKTV)
                 {
                    List<KTV> addedktvs;
                    List<Singer> addedSingers;
                    List<KTVTag> addedKTVTaggings;
                    List<KTVType> addedKTVTypes;

                    Stopwatch watch = new Stopwatch();
                    watch.Start();

                    DBManageHelper.TryToAddKTV(
                        file.Key,
                        HideDiskLabel && string.Equals(file.Key[0].ToString(), appDisk, StringComparison.InvariantCultureIgnoreCase) ? file.Key.Substring(2) : file.Key,
                        file.Value,//fileInDBAlready,
                        AddFileNotInMasterDB,
                        _delayGetMediaDetail,
                        StaticAccessor.OkeDBAccessor,
                        _selectedImporter,
                        out addedktvs,
                        out addedSingers,
                        out addedKTVTaggings,
                        out addedKTVTypes);
                                        
                    

                    watch.Stop();
                    Debug.WriteLine(string.Format("DBManageHelper.TryToAddKTV: {0}ms", watch.ElapsedMilliseconds));

                    addingSucceeded = addedktvs != null && addedktvs.Count > 0;
                    if (addingSucceeded)
                    {
                       addedktvs.ForEach(k => AddedKTVs.Add(k));
                       AddedSingers.AddRange(addedSingers);
                       AddedKTVTaggings.AddRange(addedKTVTaggings);
                       AddedKTVTypes.AddRange(addedKTVTypes);
                       
                       LocalLog.Trace(string.Format("Added: {0} KTVs, {1} singers, {2} taggings, {3} types",
                          addedktvs.Count, addedSingers.Count, addedKTVTaggings.Count, addedKTVTypes.Count));

                       foreach (KTV ktv in addedktvs)
                       {
                          LocalLog.Trace(string.Format("KTV name: {0} Singer ID: {1}", ktv.SongName, ktv.SingerID));
                       }

                       foreach (Singer singer in addedSingers)
                       {
                          LocalLog.Trace(string.Format("Singer name: {0} ID: {1}", singer.Name, singer.ID));
                       }

                       LocalLog.Trace(string.Format("AddingSingers.Count: {0}, AddedKTVs.Count: {1}", AddedSingers.Count, AddedKTVs.Count));
                    }
                    else
                    {
                       LocalLog.Trace("failed to add ktv.");
                    }
                 }
                 else
                 {
                    MediaClip mediaClip = DBManageHelper.TryToAddMediaClip(
                        file.Key,
                        HideDiskLabel && string.Equals(file.Key[0].ToString(), appDisk, StringComparison.InvariantCultureIgnoreCase) ? file.Key.Substring(2) : file.Key,
                        AddFileNotInMasterDB,
                        _delayGetMediaDetail,
                        StaticAccessor.OkeDBAccessor);
                    addingSucceeded = mediaClip != null;
                    if (addingSucceeded)
                    {
                       AddedMediaClips.Add(mediaClip);
                    }
                 }

                 if (addingSucceeded)
                 {
                    _found++;                     
                 }
                 _worker.ReportProgress(1);
              }

              LocalLog.Trace(string.Format("{0}> finished processing {1} Files", DateTime.Now.ToLocalTime(), files.Count));

           }
           catch (Exception ex)
           {
              LocalLog.WriteMessage("Add files failed with error");
              LocalLog.WriteMessage(ex);
           }
           finally
           {
              if (masterDBLocked)
                 StaticAccessor.OkeDBAccessor.MasterDBLock.ExitWriteLock();
           }

           try
           {
              StaticAccessor.SubmitMyDBChanges();
           }
           catch (Exception ex)
           {
              ExceptionHandler.HandleException(ex);
           }

           //reset flag
           DBManageHelper.ClearAllCache();
        }

        void _selectedImporter_OnNewMessage(object sender, MessageEventArgs e)
        {
           lblMessage.Dispatcher.BeginInvoke(new Action(() => 
           {
              if (lblMessage.Visibility != Visibility.Visible) 
                 lblMessage.Visibility = Visibility.Visible; 
              lblMessage.Content = e.Message; 
           }));
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
           try
           {
              //save recording device settings
              if (!_isAddingKTV)
              {
                 if (!string.IsNullOrEmpty(cboRecordDeviceType.Text))
                 {
                    if (StaticAccessor.Configuration.DateRecordedFormats.ContainsKey(cboRecordDeviceType.Text))
                    {
                       if (StaticAccessor.Configuration.DateRecordedFormats[cboRecordDeviceType.Text][0] != txtDateRecordedFormat.Text)
                       {
                          StaticAccessor.Configuration.DateRecordedFormats[cboRecordDeviceType.Text][0] = txtDateRecordedFormat.Text;

                          if (StaticAccessor.Configuration.DateRecordedFormats[cboRecordDeviceType.Text][1] != txtDateRecordedSample.Text)
                          {
                             StaticAccessor.Configuration.DateRecordedFormats[cboRecordDeviceType.Text][1] = txtDateRecordedSample.Text;
                          }

                          StaticAccessor.Configuration.Save();
                       }
                    }
                    else
                    {
                       StaticAccessor.Configuration.DateRecordedFormats.Add(cboRecordDeviceType.Text, new string[] { txtDateRecordedFormat.Text, txtDateRecordedSample.Text});
                       StaticAccessor.Configuration.Save();
                    }
                 }
                 else if (!string.IsNullOrEmpty(txtDateRecordedFormat.Text))
                 {
                    MessageBox.Show(Properties.Resources.N_NameRecordingDevice, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Exclamation);
                    return;
                 }
              }
                            
              if (SelectedFolders.Count == 0 &&
                  SelectedFiles.Count == 0)
              {
                 bool skipWarning = _isAddingKTV && _selectedImporter != null && _selectedImporter.FileSearchNotRequired;
                 if (!skipWarning)
                 {
                    MessageBox.Show(Properties.Resources.N_NeedOneFolderOrFile,
                        Properties.Resources.N_NoFolderOrFileSpecified,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                 }
              }

              if (_isAddingKTV)
              {
                 StaticAccessor.Configuration.LastScannedKTVFolders = new List<Folder>(SelectedFolders.ToList());

                 if (cboDefaultType.SelectedItem == null &&
                    !string.IsNullOrEmpty(cboDefaultType.Text) &&
                    !string.IsNullOrEmpty(cboDefaultType.Text.Trim()))
                 {  
                    string typeName = cboDefaultType.Text.Trim();
                    KTVType type = StaticAccessor.OkeDBAccessor.Database.KTVType.FirstOrDefault(t => SqlMethods.Like(t.Name, typeName));

                    if (type == null)
                    {
                       //create new type
                       type = new KTVType()
                       {                           
                          ID = Guid.NewGuid(),
                          Name = typeName,
                       };
                       StaticAccessor.OkeDBAccessor.Database.KTVType.InsertOnSubmit(type);
                       StaticAccessor.SubmitMyDBChanges();

                       KTVTypeChanged = true;                      
                    }

                    StaticAccessor.Configuration.DefaultKTVSetting.Type = type.ID;
                 }
              }
              else
              {
                 StaticAccessor.Configuration.LastScannedMediaClipFolders = new List<Folder>(SelectedFolders.ToList());
              }
              StaticAccessor.Configuration.Save();

              btnStart.Visibility = Visibility.Hidden;
              btnStop.Visibility = Visibility.Visible;
              btnClose.Visibility = Visibility.Hidden;

              lblFoundNumber.Visibility = Visibility.Visible;
              lblFound.Visibility = Visibility.Visible;
              pgbScanProgress.Visibility = Visibility.Visible;

              btnAdd.IsEnabled = false;
              btnRemove.IsEnabled = false;
              //txtFileTypes.IsEnabled = false;
              chkHideDiskLabel.IsEnabled = false;
              chkAddFileNotInMasterDB.IsEnabled = false;
              chkIgnoreExisting.IsEnabled = false;
              lvFolders.IsEnabled = false;
              cboImporterPlugin.IsEnabled = false;
              btnAddFiles.IsEnabled = false;
              btnRemoveFiles.IsEnabled = false;
              lvFiles.IsEnabled = false;
              chkDelayGetMediaDetail.IsEnabled = false;

              //build the list of extensions
              //_extensions.Clear();
              //StaticAccessor.Configuration.MediaFileExtensions.Clear();
              //string[] exts = txtFileTypes.Text.Replace("*.", "").Split(new char[] { ',', ' ' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
              //foreach (string ext in exts)
              //{
              //   StaticAccessor.Configuration.MediaFileExtensions.Add(ext);
              //   _extensions.Add("." + ext.ToLowerInvariant());
              //}
              ////save extensions
              //StaticAccessor.Configuration.Save();
              _extensions = fileTypeSelector.Extentions;
              bool listChanged = false;
              if (_extensions.Count != StaticAccessor.Configuration.MediaFileExtensions.Count)
                 listChanged = true;
              else
              {
                 foreach (string extention in _extensions)
                 {
                    if (!StaticAccessor.Configuration.MediaFileExtensions.Contains(extention))
                    {
                       listChanged = true;
                       break;
                    }
                 }
              }
              if (listChanged)
              {
                 StaticAccessor.Configuration.MediaFileExtensions = _extensions;
                 StaticAccessor.Configuration.Save();
              }

              if (_selectedImporter != null)
                 _selectedImporter.Configure();

              _delayGetMediaDetail = chkDelayGetMediaDetail.IsChecked ?? false;
              if (StaticAccessor.Configuration.NotDelayGetMediaDetail == _delayGetMediaDetail)
              {
                 StaticAccessor.Configuration.NotDelayGetMediaDetail = !_delayGetMediaDetail;
                 StaticAccessor.Configuration.Save();
              }

              AddTried = true;

              StartSpin();

              _worker.RunWorkerAsync();
           }
           catch (Exception ex)
           {
              LocalLog.WriteMessage(ex);
              MessageBox.Show("Unexpected error occurs while trying to add KTV, please check log.txt for details.", Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
           }
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            _worker.CancelAsync();
            StopSpin();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
           if (this._isAddingKTV && this.AddedKTVs.Count > 0)
              DBUpdateManager.ChangeMade();

            this.Close();
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
           System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog();
           dlg.ShowNewFolderButton = false;
           dlg.Description = this.IsAddingKTV ? Properties.Resources.N_SelectKTVFolder : Properties.Resources.N_SelectMediaClipFolder;

           string selectedPath = System.IO.Directory.Exists("c:") ? "c:" : string.Empty;

           if (_isAddingKTV)
           {
              if (!string.IsNullOrEmpty(StaticAccessor.Configuration.LastScannedKTVFolder) &&
                 Directory.Exists(StaticAccessor.Configuration.LastScannedKTVFolder))
                 selectedPath = StaticAccessor.Configuration.LastScannedKTVFolder;
           }
           else
           {
              if (!string.IsNullOrEmpty(StaticAccessor.Configuration.LastScannedMediaClipFolder) &&
                 Directory.Exists(StaticAccessor.Configuration.LastScannedMediaClipFolder))
                 selectedPath = StaticAccessor.Configuration.LastScannedMediaClipFolder;
           }

           if (!string.IsNullOrEmpty(selectedPath))
           {
              try 
              {
                 selectedPath = System.IO.Path.GetFullPath(selectedPath);
              }
              catch { }
              dlg.SelectedPath = selectedPath;
           }

           if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
           {
              Folder folder = new Folder();
              folder.Path = dlg.SelectedPath;
              folder.SubFolderIncluded = true;
              //MessageBoxResult.Yes == MessageBox.Show(Properties.Resources.N_IncludeSubfoldersQ, Properties.Resources.N_IncludeSubfolders, MessageBoxButton.YesNo, MessageBoxImage.Question);
              SelectedFolders.Add(folder);

              if (_isAddingKTV)
              {
                 StaticAccessor.Configuration.LastScannedKTVFolder = dlg.SelectedPath;
              }
              else
              {
                 StaticAccessor.Configuration.LastScannedMediaClipFolder = dlg.SelectedPath;
              }
              StaticAccessor.Configuration.Save();
           }
        }

        private void btnRemove_Click(object sender, RoutedEventArgs e)
        {
            Folder[] items = new Folder[lvFolders.SelectedItems.Count];
            lvFolders.SelectedItems.CopyTo(items, 0);
            foreach (Folder item in items)
            {
                SelectedFolders.Remove(item);
            }
        }

        private void _UpdateUI()
        {
            this.Title = _isAddingKTV ? Properties.Resources.N_AddMoreKTV : Properties.Resources.N_AddMoreMediaClip;
            lblKTV.Content = _isAddingKTV ? Properties.Resources.N_KTV : Properties.Resources.N_MediaClip;

            if(!_isAddingKTV)
                pnlImporterPlugin.Visibility = Visibility.Collapsed;
        }

        private void cboImporterPlugin_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
           if (cboImporterPlugin.SelectedIndex > 0)
           {
              _selectedImporter = ImporterAccessor.Importers[cboImporterPlugin.SelectedIndex - 1];
              _selectedImporter.IsTraditionalChinese = StaticAccessor.Configuration.IsUITraditionalChinese;
           }
           else
           {
              _selectedImporter = null;
           }
        }

        private void Window_ContentRendered(object sender, EventArgs e)
        {
           if (SelectedFolders.Count == 0)
              btnAdd_Click(this, null);           
        }

        private void btnAddFiles_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
            dlg.Multiselect = true;
            
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                foreach (string file in dlg.FileNames)
                {
                    SelectedFiles.Add(file);
                }
            }
        }

        private void btnRemoveFiles_Click(object sender, RoutedEventArgs e)
        {
            string[] items = new string[lvFiles.SelectedItems.Count];
            lvFiles.SelectedItems.CopyTo(items, 0);
            foreach (string item in items)
            {
                SelectedFiles.Remove(item);
            }
        }

        private void viewDetails_Click(object sender, RoutedEventArgs e)
        {
            //if (_isAddingKTV)
            //{
            //    AddedKTVFilesWindow window = new AddedKTVFilesWindow();
            //    window.AddedKTVs = AddedKTVs;
            //    window.ShowDialog();
            //}
            //else
            //{
            //    AddedMediaClipFilesWindow window = new AddedMediaClipFilesWindow();
            //    window.AddedMediaClips = AddedMediaClips;
            //    window.ShowDialog();
            //}

           if (_isAddingKTV)
           {
              DBManageWindow window = new DBManageWindow(AddedKTVs);
              window.ShowDialog();
           }
           else
           {
              DBManageWindow window = new DBManageWindow(AddedMediaClips);
              window.ShowDialog();
           }
        }

        public void SetContext()
        {
           gpbDefaultKTVSetting.DataContext = StaticAccessor.Configuration.DefaultKTVSetting;

           gpbHomeVideoSetting.DataContext = StaticAccessor.Configuration;

           cboRecordDeviceType_SelectionChanged(this, null);
        }

        private void cboRecordDeviceType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
           if (cboRecordDeviceType.SelectedItem != null &&
               StaticAccessor.Configuration.DateRecordedFormats.ContainsKey(((KeyValuePair<string, string[]>)cboRecordDeviceType.SelectedItem).Key))
           {
              string key = ((KeyValuePair<string, string[]>)cboRecordDeviceType.SelectedItem).Key;
              txtDateRecordedFormat.Text = StaticAccessor.Configuration.DateRecordedFormats[key][0];
              txtDateRecordedSample.Text = StaticAccessor.Configuration.DateRecordedFormats[key][1];
           }
           else
           {
              txtDateRecordedFormat.Text = string.Empty;
              txtDateRecordedSample.Text = string.Empty;
           }
        }

        private void txtDateRecordedSample_TextChanged(object sender, TextChangedEventArgs e)
        {
           if (cboRecordDeviceType.SelectedItem != null &&
              StaticAccessor.Configuration.DateRecordedFormats.ContainsKey(((KeyValuePair<string, string[]>)cboRecordDeviceType.SelectedItem).Key))
           {
              string key = ((KeyValuePair<string, string[]>)cboRecordDeviceType.SelectedItem).Key;
              string format = StaticAccessor.Configuration.DateRecordedFormats[key][0];
              string input = txtDateRecordedSample.Text;

              DateTime? timestamp = OkeDBHelper.ParseDateTime(input, format);
              if (timestamp == null)
                 lblDateRecordedSample.Content = Properties.Resources.N_FailedToParse;
              else
                 lblDateRecordedSample.Content = timestamp.ToString();
           }
        }

        void DrawCanvas()
        {
           for (int i = 0; i < 12; i++)
           {
              Line line = new Line()
              {
                 X1 = 12.5,
                 X2 = 12.5,
                 Y1 = 0,
                 Y2 = 5,
                 StrokeThickness = 1.25,
                 Stroke = Brushes.White,
                 Width = 25,
                 Height = 25
              };
              line.VerticalAlignment = VerticalAlignment.Center;
              line.HorizontalAlignment = HorizontalAlignment.Center;
              line.RenderTransformOrigin = new Point(.5, .5);
              line.RenderTransform = new RotateTransform(i * 30);
              line.Opacity = (double)i / 12;
              canvas1.Children.Add(line);
           }
        }

        void StartSpin()
        {
           canvas2.Visibility = System.Windows.Visibility.Visible;
           canvas1.Visibility = System.Windows.Visibility.Visible;
           DoubleAnimation a = new DoubleAnimation();
           a.From = 0; a.To = 360;
           a.RepeatBehavior = RepeatBehavior.Forever;
           a.SpeedRatio = 0.2;
           spin1.BeginAnimation(RotateTransform.AngleProperty, a);
        }

        void StopSpin()
        {
           canvas2.Visibility = System.Windows.Visibility.Collapsed;
           canvas1.Visibility = System.Windows.Visibility.Hidden;
        }
    }
}
