using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace OkeOke.Common
{
   /// <summary>
   /// Helper class for handling collections of handles
   /// </summary>
   public class Handles
   {
      #region Declarations

      private List<WaitHandle> _handles;
      private List<WaitHandle> _handleQueue;
      private bool _inWait = false;
      private object _syncLock;

      #endregion

      #region Constructors

      public Handles()
      {
         _handles = new List<WaitHandle>();
         _handleQueue = new List<WaitHandle>();
         _syncLock = new object();
      }

      #endregion

      #region Public Methods

      public void Add(WaitHandle handle)
      {
         lock (_syncLock)
         {
            if (_inWait)
            {
               _handleQueue.Add(handle);
            }
            else
            {
               _handles.Add(handle);
            }
         }
      }

      public void RemoveAt(int index)
      {
         _handles.RemoveAt(index);
      }

      public int WaitAny(TimeSpan timeout)
      {
         if (_handles.Count == 0)
            return 0;

         if (_handles.Count > 64)
         {
            List<WaitHandle> handles = _handles.GetRange(0, 64);

#if SILVERLIGHT
            return WaitHandle.WaitAny(handles.ToArray(), timeout);
#else
            return WaitHandle.WaitAny(handles.ToArray(), timeout, false);
#endif
         }
         else
         {

#if SILVERLIGHT
            return WaitHandle.WaitAny(_handles.ToArray(), timeout);
#else
            return WaitHandle.WaitAny(_handles.ToArray(), timeout, false);
#endif

         }
      }

      public bool WaitAll(TimeSpan timeout)
      {
         _inWait = true;

         try
         {
            while (true)
            {
               DateTime dt = DateTime.Now;

               if (!WaitAllInternal(timeout))
                  return false;

               if (_handleQueue.Count > 0)
               {
                  _handles.AddRange(_handleQueue);
                  _handleQueue.Clear();
               }
               else
                  return true;
               
                timeout = timeout.Subtract(DateTime.Now.Subtract(dt));
            }
         }
         finally
         {
            _inWait = false;
         }
      }

      private bool WaitAllInternal(TimeSpan timeout)
      {
         List<WaitHandle> waitHandles;

         lock (_syncLock)
         {
            if (_handles.Count == 0)
               return true;

             waitHandles = new List<WaitHandle>(_handles);
         }

         return WaitOnList(waitHandles, timeout);
      }

      private bool WaitOnList(List<WaitHandle> waitHandles, TimeSpan timeout)
      {
         if (waitHandles.Count > 64)
         {
            while (waitHandles.Count > 0)
            {
               int count = 64;

               if (waitHandles.Count < 64)
                  count = waitHandles.Count;

               List<WaitHandle> localHandles = waitHandles.GetRange(0, count);

               DateTime dt = DateTime.Now;

#if SILVERLIGHT
               if (!WaitHandle.WaitAll(localHandles.ToArray(), timeout))
                  return false;
#else
               if (!WaitHandle.WaitAll(localHandles.ToArray(), timeout, false))
                  return false;
#endif
               waitHandles.RemoveRange(0, count);

               timeout = timeout.Subtract(DateTime.Now.Subtract(dt));

            }

            return true;
         }
         else
         {

#if SILVERLIGHT
            return WaitHandle.WaitAll(waitHandles.ToArray(), timeout);
#else
            return WaitHandle.WaitAll(_handles.ToArray(), timeout, false);
#endif
         }
      }

      public void Clear()
      {
         _handles.Clear();
      }

      #endregion

   }
}
