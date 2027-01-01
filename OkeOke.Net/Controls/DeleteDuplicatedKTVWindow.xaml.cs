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
using System.Windows.Shapes;
using System.IO;
using OkeOke.Common.Data;
using System.ComponentModel;
using OkeOke.Common;
using System.Runtime.Serialization;
using Microsoft.Win32;
using System.Diagnostics;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DeleteDuplicatedKTVWindow.xaml
   /// </summary>
   public partial class DeleteDuplicatedKTVWindow : Window
   {
      public bool LoadPreviouslySaved = false;

      public bool PreviouslySavedLoaded = false;

      string _savedListFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"data\SavedDuplicatedKTV.xml");

      List<DuplicatedKTVs> _duplicates;

      List<KTVItem> KTVItems;

      BackgroundWorker _workerDelete;

      BackgroundWorker _workerScanDB;

      int _ktvRecordsDeleted = 0;
      int _filesDeleted = 0;

      BusyModel _busyModel = new BusyModel();
      
      public DeleteDuplicatedKTVWindow()
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;
                  
         _workerDelete = new BackgroundWorker();
         _workerDelete.WorkerSupportsCancellation = true;
         _workerDelete.WorkerReportsProgress = true;
         _workerDelete.DoWork += new DoWorkEventHandler(_worker_DoWork);
         _workerDelete.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_worker_RunWorkerCompleted);
         _workerDelete.ProgressChanged += new ProgressChangedEventHandler(_worker_ProgressChanged);

         _workerScanDB = new BackgroundWorker();
         _workerScanDB.WorkerSupportsCancellation = true;
         _workerScanDB.WorkerReportsProgress = true;
         _workerScanDB.DoWork += new DoWorkEventHandler(_workerScanDB_DoWork);
         _workerScanDB.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_workerScanDB_RunWorkerCompleted);
         _workerScanDB.ProgressChanged += new ProgressChangedEventHandler(_workerScanDB_ProgressChanged);

         btnStart.Visibility = System.Windows.Visibility.Collapsed;

         this.Loaded += new RoutedEventHandler(DeleteDuplicatedKTVWindow_Loaded);
         this.Closing += new CancelEventHandler(DeleteDuplicatedKTVWindow_Closing);
         //progress.Visibility = System.Windows.Visibility.Visible;
         //progress.IsIndeterminate = true;
         //message.Content = Properties.Resources.N_ScanDB4DuplicatedKTVFiles;

         busyIndicator.DataContext = _busyModel;
         _busyModel.IsBusy = false;
      }

      void DeleteDuplicatedKTVWindow_Closing(object sender, CancelEventArgs e)
      {
         if (_workerScanDB.IsBusy)
         {
            _workerScanDB.CancelAsync();
         }

         if (_workerDelete.IsBusy)
         {
            _workerDelete.CancelAsync();
         }
      }

      public DeleteDuplicatedKTVWindow(bool loadSaved) : this()
      {
         LoadPreviouslySaved = loadSaved;

         if (loadSaved == true)
         {
            PreviouslySavedLoaded = LoadSavedDuplicates();
            if (PreviouslySavedLoaded)
            {
               GetKTVItemsFromDuplicates();

               btnStart.Visibility = System.Windows.Visibility.Visible;

               progress.Visibility = System.Windows.Visibility.Hidden;
               progress.IsIndeterminate = false;
               progress.Value = 0;

               btnStart.Visibility = System.Windows.Visibility.Visible;
            }
         } 
      }

      void _workerScanDB_ProgressChanged(object sender, ProgressChangedEventArgs e)
      {
         Execute.OnUIThread(() => { progress.Value = e.ProgressPercentage; });
      }

      void DeleteDuplicatedKTVWindow_Loaded(object sender, RoutedEventArgs e)
      {
         if (!LoadPreviouslySaved)
         {
            DeleteDuplicateKTVSettingWindow settingWindow = new DeleteDuplicateKTVSettingWindow();
            settingWindow.ShowDialog();
            _workerScanDB.RunWorkerAsync();

            _busyModel.IsBusy = true;
            _busyModel.BusyMessage = Properties.Resources.N_ScanDB4DuplicatedKTVFiles;
            _busyModel.ButtonContent = Properties.Resources.N_Cancel;
            _busyModel.CancelCommand = new DelegateCommand(ScanDBCancelled, new Func<object,bool>((o) => true));
            _busyModel.CanCancel = true;
         }
      }

      private void ScanDBCancelled(object parameter)
      {
         ButtonCancel_Click(this, null);
      }

      void _workerScanDB_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         if (e.Cancelled ||
            e.Result != null)
         {
            if (e.Result != null)
            {
               MessageBox.Show(e.Result.ToString(), Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            this.Close();
            return;
         }

         if (_duplicates == null)
            _duplicates = new List<DuplicatedKTVs>();

         GetKTVItemsFromDuplicates();

         btnStart.Visibility = System.Windows.Visibility.Visible;

         //message.Visibility = System.Windows.Visibility.Hidden;
         progress.Visibility = System.Windows.Visibility.Hidden;
         progress.IsIndeterminate = false;
         progress.Value = 0;

         btnStart.Visibility = System.Windows.Visibility.Visible;

         busyIndicator.IsBusy = false;
      }

      void GetKTVItemsFromDuplicates()
      {
         LocalLog.Trace(string.Format("GetKTVItemsFromDuplicates enter. _duplicates {0}", _duplicates.Count));

         KTVItems = (from d in _duplicates
                     from k in d.KTVItems
                     orderby k.SongName
                     select k).ToList();

         if (KTVItems.Count > 1000)
         {
            int dupCount = KTVItems.Count;
            KTVItems = KTVItems.Take(1000).ToList();

            MessageBox.Show(string.Format(Properties.Resources.P_TooManyDuplicatesWarning, dupCount),
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
         }

         LocalLog.Trace(string.Format("KTVItems {0}", KTVItems.Count));

         if (KTVItems.Count == 0)
         {
            MessageBox.Show(Properties.Resources.N_NoDuplicateKTVFound,
               Properties.Resources.N_NoDuplicateKTVFoundTitle,
               MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
            return;
         }

         message.Content = string.Format(Properties.Resources.P_DuplicateKTVFoundResult, _duplicates.Count, KTVItems.Count);

         //CollectionViewSource source = new CollectionViewSource();
         //source.GroupDescriptions.Add(new PropertyGroupDescription("SongName"));
         //source.Source = KTVItems;
         //Binding binding = new Binding();
         //binding.Source = source;
         //listView.SetBinding(ListView.ItemsSourceProperty, binding);
                   
         listView.ItemsSource = KTVItems;
         ListCollectionView view = CollectionViewSource.GetDefaultView(listView.ItemsSource) as ListCollectionView;
         view.GroupDescriptions.Add(new PropertyGroupDescription("SongName"));
       
         LocalLog.Trace("GetKTVItemsFromDuplicates exit");
      }

      void _workerScanDB_DoWork(object sender, DoWorkEventArgs e)
      {
         LocalLog.Trace("_workerScanDB_DoWork enter");
         try
         {
            List<GroupedKTV> ktvGroups = new List<GroupedKTV>();

            try
            {
               OkeDBAccessor accessor = new OkeDBAccessor(StaticAccessor.OkeDBAccessor.MyDBConnectionString);
               ktvGroups = (from k in accessor.Database.KTV.ToList()
                            group k by k.SongName.ToUpperInvariant() into g
                            where g.Count() > 1
                            select new GroupedKTV() { SongName = g.Key, KTVs = new List<KTVContract>((from k in g select new KTVContract(k, true)).AsEnumerable()) }).ToList();

               Dictionary<Guid, string> singerNames = (from s in accessor.Database.Singer
                                                       select new { ID = s.ID, Name = s.Name }).ToDictionary((p) => p.ID, (p) => p.Name);

               accessor.Dispose();

               foreach (var g in ktvGroups)
               {
                  foreach (KTVContract k in g.KTVs)
                  {
                     if (k.SingerID != null &&
                        singerNames.ContainsKey(k.SingerID.Value))
                        k.SingerName = singerNames[k.SingerID.Value];
                  }
               }

               if (_workerScanDB.CancellationPending)
               {
                  LocalLog.Trace("_workerScanDB_DoWork cancelled");
                  return;
               }

               Dispatcher.Invoke(new Action(() =>
               {
                  progress.IsIndeterminate = false;
                  progress.Maximum = ktvGroups.Count;
                  progress.Minimum = 0;
                  progress.Value = 0;
               }));
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }

            try
            {
               int counter = 1;
               _duplicates = new List<DuplicatedKTVs>();
               LocalLog.Trace(string.Format("{0} ktv groups", ktvGroups.Count));

               foreach (var g in ktvGroups)
               {
                  if (_workerScanDB.CancellationPending)
                  {
                     LocalLog.Trace("_workerScanDB_DoWork cancelled");
                     return;
                  };

                  //new way
                  //index songname + singer names
                  var ktvByPath = (from k in g.KTVs
                                   group k by k.Path into gbyPath
                                   select new { Path = gbyPath.Key, KTVs = gbyPath }).ToList();

                  List<GroupedKTV> groups = new List<GroupedKTV>();

                  foreach (var gbyPath in ktvByPath)
                  {
                     GroupedKTV grouped = new GroupedKTV();
                     grouped.SongName = gbyPath.KTVs.First().SongName.ToUpperInvariant() + " -- ";
                     if (gbyPath.KTVs.Count() > 1)
                     {
                        try
                        {
                           List<string> singers = (from k in gbyPath.KTVs
                                                   orderby k.SingerName
                                                   select k.SingerName).ToList();

                           singers.ForEach(s => grouped.SongName += s + ", ");
                           grouped.SongName = grouped.SongName.Substring(0, grouped.SongName.Length - 2);
                        }
                        catch
                        {
                           //all KTV has no singer
                        }
                     }
                     else
                     {
                        grouped.SongName += gbyPath.KTVs.First().SingerName;
                     }
                     grouped.KTVs = gbyPath.KTVs.ToList();
                     groups.Add(grouped);
                  }

                  var groupBySongSingers = (from g1 in groups
                                            group g1 by g1.SongName.ToUpperInvariant() into gbySongSiners
                                            select new { SongName = gbySongSiners.Key, Groups = gbySongSiners }).ToList();

                  foreach (var groupGroup in groupBySongSingers)
                  {
                     List<KTVContract> ktvs = (from g1 in groupGroup.Groups
                                               from k in g1.KTVs
                                               select k).ToList();
                     if (ktvs.Count == 1)
                        continue;

                     try
                     {
                        if ((from k in ktvs
                             select System.IO.Path.GetFullPath(k.Path).ToUpperInvariant()).Distinct().Count() <= 1)
                           continue;
                     }
                     catch { continue; }

                     DuplicatedKTVs dup = new DuplicatedKTVs(groupGroup.SongName, ktvs);
                     _duplicates.Add(dup);
                  }

                  _workerScanDB.ReportProgress(counter);
                  counter++;
               }
            }
            catch (Exception ex)
            {
               if (ex is FileNotFoundException)
               {
                  LocalLog.WriteMessage(ex);
                  e.Result = Properties.Resources.N_FileNotExistItemFound;
               }
               else
               {
                  ExceptionHandler.HandleException(ex);
                  e.Result = ex.Message;
               }
            }

            MediaInfoCache.Instance.Save();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            e.Result = ex.Message;
         }

         LocalLog.Trace("_workerScanDB_DoWork exit");
      }

      class GroupedKTV
      {
         public string SongName { get; set; }
         public List<KTVContract> KTVs { get; set; }
      }

      void _worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
      {
         progress.Value += 1;

         if (e.UserState != null)
         {
            if(e.ProgressPercentage == 0)
               message.Content = string.Format(Properties.Resources.P_DeletingKTVRecord, e.UserState);
            else
               message.Content = string.Format(Properties.Resources.P_DeletingFile, e.UserState);
         }
      }

      void _worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         if (e.Cancelled)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDuplicatedKTVCancelled, _ktvRecordsDeleted, _filesDeleted),
               Properties.Resources.N_Cancel, MessageBoxButton.OK, MessageBoxImage.Information);
         }
         else if (e.Result != null && e.Result is Exception)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDuplicatedKTVFailed, (e.Result as Exception).Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         else
         {
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDuplicatedKTVFinished, _ktvRecordsDeleted, _filesDeleted),
               Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
         }

         LuceneSearchHelper.RebuildIndex();

         this.Close();
      }

      void _worker_DoWork(object sender, DoWorkEventArgs e)
      {
         try
         {
            //delete ktv record
            List<KTVContract> ktvsToBeDeleted = (from d in _duplicates
                                                 from k in d.KTVItems
                                                 where k.Delete
                                                 from ktv in k.KTVsWithSameFile
                                                 select ktv).Distinct().ToList();
            List<string> filesToBeDeleted = (from d in _duplicates
                                             from k in d.KTVItems
                                             where k.Delete
                                             select k.FullPath).Distinct().ToList();

            int max = ktvsToBeDeleted.Count + filesToBeDeleted.Count;
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
               progress.Minimum = 0;
               progress.Maximum = max;
            }));

            //delete files            
            foreach (string file in filesToBeDeleted)
            {
               if (_workerDelete.CancellationPending)
               {
                  e.Cancel = true;
                  return;
               }

               _workerDelete.ReportProgress(1, file);

               try
               {
                  try
                  {
                     File.Delete(file);
                  }
                  catch (UnauthorizedAccessException)
                  {
                     File.SetAttributes(file, FileAttributes.Normal);
                     File.Delete(file);
                  }
                  _filesDeleted++;

                  string kscFile = file.Substring(0, file.Length - System.IO.Path.GetExtension(file).Length) + ".ksc";
                  if (System.IO.File.Exists(kscFile))
                  {
                     try
                     {
                        File.Delete(kscFile);
                     }
                     catch (UnauthorizedAccessException)
                     {
                        File.SetAttributes(kscFile, FileAttributes.Normal);
                        File.Delete(kscFile);
                     }
                  }
               }
               catch (Exception ex)
               {
                  string error = string.Format("Failed to delete file: {0} error {1}", file, ex.Message);
                  this.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     message.Content = error;
                     LocalLog.WriteMessage(error);
                  }));
               }
            }

            foreach (KTVContract ktv in ktvsToBeDeleted)
            {
               if (_workerDelete.CancellationPending)
               {
                  e.Cancel = true;
                  return;
               }

               //string ktvName = ktv.SongName;
               //this.Dispatcher.BeginInvoke(new Action(() =>
               //{
               //   message.Text = "";
               //}));

               _workerDelete.ReportProgress(0, ktv.SongName);

               Execute.OnUIThread(() =>
               {
                  StaticAccessor.OkeDBAccessor.DeleteKTV(ktv, true);
               });

               _ktvRecordsDeleted++;
            }
            Execute.OnUIThread(() =>
            {
               StaticAccessor.SubmitMyDBChanges();
               StaticAccessor.OkeDBAccessor.TriggerKTVAddedRemovedEvent();
            });

            if (!File.Exists(_savedListFile))
               File.Delete(_savedListFile);
         }
         catch (Exception ex)
         {
            e.Result = ex;
            LocalLog.WriteMessage(ex);
         }
      }

      private void ButtonStart_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_RemoveDuplicatedKTVWarning,
                Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Warning);

         if (result == MessageBoxResult.No)
         {
            this.Close();
            return;
         }

         listView.IsEnabled = false;
         toolBar.IsEnabled = false;

         message.Visibility = System.Windows.Visibility.Visible;
         progress.Visibility = System.Windows.Visibility.Visible;

         btnStart.Visibility = System.Windows.Visibility.Collapsed;

         _workerDelete.RunWorkerAsync();
      } 

      private void ButtonCancel_Click(object sender, RoutedEventArgs e)
      {
         if (_workerDelete.IsBusy)
         {
            _workerDelete.CancelAsync();
         }
         else
         {
            if (_workerScanDB.IsBusy)
               _workerScanDB.CancelAsync();

            this.DialogResult = false;
            this.Close();
         }
      }

      private void listView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         if (listView.SelectedItem != null)
         {
            UIElement uiElement = listView.ItemContainerGenerator.ContainerFromItem(listView.SelectedItem) as UIElement;
            if (uiElement != null && uiElement.IsMouseOver)
            {
               StaticAccessor.Player.Play((listView.SelectedItem as KTVItem).FullPath);
            }
         }
      }

      private void btnCheckSelectedItems_Click(object sender, RoutedEventArgs e)
      {
         foreach (KTVItem item in listView.SelectedItems)
            item.Delete = true;
      }

      private void btnUncheckSelectedItems_Click(object sender, RoutedEventArgs e)
      {
         foreach (KTVItem item in listView.SelectedItems)
            item.Delete = false;
      }

      private void btnSetting_Click(object sender, RoutedEventArgs e)
      {
         string oldFolder = StaticAccessor.Configuration.KeepFileInFolder;
         DeleteDuplicateKTVSettingWindow settingWindow = new DeleteDuplicateKTVSettingWindow();
         bool? result = settingWindow.ShowDialog();

         if (result.GetValueOrDefault(false) &&
            !string.Equals(oldFolder, StaticAccessor.Configuration.KeepFileInFolder, StringComparison.InvariantCultureIgnoreCase))
         {
            try
            {
               Cursor = Cursors.Wait;
               //reset folder delete flag
               _duplicates.ForEach(d => d.RefreshDeleteFlag());
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
            finally
            {
               Cursor = Cursors.Arrow;
            }
         }
      }

      private void btnSave_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (!File.Exists(_savedListFile))
               File.Delete(_savedListFile);

            DataContractSerializer serializer = new DataContractSerializer(typeof(List<DuplicatedKTVs>));

            using (StreamWriter writer = new StreamWriter(_savedListFile))
            {
               serializer.WriteObject(writer.BaseStream, _duplicates);
            }

            MessageBox.Show(Properties.Resources.N_DuplicatedKTVListSaved, Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FailedToSaveDuplicates, ex.Message), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      private bool LoadSavedDuplicates()
      {
         try
         {
            if (!File.Exists(_savedListFile))
               throw new Exception(string.Format(Properties.Resources.P_FileNotFound, _savedListFile));

            DataContractSerializer serializer = new DataContractSerializer(typeof(List<DuplicatedKTVs>));

            using (StreamReader reader = new StreamReader(_savedListFile))
            {
               _duplicates = serializer.ReadObject(reader.BaseStream) as List<DuplicatedKTVs>;
            }

            if (_duplicates == null)
            {
               throw new Exception("No previously saved list found.");
            }

            return true;
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FailedToLoadSaveDuplicates, ex.Message), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }
      }
   }
}
