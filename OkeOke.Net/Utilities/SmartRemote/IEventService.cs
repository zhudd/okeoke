using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace OkeOke.Net
{
   [ServiceContract(SessionMode = SessionMode.Required,
    CallbackContract = typeof(ISmartRemoteEvents))]
   public interface IEventService
   {

      #region events
      /// <summary>
      /// subscribe events from server
      /// </summary>
      [OperationContract]
      void SubscribeEvents();

      /// <summary>
      /// unsubscribe events from server
      /// </summary>
      [OperationContract]
      void UnsubscribeEvents();
      #endregion
   }
}
