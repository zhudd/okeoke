using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Security.Permissions;
using System.ComponentModel;

namespace OkeOke.Common
{
   /// <summary>
   /// This class is a generic implementation of ISynchronizeInvoke
   /// </summary>
   [SecurityPermission(SecurityAction.Demand, ControlThread = true)]
   public class Synchronizer : ISynchronizeInvoke, IDisposable
   {
      #region Declarations

      private bool _raiseErrors = false;
      internal WorkerThread _workerThread;
      private Func<bool> _validation = delegate() { return true; };

      #endregion

      #region Constructor

      /// <summary>
      /// Constructor
      /// </summary>
      public Synchronizer()
      {
         _workerThread = new WorkerThread("Worker Thread");
      }

      /// <summary>
      /// Constructor
      /// </summary>
      /// <param name="Initialize">Initializing Handler</param>
      public Synchronizer(Action Initialize)
      {
         _workerThread = new WorkerThread("Worker Thread");

         // Add initializing call to the queue and wait for the call to return
         WorkAction result = new WorkAction(Initialize);
         _workerThread.QueueWorkItem(result);

      }

      /// <summary>
      /// Constructor
      /// </summary>
      /// <param name="Initialize">Initializing Handler</param>
      public Synchronizer(Action Initialize, Func<bool> Validation)
      {
         _validation = Validation;
         _workerThread = new WorkerThread("Worker Thread");

         // Add initializing call to the queue and wait for the call to return
         WorkAction result = new WorkAction(Initialize);
         _workerThread.QueueWorkItem(result);
      }


      #endregion

      #region Public Properties

      public string Name
      {
         get;
         set;
      }

      /// <summary>
      /// Is the caller on the same thread as the worker
      /// </summary>
      public bool InvokeRequired
      {
         get
         {
            return (Thread.CurrentThread.ManagedThreadId == _workerThread.ThreadId);
         }
      }

      /// <summary>
      /// Boolean which determines whether errors are raised as exceptions
      /// </summary>
      public bool RaiseErrors
      {
         get { return _raiseErrors; }
         set { _raiseErrors = value; }
      }

      #endregion

      #region Public Methods

      #region Begin Invoke

      public IAsyncResult BeginInvoke(Action method)
      {
         WorkAction result = new WorkAction(method);
         _workerThread.QueueWorkItem(result);
         return result;
      }

      public IAsyncResult BeginInvoke<T1>(Action<T1> method, T1 arg1)
      {
         WorkAction<T1> result = new WorkAction<T1>(method, arg1);
         _workerThread.QueueWorkItem(result);
         return result;
      }

      public IAsyncResult BeginInvoke<T1, T2>(Action<T1, T2> method, T1 arg1, T2 arg2)
      {
         WorkAction<T1, T2> result = new WorkAction<T1, T2>(method, arg1, arg2);
         _workerThread.QueueWorkItem(result);
         return result;
      }

      /// <summary>
      /// This method invokes a method of the worker thread asynchronusly
      /// </summary>
      /// <param name="method">The method to call</param>
      /// <param name="args">Argument to the method to call</param>
      /// <returns>An async status object for this call</returns>
      public IAsyncResult BeginInvoke(Delegate method, params object[] args)
      {
         WorkItem result = new WorkItem(method, args);
         _workerThread.QueueWorkItem(result);
         return result;
      }

      public IAsyncResult BeginInvoke(IWorkItem workItem)
      {
         _workerThread.QueueWorkItem(workItem);
         return workItem;
      }

      #endregion

      #region EndInvoke

      public object EndInvoke(IAsyncResult result)
      {
         if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60), true))
         {
            if (_raiseErrors)
            {
               throw new TimeoutException("Synchonizer timed out waiting for methods to return");
            }

            return null;
         }

         IWorkItem workItem = result as IWorkItem;

         if (_raiseErrors)
         {
            if (workItem.MethodException != null)
               throw workItem.MethodException;
         }

         return workItem.Result;
      }

      /// <summary>
      /// This method waits for an asynchronous call to complete
      /// </summary>
      /// <param name="result">The async status object for a method</param>
      /// <returns>The result of the async call</returns>
      public object EndInvoke(WorkItem result)
      {
         if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60), true))
         {
            if (_raiseErrors)
            {
               throw new TimeoutException("Synchonizer timed out waiting for methods to return");
            }

            return null;
         }

         WorkItem workItem = result as WorkItem;

         if (_raiseErrors)
         {
            if (workItem.MethodException != null)
               throw workItem.MethodException;
         }

         return workItem.Result;
      }

      public void EndInvokeAction(IAsyncResult result)
      {
         IWorkItem workItem = null;

         if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60), true))
         {
            if (_raiseErrors)
            {
               throw new TimeoutException("Synchonizer timed out waiting for methods to return");
            }
         }
         else
         {
            workItem = result as IWorkItem;
         }

         if (_raiseErrors)
         {
            if (workItem.MethodException != null)
               throw workItem.MethodException;
         }

      }

      public bool EndInvokeWorkItem(IWorkItem result)
      {
         if (!result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60), true))
         {
            if (_raiseErrors)
            {
               throw new TimeoutException("Synchonizer timed out waiting for methods to return");
            }

            return false;
         }

         if (result.MethodException != null)
         {
            if (_raiseErrors)
            {
               throw result.MethodException;
            }

            return false;
         }

         return true;
      }

      #endregion

      #region  Invoke

      public void Invoke(Action method)
      {
         IAsyncResult asyncResult = BeginInvoke(method);
         EndInvokeAction(asyncResult);
      }

      /// <summary>
      /// This method invokes a method on the worker thread
      /// </summary>
      /// <param name="method">The method to invoke</param>
      /// <param name="args">Parameters for the call</param>
      /// <returns>The results of the method call</returns>
      public object Invoke(Delegate method, params object[] args)
      {
         return Invoke(true, method, args);
      }

      /// <summary>
      /// This method invokes a method on the worker thread
      /// </summary>
      /// <param name="method">The method to invoke</param>
      /// <param name="args">Parameters for the call</param>
      /// <returns>The results of the method call</returns>
      public object Invoke(bool validate, Delegate method, params object[] args)
      {
         if (validate)
         {
            if (_validation())
            {
               IAsyncResult asyncResult = BeginInvoke(method, args);
               return EndInvoke(asyncResult);
            }
            else
               return null;
         }
         else
         {
            IAsyncResult asyncResult = BeginInvoke(method, args);
            return EndInvoke(asyncResult);
         }
      }

      /// <summary>
      /// This method invokes a method on the worker thread
      /// </summary>
      /// <param name="method">The method to invoke</param>
      /// <param name="args">Parameters for the call</param>
      /// <returns>The results of the method call</returns>
      public T Invoke<T>(bool validate, Delegate method, params object[] args)
      {
         if (validate)
         {
            if (_validation())
            {
               IAsyncResult asyncResult = BeginInvoke(method, args);
               return Convert<T>(EndInvoke(asyncResult));
            }
            else
               return default(T);
         }
         else
         {
            IAsyncResult asyncResult = BeginInvoke(method, args);
            return Convert<T>(EndInvoke(asyncResult));
         }
      }

      public bool TryInvoke<T>(out T result, Delegate method, params object[] args)
      {
         return TryInvoke<T>(true, out result, method, args);
      }

      public bool TryInvoke<T>(bool validate, out T result, Delegate method, params object[] args)
      {
         if (validate)
         {
            if (_validation())
            {
               IAsyncResult asyncResult = BeginInvoke(method, args);
               return TryConvert<T>(EndInvoke(asyncResult), out result);
            }
            else
            {
               result = default(T);
               return false;
            }
         }
         else
         {
            IAsyncResult asyncResult = BeginInvoke(method, args);
            return TryConvert<T>(EndInvoke(asyncResult), out result);
         }
      }

      public bool TryInvoke(IWorkItem workItem)
      {
         if (_validation())
         {
            BeginInvoke(workItem);
            return EndInvokeWorkItem(workItem);
         }
         return false;
      }

      #endregion

      private T Convert<T>(object objectType)
      {
         if (objectType is T)
         {
            return (T)objectType;
         }
         else
            return default(T);
      }

      private bool TryConvert<T>(object objectType, out T result)
      {
         if (objectType is T)
         {
            result = (T)objectType;
            return true;
         }
         else
         {
            result = default(T);
            return false;
         }
      }

      #endregion

      #region IDisposable Members

      /// <summary>
      /// This method disposes of the worker thread
      /// </summary>
      public void Dispose()
      {
         _workerThread.Dispose();
      }

      #endregion
   }
}
