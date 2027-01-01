using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public interface IWeakEventHandler<TEventArgs>
    where TEventArgs : EventArgs
   {
      EventHandler<TEventArgs> Handler { get; }
      WeakReference Reference { get; }
   }
}
