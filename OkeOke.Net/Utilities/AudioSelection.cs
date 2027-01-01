using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Net.Utilities
{
   public class AudioSelection : INotifyPropertyChanged
   {
      public bool IsPlayingOriginal
      {
         get { return _isPlayingOriginal; }
         set
         {
            if (_isPlayingOriginal != value)
            {
               _isPlayingOriginal = value;
               OnPropertyChanged("IsPlayingOriginal");
            }
         }
      }
      private bool _isPlayingOriginal;

      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      protected void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
            //dispatcher only works for wpf, not winform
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
