using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Net
{
   public enum UploadStatus { Pending, Uploading, Finished, Failed }

   public class UploadItem : INotifyPropertyChanged
   {
      public MyPerformance MyPerformance { get; set; }

      public string SongName
      {
         get
         {
            try
            {
               KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID == MyPerformance.KTVID);
               return ktv.SongName;
            }
            catch
            {
               return string.Empty;
            }
         }
      }

      public string OkerName
      {
         get
         {
            try
            {
               return MyPerformance.Oker.Name;
            }
            catch
            {
               return string.Empty;
            }
         }
      }

      public Guid OkerID
      {
         get
         {
            try
            {
               return MyPerformance.Oker.ID;
            }
            catch
            {
               return Guid.Empty;
            }
         }
      }

      public double PercentUploaded
      {
         get
         {
            return _percentUploaded;
         }
         set
         {
            _percentUploaded = value;
            OnPropertyChanged("PercentUploaded");
         }
      }private double _percentUploaded;

      public UploadStatus Status
      {
         get { return _status; }
         set
         {
            _status = value;
            OnPropertyChanged("Status");
         }
      }private UploadStatus _status;

      public string Message
      {
         get { return _message; }
         set
         {
            _message = value;
            OnPropertyChanged("Message");
         }
      }private string _message;

      public UploadItem(MyPerformance myPerf)
      {
         MyPerformance = myPerf;
         Status = UploadStatus.Pending;
         PercentUploaded = 0;
      }

      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      protected void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
            Dispatcher currentDispatcher = null;
            DispatcherObject dispatcherInvoker = handler.Target as DispatcherObject;

            if (dispatcherInvoker != null)
            {
               currentDispatcher = dispatcherInvoker.Dispatcher;

               if (currentDispatcher.Thread.ManagedThreadId != System.Threading.Thread.CurrentThread.ManagedThreadId)
               {
                  currentDispatcher.BeginInvoke(handler, this, new PropertyChangedEventArgs(name));
                  return;
               }
            }

            handler(this, new PropertyChangedEventArgs(name));
         }
      }

      #endregion
   }
}
