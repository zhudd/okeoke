using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.ComponentModel;

namespace OkeOke.Common
{
   public static class WeakEventHanderBuilder
   {
      public static EventHandler<TEventArgs> MakeWeak<TEventArgs>(EventHandler<TEventArgs> eventHandler, UnregisterCallback<TEventArgs> unregister)
        where TEventArgs : EventArgs
      {
         if (eventHandler == null)
            throw new ArgumentNullException("eventHandler");

         if (eventHandler.Method.IsStatic || eventHandler.Target == null)
            return eventHandler;

         Type wehType = typeof(WeakEventHandler<,>).MakeGenericType(eventHandler.Method.DeclaringType, typeof(TEventArgs));
         
         ConstructorInfo wehConstructor = wehType.GetConstructor(
            new Type[] { 
               typeof(EventHandler<TEventArgs>), 
               typeof(UnregisterCallback<TEventArgs>) 
            });

         IWeakEventHandler<TEventArgs> weh = (IWeakEventHandler<TEventArgs>)wehConstructor.Invoke(
           new object[] 
           { 
              eventHandler, unregister 
           });

         return weh.Handler;
      }

   }
}
