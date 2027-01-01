using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Collections;

namespace OkeOke.Common
{
   /// <summary>
   /// This class allows for WorkItems to be execute on a hosted thread
   /// </summary>
   public class WorkerThread : IDisposable
   {
      #region Declarations

      private string _name;
      private ApartmentState _appartment;
      private Thread _mainThread;                     // worker thread
      private int _syncPoint;                         // signals the workerthread is to be stopped
      private AutoResetEvent _itemAddedWaitHandle;

      private ReaderWriterLockSlim _queueLock;
      private Queue<IWorkItem> _workItemQueue;
      private EventHandler<EventArgs<IWorkItem>> _threadFaulted;

      private bool _active = true;

      #endregion

      #region Events

      public event EventHandler<EventArgs<IWorkItem>> Faulted
      {
         add
         {
            _threadFaulted += value.MakeWeak(eh => _threadFaulted -= eh);
         }
         remove
         {
            _threadFaulted = _threadFaulted.RemoveWeak(value);
         }
      }

      #endregion

      #region Constructor

      public WorkerThread(string name, ApartmentState appartmentState)
      {
         _name = name;
         _appartment = appartmentState;

         Initialize();
      }

      public WorkerThread(string name)
         : this(name, ApartmentState.STA)
      {
      }

      public WorkerThread()
         : this("Worker Thread")
      {
      }

      #endregion

      #region Private Methods

      private void Initialize()
      {
         _itemAddedWaitHandle = new AutoResetEvent(false);

         _queueLock = new ReaderWriterLockSlim();
         _workItemQueue = new Queue<IWorkItem>();

         _mainThread = new Thread(new ThreadStart(ThreadMainMethod));
         _mainThread.SetApartmentState(_appartment);
         _mainThread.Name = _name;
         _mainThread.IsBackground = true;
         _mainThread.Start();
      }

      private void ThreadMainMethod()
      {
         while (_syncPoint == 0)
         {
            while (isQueueEmpty() == false)
            {
               if (_syncPoint == 1)
               {
                  return;
               }

               IWorkItem workItem = GetNextWorkItem();

               // execute the workeritem
               if (!workItem.WorkItemCallBack())
                  OnFaulted(workItem);

            }

            // wait for a new item to be added to the workeritem queue
            _itemAddedWaitHandle.WaitOne();
         }
      }

      /// <summary>
      /// Determine if the queue is empty
      /// </summary>
      /// <returns>True is the queue is empty</returns>
      private bool isQueueEmpty()
      {
         _queueLock.EnterReadLock();

         try
         {
            if (_workItemQueue.Count > 0)
            {
               return false;
            }
            return true;
         }
         finally
         {
            _queueLock.ExitReadLock();
         }
      }

      // Get the next workitem from the queue
      private IWorkItem GetNextWorkItem()
      {
         if (isQueueEmpty())
         {
            return null;
         }

         _queueLock.EnterWriteLock();

         try
         {
            return (IWorkItem)_workItemQueue.Dequeue();
         }
         finally
         {
            _queueLock.ExitWriteLock();
         }
      }

      #endregion

      #region Public Methods

      // Add a work item to the queue
      public void QueueWorkItem(IWorkItem workItem)
      {
         if (!_active)
            return;

         _queueLock.EnterWriteLock();

         try
         {
            _workItemQueue.Enqueue(workItem);
         }
         finally
         {
            _queueLock.ExitWriteLock();
         }

         if (!_itemAddedWaitHandle.SafeWaitHandle.IsClosed)
            _itemAddedWaitHandle.Set();

      }

      public void Clear()
      {
         _queueLock.EnterWriteLock();

         try
         {
            _workItemQueue.Clear();
         }
         finally
         {
            _queueLock.ExitWriteLock();
         }
      }

      public void Stop()
      {
         _active = false;
         Clear();
      }

      public void Start()
      {
         _active = true;
      }

      #endregion

      #region Public Properties

      public int Count
      {
         get
         {
            return _workItemQueue.Count;
         }
      }

      public int ThreadId
      {
         get
         {
            return _mainThread.ManagedThreadId;
         }
      }

      #endregion

      #region Protected Internal

      protected internal void OnFaulted(IWorkItem item)
      {
         if (_threadFaulted != null)
         {
            _threadFaulted.BeginInvoke(this, new EventArgs<IWorkItem>(item), OnFaultedComplete, null);
         }
      }

      private void OnFaultedComplete(IAsyncResult result)
      {
         if (_threadFaulted != null)
            _threadFaulted.EndInvoke(result);
      }

      #endregion

      #region IDisposable Members

      public void Dispose()
      {
         if (_mainThread.IsAlive == false)
         {
            return;
         }

         _syncPoint = 1;

         if (!_itemAddedWaitHandle.SafeWaitHandle.IsClosed)
            _itemAddedWaitHandle.Set();

         //Wait for thread to end
         if (!_mainThread.Join(TimeSpan.FromSeconds(30)))
         {
            _mainThread.Abort();
         }

         if (_itemAddedWaitHandle != null)
         {
            _itemAddedWaitHandle.Close();
         }
      }

      #endregion
   }
}
