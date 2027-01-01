using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;

namespace OkeOke.Common
{
   public class WeakEventHandler<TTarget, TEventArgs> : IWeakEventHandler<TEventArgs>
      where TTarget : class
      where TEventArgs : EventArgs
   {
      #region Declarations

      private WeakReference _TargetRef;
      private OpenEventHandler _OpenHandler;
      private EventHandler<TEventArgs> _Handler;
      private UnregisterCallback<TEventArgs> _Unregister;

      #endregion

      #region Delegates

      private delegate void OpenEventHandler(TTarget @this, object sender, TEventArgs e);

      #endregion

      #region Constructor

      public WeakEventHandler(EventHandler<TEventArgs> eventHandler, UnregisterCallback<TEventArgs> unregister)
      {
         _TargetRef = new WeakReference(eventHandler.Target);
         
         _OpenHandler = (OpenEventHandler)Delegate.CreateDelegate(
            typeof(OpenEventHandler),
            null, 
            eventHandler.Method);
         
         _Handler = Invoke;
         _Unregister = unregister;
      }

      #endregion

      #region Public Methods

      public void Invoke(object sender, TEventArgs e)
      {
         TTarget target = (TTarget)_TargetRef.Target;

         if (target != null)
            _OpenHandler.Invoke(target, sender, e);

         else if (_Unregister != null)
         {
            _Unregister(_Handler);
            _Unregister = null;
         }
      }

      public EventHandler<TEventArgs> Handler
      {
         get { return _Handler; }
      }

      public WeakReference Reference
      {
         get { return _TargetRef; }
      }

      public static implicit operator EventHandler<TEventArgs>(WeakEventHandler<TTarget, TEventArgs> weh)
      {
         return weh._Handler;
      }

      #endregion
   }
}
