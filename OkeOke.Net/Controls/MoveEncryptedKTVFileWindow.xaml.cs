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
using OkeOke.ZMPlayer;
using OkeOke.Common;
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for MoveEncryptedKTVFileWindow.xaml
   /// </summary>
   public partial class MoveEncryptedKTVFileWindow : Window
   {
      List<KTV> _encryptedKTVs;

      BackgroundWorker _workerMove;

      BackgroundWorker _workerScanDB;

      int _ktvRecordsDeleted = 0;
      int _filesMoved = 0;

      string _fileFolder;
      bool _keepPath = false;

      ScrollViewer scroll;

      public MoveEncryptedKTVFileWindow()
      {
         InitializeComponent();
         
         _workerMove = new BackgroundWorker();
         _workerMove.WorkerSupportsCancellation = true;
         _workerMove.WorkerReportsProgress = true;
         _workerMove.DoWork += new DoWorkEventHandler(_workerMove_DoWork);
         _workerMove.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_workerMove_RunWorkerCompleted);
         _workerMove.ProgressChanged += new ProgressChangedEventHandler(_workerMove_ProgressChanged);

         _workerScanDB = new BackgroundWorker();
         _workerScanDB.WorkerSupportsCancellation = true;
         _workerScanDB.WorkerReportsProgress = true;
         _workerScanDB.DoWork += new DoWorkEventHandler(_workerScanDB_DoWork);
         _workerScanDB.ProgressChanged += new ProgressChangedEventHandler(_workerScanDB_ProgressChanged);
         _workerScanDB.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_workerScanDB_RunWorkerCompleted);
      }

      void _workerScanDB_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         Execute.OnUIThread(new Action(() =>
            {
               //StaticAccessor.SubmitMyDBChanges();

               progress.Maximum = _encryptedKTVs.Count;
               progress.Value = 0;

               //kick of _workerMove
               if (!e.Cancelled)
               {
                  _workerMove.RunWorkerAsync();
               }
            }));
      }

      void _workerScanDB_DoWork(object sender, DoWorkEventArgs e)
      {
         try
         {
            List<KTV> allKTVs = null;
            _encryptedKTVs = new List<KTV>();

            try
            {
               Execute.OnUIThread(() =>
                  {
                     allKTVs = StaticAccessor.OkeDBAccessor.Database.KTV.ToList();
                  });
               bool moveFile = false;
               foreach (KTV ktv in allKTVs)
               {
                  moveFile = false;
                  if (!MediaFileIdentifier.ValidateLID(ktv.ID.Value))
                  {
                     MediaInfo info = new MediaInfo();
                     info.Path = ktv.Path;
                     if (MediaFileHelper.GetVideoInfo(ref info))
                     {
                        moveFile = info.CanPlay();
                     }
                  }
                  else
                  {
                     moveFile = ktv.CanPlay();
                  }
                  if (moveFile)
                  {
                     _encryptedKTVs.Add(ktv);
                     _workerScanDB.ReportProgress(1, ktv.Path);
                  }

                  _workerScanDB.ReportProgress(1);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

         }
         catch { }
      }

      void _workerScanDB_ProgressChanged(object sender, ProgressChangedEventArgs e)
      {
         progress.Value += 1;

         if (e.UserState != null)
         {
            Execute.OnUIThreadAsync(() =>
               {
                  //message.AppendText(string.Format(Properties.Resources.P_FoundInvalidKTV, e.UserState) + Environment.NewLine);
                  ShowMessage(string.Format(Properties.Resources.P_FoundInvalidKTV, e.UserState));
               });
         }
      }

      void _workerMove_ProgressChanged(object sender, ProgressChangedEventArgs e)
      {
         progress.Value += 1;

         if (e.UserState != null)
         {
            Execute.OnUIThreadAsync(() =>
               {
                  if (e.UserState is Exception)
                  {
                     //message.AppendText(string.Format("Exception: {0}", (e.UserState as Exception).Message) + Environment.NewLine);
                     ShowMessage(string.Format("Exception: {0}", (e.UserState as Exception).Message));
                  }
                  else
                  {
                     //message.AppendText(string.Format(Properties.Resources.P_MoveInvalidKTV, e.UserState) + Environment.NewLine);
                     ShowMessage(string.Format(Properties.Resources.P_MoveInvalidKTV, e.UserState));
                  }
                  //message.CaretPosition = ; 
               });
         }
      }

      void _workerMove_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         if (e.Cancelled)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_MoveInvalidKTVCancelled, _ktvRecordsDeleted, _filesMoved),
               Properties.Resources.N_Cancel, MessageBoxButton.OK, MessageBoxImage.Information);
         }
         else if (e.Result != null && e.Result is Exception)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_MoveInvalidKTVFailed, (e.Result as Exception).Message), 
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         else
         {
            MessageBox.Show(string.Format(Properties.Resources.P_MoveInvalidKTVFinished, _ktvRecordsDeleted, _filesMoved),
               Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
         }

         btnCancel.Visibility = System.Windows.Visibility.Collapsed;
         btnStart.Visibility = System.Windows.Visibility.Collapsed;
         btnClose.Visibility = System.Windows.Visibility.Visible;
      }

      void _workerMove_DoWork(object sender, DoWorkEventArgs e)
      {
         List<KTV> ktvsDeletePending = new List<KTV>();
         try
         {
            //delete ktv record
            List<KTV> ktvsToBeDeleted = _encryptedKTVs;
            //List<string> filesToBeDeleted = (from k in _encryptedKTVs
            //                                 select System.IO.Path.GetFullPath(k.Path)).Distinct().ToList();

            foreach (KTV ktv in ktvsToBeDeleted)
            {
               if (_workerMove.CancellationPending)
               {
                  e.Cancel = true;
                  return;
               }

               try
               {
                  //move file
                  string file = System.IO.Path.GetFullPath(ktv.Path);
                  if (System.IO.File.Exists(file))
                  {
                     string relativeFilePath;
                     if (_keepPath)
                     {
                        relativeFilePath = System.IO.Path.GetFullPath(file).Substring(3);
                     }
                     else
                        relativeFilePath = System.IO.Path.GetFileName(file);
                     string targetPath = System.IO.Path.Combine(_fileFolder, relativeFilePath);
                     string path = System.IO.Path.GetDirectoryName(targetPath);
                     if (!Directory.Exists(path))
                        Directory.CreateDirectory(path);
                     File.Move(file, targetPath);

                     //move ksc file
                     string kscFile = file.Substring(0, file.Length - System.IO.Path.GetExtension(file).Length) + ".ksc";
                     if (System.IO.File.Exists(kscFile))
                     {
                        if (_keepPath)
                        {
                           relativeFilePath = System.IO.Path.GetFullPath(kscFile).Substring(3);
                        }
                        else
                           relativeFilePath = System.IO.Path.GetFileName(kscFile);
                        targetPath = System.IO.Path.Combine(_fileFolder, relativeFilePath);
                        File.Move(kscFile, targetPath);
                     }

                     _filesMoved++;
                  }

                  _ktvRecordsDeleted++;
                  ktvsDeletePending.Add(ktv);

                  _workerMove.ReportProgress(1, string.Format("{0}: {1}", ktv.SongName, ktv.Path));
               }
               catch (Exception ex1)
               {
                  _workerMove.ReportProgress(1, ex1);
               }
            }
         }
         catch (Exception ex)
         {
            e.Result = ex;
            LocalLog.WriteMessage(ex);
         }
         finally
         {
            if (ktvsDeletePending.Count > 0)
            {
               Execute.OnUIThread(() =>
                  {
                     StaticAccessor.OkeDBAccessor.Database.KTV.DeleteAllOnSubmit(ktvsDeletePending);
                     StaticAccessor.SubmitMyDBChanges();
                     StaticAccessor.OkeDBAccessor.TriggerKTVAddedRemovedEvent();
                  });
            }
         }
      }

      private void ButtonCancel_Click(object sender, RoutedEventArgs e)
      {
         if (_workerMove.IsBusy)
         {
            _workerMove.CancelAsync();
         }
         else if (_workerScanDB.IsBusy)
         {
            _workerScanDB.CancelAsync();
         }             
         this.Close(); 
      }

      private void btnFolder_Click(object sender, RoutedEventArgs e)
      {
         System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog();

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            txtFolder.Text = dlg.SelectedPath;
         }
      }

      private void ButtonStart_Click(object sender, RoutedEventArgs e)
      {
         if (string.IsNullOrEmpty(txtFolder.Text))
         {
            MessageBox.Show(Properties.Resources.E_FolderCannotBeEmpty, Properties.Resources.N_Error, 
               MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         _fileFolder = txtFolder.Text;
         _keepPath = cbxKeepPath.IsChecked.GetValueOrDefault(true);

         try
         {
            if (!System.IO.Directory.Exists(_fileFolder))
            {
               System.IO.Directory.CreateDirectory(_fileFolder);
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message, Properties.Resources.N_Error,
               MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         txtFolder.IsEnabled = false;
         btnFolder.IsEnabled = false;
         btnCancel.Visibility = System.Windows.Visibility.Visible;
         btnStart.IsEnabled = false;
         cbxKeepPath.IsEnabled = false;

         progress.Minimum = 0;
         progress.Maximum = StaticAccessor.OkeDBAccessor.Database.KTV.Count();
         progress.Value = 0;

         try
         {
            scroll = (VisualTreeHelper.GetChild(message, 0) as Grid).Children[1] as ScrollViewer;
         }
         catch 
         {
            try
            {
               scroll = (VisualTreeHelper.GetChild(message, 0) as Border).Child as ScrollViewer;
            }
            catch { }
         }

         _workerScanDB.RunWorkerAsync();
      }

      private void ButtonClose_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void ShowMessage(string text)
      {
         //Dispatcher.BeginInvoke(new Action(() =>
         //{
            message.Items.Add(text);

            if (message.SelectedItem == null)
            {
               
               if (scroll != null)
                  scroll.ScrollToBottom();
            }
         //}));
      }

      private void Copy_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StringBuilder log = new StringBuilder();
            foreach (string txt in message.SelectedItems)
            {
               log.AppendLine(txt);
            }
            Clipboard.SetText(log.ToString());
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
   }
}
