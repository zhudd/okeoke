using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace OkeOke.Net
{
   /// <summary>
   /// Call back contract for SmartRemote
   /// </summary>
   public interface ISmartRemoteEvents
   {
      [OperationContract(IsOneWay = true)]
      void PlayListChanged();

      /// <summary>
      /// status change of player, e.g., stopped, paused, started, muted, etc
      /// </summary>
      [OperationContract(IsOneWay = true)]
      void PlayerStatusChanged();
   }
}
