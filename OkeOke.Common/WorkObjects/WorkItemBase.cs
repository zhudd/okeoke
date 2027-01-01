using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace OkeOke.Common
{
   public abstract class WorkItemBase: IWorkItem
   {
      #region Declarations

      private bool _completed;
      private Handles _handles;
      protected ManualResetEvent _eventWaitHandle;
      protected Exception _exception;
      public delegate void CallBackExceptionHandler(Exception ex);

      #endregion

      #region Constructor

      public WorkItemBase()
      {
         _eventWaitHandle = new ManualResetEvent(false);
         
         _handles = new Handles();
         _handles.Add(_eventWaitHandle);

         _completed = false;
         _exception = null;
      }

      #endregion

      #region IAsyncResult Properties

      public object AsyncState
      {
         get
         {
            return null;
         }
      }

      public WaitHandle AsyncWaitHandle
      {
         get
         {
            return _eventWaitHandle;
         }
      }

      public bool CompletedSynchronously
      {
         get
         {
            return false;
         }
      }

      public bool IsCompleted
      {
         get
         {
            return _completed;
         }
      }

      #endregion

      #region Internal Methods

      //This method is called on the worker thread to execute the method
      public virtual bool WorkItemCallBack()
      {
         return WorkItemCallBack(null);
      }

      public virtual bool WorkItemCallBack(CallBackExceptionHandler exceptionHandler)
      {
         try
         {
            CallBack();
            return true;
         }
         catch (Exception exMethodException)
         {
            _exception = exMethodException;

            if (exceptionHandler != null)
               exceptionHandler(exMethodException);

            return false;
         }
         finally
         {
            //Method is done. Signal the world
            _eventWaitHandle.Set();
            Completed = true;
         }
      }

      public abstract void CallBack();

      #endregion

      #region Public Properties

      public Handles Handles
      {
         get
         {
            return _handles;
         }
      }

      #endregion

      #region Internal Properties

      public bool Completed
      {
         get
         {
            lock (this)
            {
               return _completed;
            }
         }
         set
         {
            lock (this)
            {
               _completed = value;
            }
         }
      }

      public Exception MethodException
      {
         get { return _exception; }
         set { _exception = value; }
      }

      public virtual object Result
      {
         get { return null; }
      }

      #endregion
   }
}
