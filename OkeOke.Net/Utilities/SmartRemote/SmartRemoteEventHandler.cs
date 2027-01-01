using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Net
{
   class SmartRemoteEventHandler : ISmartRemoteEvents
   {
      public event EventHandler OnPlayListChanged;

      public event EventHandler OnPlayerStatusChanged;

      public void PlayListChanged()
      {
         if (OnPlayListChanged != null)
            OnPlayListChanged(this, null);
      }

      public void PlayerStatusChanged()
      {
         if (OnPlayerStatusChanged != null)
            OnPlayListChanged(this, null);
      }
   }
}
