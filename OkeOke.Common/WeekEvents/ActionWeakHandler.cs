using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Reflection;
using System.Linq.Expressions;

namespace OkeOke.Common
{
   public delegate void WeakActionUnregisterCallback<T>(Action<T> eventHandler);
   public delegate void WeakActionUnregisterCallback(Action eventHandler);

   public interface IWeakActionHandler<T>
   {
      Action<T> Handler { get; }
      WeakReference Reference { get; }
   }

   public interface IWeakActionHandler
   {
      Action Handler { get; }
      WeakReference Reference { get; }
   }

   public class WeakActionHandler<TTarget, T> : IWeakActionHandler<T>
      where TTarget : class
   {
      private delegate void OpenEventHandler(TTarget @this, T e);

      private WeakReference _TargetRef;
      private OpenEventHandler _OpenHandler;
      private Action<T> _Handler;
      private WeakActionUnregisterCallback<T> _Unregister;

      public WeakActionHandler(Action<T> action, WeakActionUnregisterCallback<T> unregister)
      {
         _TargetRef = new WeakReference(action.Target);

         try
         {
            _OpenHandler = (OpenEventHandler)Delegate.CreateDelegate(
            typeof(OpenEventHandler),
            null,
            action.Method);
         }
         catch { }

         _Handler = Invoke;
         _Unregister = unregister;
      }

      public void Invoke(T e)
      {
         TTarget target = (TTarget)_TargetRef.Target;

         if (target != null)
            _OpenHandler.Invoke(target, e);

         else if (_Unregister != null)
         {
            _Unregister(_Handler);
            _Unregister = null;
         }
      }

      public Action<T> Handler
      {
         get { return _Handler; }
      }

      public WeakReference Reference
      {
         get { return _TargetRef; }
      }

      public static implicit operator Action<T>(WeakActionHandler<TTarget, T> weh)
      {
         return weh._Handler;
      }
   }

   public class WeakActionHandler<TTarget> : IWeakActionHandler
   where TTarget : class
   {
      private delegate void OpenEventHandler(TTarget @this);

      private WeakReference _TargetRef;
      private OpenEventHandler _OpenHandler;
      private Action _Handler;
      private WeakActionUnregisterCallback _Unregister;

      public WeakActionHandler(Action action, WeakActionUnregisterCallback unregister)
      {
         _TargetRef = new WeakReference(action.Target);

         try
         {
            _OpenHandler = (OpenEventHandler)Delegate.CreateDelegate(
            typeof(OpenEventHandler),
            null,
            action.Method);
         }
         catch { }

         _Handler = Invoke;
         _Unregister = unregister;
      }

      public void Invoke()
      {
         TTarget target = (TTarget)_TargetRef.Target;

         if (target != null)
            _OpenHandler.Invoke(target);

         else if (_Unregister != null)
         {
            _Unregister(_Handler);
            _Unregister = null;
         }
      }

      public Action Handler
      {
         get { return _Handler; }
      }

      public WeakReference Reference
      {
         get { return _TargetRef; }
      }

      public static implicit operator Action(WeakActionHandler<TTarget> weh)
      {
         return weh._Handler;
      }
   }


   public static class WeakActionBuilder
   {
      public static Action<T> MakeWeak<T>(this Action<T> action, WeakActionUnregisterCallback<T> unregister)
      {
         if (action == null)
            throw new ArgumentNullException("action");

         if (action.Method.IsStatic || action.Target == null)
            return action;

         Type wehType = typeof(WeakActionHandler<,>).MakeGenericType(action.Method.DeclaringType, typeof(T));

         ConstructorInfo wehConstructor = wehType.GetConstructor(
            new Type[] { 
               typeof(Action<T>), 
               typeof(WeakActionUnregisterCallback<T>) 
            });

         IWeakActionHandler<T> weh = (IWeakActionHandler<T>)wehConstructor.Invoke(
           new object[] 
           { 
              action, unregister 
           });

         return weh.Handler;
      }

      public static Action MakeWeak(this Action action, WeakActionUnregisterCallback unregister)
      {
         if (action == null)
            throw new ArgumentNullException("action");

         if (action.Method.IsStatic || action.Target == null)
            return action;

         Type wehType = typeof(WeakActionHandler<>).MakeGenericType(action.Method.DeclaringType);

         ConstructorInfo wehConstructor = wehType.GetConstructor(
            new Type[] { 
               typeof(Action), 
               typeof(WeakActionUnregisterCallback) 
            });

         IWeakActionHandler weh = (IWeakActionHandler)wehConstructor.Invoke(
           new object[] 
           { 
              action, unregister 
           });

         return weh.Handler;
      }

     
   }
}