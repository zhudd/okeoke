using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common.Data;
using System.IO;
using System.Windows.Threading;
using System.Threading;
using OkeOke.Net.Utilities;

namespace OkeOke.Net
{
   public class Uploader
   {
      public string FacebookAccessToken = null;

      public event EventHandler<NumberChangedArgs> ProcessedNumberChanged;

      public event EventHandler<NumberChangedArgs> TotalNumberChanged;

      public ObservableCollection<UploadItem> Items { get; set; }

      public UploadItem CurrentItem { get { return _currentItem; } }

      public int ProcessedNumber { get; private set; }

      public int TotalNumber { get; private set; }

      public bool IsAllProcessed
      {
         get { return ProcessedNumber == TotalNumber || _uploadWorker.IsBusy; }
      }

      public bool IsUploading
      {
         get
         {
            return _uploadWorker.IsBusy;
         }
      }

      private UploadItem _currentItem;

      private System.ComponentModel.BackgroundWorker _uploadWorker = new System.ComponentModel.BackgroundWorker();

      private List<UploadItem> _itemsShallowCopy;

      public Uploader()
      {
         Items = new ObservableCollection<UploadItem>();
         _currentItem = null;

         _uploadWorker.WorkerReportsProgress = true;
         _uploadWorker.WorkerSupportsCancellation = true;
         _uploadWorker.DoWork += new System.ComponentModel.DoWorkEventHandler(_uploadWorker_DoWork);
         _uploadWorker.ProgressChanged += new System.ComponentModel.ProgressChangedEventHandler(_uploadWorker_ProgressChanged);
         _uploadWorker.RunWorkerCompleted += new System.ComponentModel.RunWorkerCompletedEventHandler(_uploadWorker_RunWorkerCompleted);
        
      }

      public void Start()
      {
         _uploadWorker.RunWorkerAsync();
      }

      public void CancelUpload()
      {
         _uploadWorker.CancelAsync();
         int count = 0;
         while (_uploadWorker.IsBusy && count < 60)
         {
            Thread.Sleep(1000);
            count++;
         }
      }

      void _uploadWorker_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
      {
         UploadItem pendingItem = null;
         lock (Items)
         {
            pendingItem = Items.FirstOrDefault(item => item.Status == UploadStatus.Pending);
         }
         if (pendingItem != null)
         {
            _uploadWorker.RunWorkerAsync();
         }
      }

      void _uploadWorker_ProgressChanged(object sender, System.ComponentModel.ProgressChangedEventArgs e)
      {
         if (ProcessedNumberChanged != null)
         {
            ProcessedNumber++;
            ProcessedNumberChanged(this, new NumberChangedArgs() { NewNumber = ProcessedNumber });
         }
      }

      void _uploadWorker_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
      {
         lock (Items)
         {
            _itemsShallowCopy = new List<UploadItem>();
            _itemsShallowCopy.AddRange(from item in Items where item.Status == UploadStatus.Pending select item);
         }

         foreach (UploadItem item in _itemsShallowCopy)
         {
            if (_uploadWorker.CancellationPending)
               break;

            //upload
            Upload(item);
            _uploadWorker.ReportProgress(1);
         }
      }

      public void AddItems(List<MyPerformance> myperfs)
      {
         lock (Items)
         {
            myperfs.ForEach((m) => Items.Add(new UploadItem(m)));
            TotalNumber += myperfs.Count;
         }

         if (TotalNumberChanged != null)
            TotalNumberChanged(this, new NumberChangedArgs() { NewNumber = TotalNumber });
      }

      public void AddItem(MyPerformance myperf)
      {
         lock (Items)
         {
            Items.Add(new UploadItem(myperf));
            TotalNumber++;
         }

         if (TotalNumberChanged != null)
            TotalNumberChanged(this, new NumberChangedArgs() { NewNumber = TotalNumber });
      }

      private void Upload(UploadItem item)
      {
         try
         {
            _currentItem = item;

            _currentItem.Status = UploadStatus.Uploading;

            OkerIdentity identity;
            if (!OkerIdentityAccess.Identities.TryGetValue(_currentItem.OkerID, out identity))
            {
               throw new Exception("Account not logged in yet");
            }

            StreamingClient client = new StreamingClient("BasicHttpBinding_IStreaming");

            string file = item.MyPerformance.Path;
            if (!string.IsNullOrEmpty(item.MyPerformance.VideoPath))
            {
               file = item.MyPerformance.VideoPath;
            }

            StreamWithProgress stream = new StreamWithProgress(File.OpenRead(item.MyPerformance.Path));
            stream.ProgressChanged += new EventHandler<StreamWithProgress.ProgressChangedEventArgs>(stream_ProgressChanged);

            bool success;
            string stacktrace;
            ReasonCode reasonCode;

            string songName = null;
            Execute.OnUIThread(() =>
            {
               songName = MyPerformanceHelper.GetSongName(item.MyPerformance);
            });

            //return url if succeeded
            string errorMsg = client.UploadStream(StaticAccessor.SystemID, 
               item.MyPerformance.Oker.Email,
               string.Format("{0}{1}", songName, Path.GetExtension(_currentItem.MyPerformance.Path)), 
               identity.SaltedPassword, 
               stream, 
               out reasonCode, out stacktrace, out success);

            if (success)
            {
               string url = errorMsg;
               item.Status = UploadStatus.Finished;
               Execute.OnUIThread(() =>
               {
                  item.MyPerformance.Url = errorMsg;
                  item.MyPerformance.Uploaded = true;
                  StaticAccessor.SubmitMyDBChanges();
               });

               if (StaticAccessor.Configuration.AutoPostFacebookAfterSongUploaded &&
                  !string.IsNullOrEmpty(this.FacebookAccessToken))
               {
                  //post message
                  string error;
                  if (FacebookHelper.ShareUploadedSong(FacebookAccessToken, url, songName, out error))
                  {
                     item.Message = Properties.Resources.N_FacebookMessagePosted;
                  }
                  else
                  {
                     item.Message = error;
                  }
               }
            }
            else
            {
               item.Status = UploadStatus.Failed;
               item.Message = errorMsg ?? reasonCode.ToString();
            }

            stream.Close();
            client.Close();            
         }
         catch(Exception ex)
         {
            item.Status = UploadStatus.Failed;
            item.Message = ex.Message;
         }
         finally
         {
            _currentItem = null;
         }
      }

      void stream_ProgressChanged(object sender, StreamWithProgress.ProgressChangedEventArgs e)
      {
         try
         {
            double percent = 100 * Convert.ToDouble(e.BytesRead) / e.Length;
            if (percent - _currentItem.PercentUploaded > 1 || percent > 99.99)
               _currentItem.PercentUploaded = percent;
         }
         catch { }
      }
   }

   public class NumberChangedArgs : EventArgs
   {
      public int NewNumber { get; set; }
   }
}
