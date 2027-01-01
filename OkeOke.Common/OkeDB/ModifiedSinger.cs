using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Windows.Threading;
using System.Runtime.Serialization;

namespace OkeOke.Common
{
   [DataContract]
   public class ModifiedSinger : INotifyPropertyChanged 
   {
      public bool Accepted
      {
         get { return _accepted; }
         set
         {
            _accepted = value;
            OnPropertyChanged("Accepted");
         }
      }
      private bool _accepted = true;

      [DataMember]
      public Singer NewItem { get; set; }

      [DataMember]
      public Singer OldItem { get; set; }

      [DataMember]
      public Guid Source { get; set; }

      public ModifiedSinger Self { get { return this; } }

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
