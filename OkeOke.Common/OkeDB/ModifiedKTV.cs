using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Common
{
   public class ModifiedKTV : INotifyPropertyChanged 
   {
      public bool Accepted 
      { 
         get { return _accepted;  }
         set
         {
            _accepted = value;
            OnPropertyChanged("Accepted");
         }
      }
      private bool _accepted = true;

      public KTV NewItem { get; set; }

      public KTV OldItem { get; set; }

      public Guid Source { get; set; }

      public ModifiedKTV Self { get { return this; } }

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
