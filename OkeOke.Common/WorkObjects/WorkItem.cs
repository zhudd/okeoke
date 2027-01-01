using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace OkeOke.Common
{
   /// <summary>
   /// The workitem class is a generic wrapper for a method.
   /// </summary>
   public class WorkItem: WorkItemBase
   {
      #region Declarations

      private object[] _args;
      private Delegate _methodDelegate;
      private object _methodReturnedValue;

      #endregion

      #region Constructor

      public WorkItem() { }

      public WorkItem(Delegate method, params object[] args)
      {
         _methodDelegate = method;
         _args = args;
      }

      #endregion

      #region Internal Methods

      //This method is called on the worker thread to execute the method
      public override void CallBack()
      {
         _methodReturnedValue = _methodDelegate.DynamicInvoke(_args);
      }

      #endregion

      #region Public Properties

      public override object Result
      {
         get
         {
            object returnedValue;

            lock (this)
            {
               returnedValue = _methodReturnedValue;
            }

            return returnedValue;
         }
      }

      #endregion
   }
}
