using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public interface IWorkItem: IAsyncResult
   {
      #region Methods

      //This method is called on the worker thread to execute the method
      bool WorkItemCallBack();

      #endregion

      #region Properties

      bool Completed
      {
         get;
         set;
      }

      Exception MethodException
      {
         get;
         set;
      }

      object Result
      {
         get;
      }

      Handles Handles
      {
         get;
      }

      #endregion
   }
}
