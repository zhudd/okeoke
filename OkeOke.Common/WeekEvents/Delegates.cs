using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public delegate void UnregisterCallback<T>(EventHandler<T> eventHandler)
    where T : EventArgs;

}
