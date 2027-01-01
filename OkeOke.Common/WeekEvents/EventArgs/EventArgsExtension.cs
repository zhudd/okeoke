using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;

namespace OkeOke.Common
{
   public static class EventArgsExtension
   {
      #region Event Args

      public static EventHandler<EventArgs> MakeWeak(this EventHandler<EventArgs> source, UnregisterCallback<EventArgs> unregister)
      {
         return WeakEventHanderBuilder.MakeWeak<EventArgs>(source, unregister);
      }

      public static EventHandler<EventArgs> RemoveWeak(this EventHandler<EventArgs> source, EventHandler<EventArgs> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();
         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            source -= sourceDelegate as EventHandler<EventArgs>;
         }

         return source;
      }

      public static EventHandler<EventArgs> RemoveAll(this EventHandler<EventArgs> source, EventHandler<EventArgs> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();
         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            IWeakEventHandler<EventArgs> handler = sourceDelegate.Target as IWeakEventHandler<EventArgs>;

            if (handler == null)
            {
               source -= sourceDelegate as EventHandler<EventArgs>;
               break;
            }

            if (!handler.Reference.IsAlive)
               source -= sourceDelegate as EventHandler<EventArgs>;
            else
               if (handler.Reference.Target.Equals(target.Target))
               {
                  source -= sourceDelegate as EventHandler<EventArgs>;
               }
         }

         return source;
      }

      #endregion

      #region Events Args <T1>

      public static EventHandler<EventArgs<T>> MakeWeak<T>(this EventHandler<EventArgs<T>> source, UnregisterCallback<EventArgs<T>> unregister)
      {
         return WeakEventHanderBuilder.MakeWeak<EventArgs<T>>(source, unregister);
      }

      public static EventHandler<EventArgs<T>> RemoveWeak<T>(this EventHandler<EventArgs<T>> source, EventHandler<EventArgs<T>> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();

         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            IWeakEventHandler<EventArgs<T>> handler = sourceDelegate.Target as IWeakEventHandler<EventArgs<T>>;

            if (handler == null)
            {
               source -= sourceDelegate as EventHandler<EventArgs<T>>;
               break;
            }

            if (!handler.Reference.IsAlive)
               source -= sourceDelegate as EventHandler<EventArgs<T>>;
            else
               if (handler.Reference.Target.Equals(target.Target))
               {
                  source -= sourceDelegate as EventHandler<EventArgs<T>>;
               }
         }

         return source;
      }

      #endregion

      #region Events Args <T1 T2>

      public static EventHandler<EventArgs<T1, T2>> MakeWeak<T1, T2>(this EventHandler<EventArgs<T1, T2>> source, UnregisterCallback<EventArgs<T1, T2>> unregister)
      {
         return WeakEventHanderBuilder.MakeWeak<EventArgs<T1, T2>>(source, unregister);
      }

      public static EventHandler<EventArgs<T1, T2>> RemoveWeak<T1, T2>(this EventHandler<EventArgs<T1, T2>> source, EventHandler<EventArgs<T1, T2>> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();
         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            IWeakEventHandler<EventArgs<T1, T2>> handler = sourceDelegate.Target as IWeakEventHandler<EventArgs<T1, T2>>;

            if (handler == null)
            {
               source -= sourceDelegate as EventHandler<EventArgs<T1, T2>>;
               break;
            }

            if (!handler.Reference.IsAlive)
               source -= sourceDelegate as EventHandler<EventArgs<T1, T2>>;
            else
               if (handler.Reference.Target.Equals(target.Target))
               {
                  source -= sourceDelegate as EventHandler<EventArgs<T1, T2>>;
               }
         }

         return source;
      }

      #endregion

      #region Events Args <T1 T2 T3>

      public static EventHandler<EventArgs<T1, T2, T3>> MakeWeak<T1, T2, T3>(this EventHandler<EventArgs<T1, T2, T3>> source, UnregisterCallback<EventArgs<T1, T2, T3>> unregister)
      {
         return WeakEventHanderBuilder.MakeWeak<EventArgs<T1, T2, T3>>(source, unregister);
      }

      public static EventHandler<EventArgs<T1, T2, T3>> RemoveWeak<T1, T2, T3>(this EventHandler<EventArgs<T1, T2, T3>> source, EventHandler<EventArgs<T1, T2, T3>> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();
         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            IWeakEventHandler<EventArgs<T1, T2, T3>> handler = sourceDelegate.Target as IWeakEventHandler<EventArgs<T1, T2, T3>>;

            if (handler == null)
            {
               source -= sourceDelegate as EventHandler<EventArgs<T1, T2, T3>>;
               break;
            }

            if (!handler.Reference.IsAlive)
               source -= sourceDelegate as EventHandler<EventArgs<T1, T2, T3>>;
            else
               if (handler.Reference.Target.Equals(target.Target))
               {
                  source -= sourceDelegate as EventHandler<EventArgs<T1, T2, T3>>;
               }
         }

         return source;
      }

      #endregion

      #region Cancel EventArgs

      public static EventHandler<CancelEventArgs> MakeWeak(this EventHandler<CancelEventArgs> source, UnregisterCallback<CancelEventArgs> unregister)
      {
         return WeakEventHanderBuilder.MakeWeak<CancelEventArgs>(source, unregister);
      }

      public static EventHandler<CancelEventArgs> RemoveWeak(this EventHandler<CancelEventArgs> source, EventHandler<CancelEventArgs> target)
      {
         if (source == null)
            return source;

         Delegate[] sourceDelegates = source.GetInvocationList();
         foreach (Delegate sourceDelegate in sourceDelegates)
         {
            source -= sourceDelegate as EventHandler<CancelEventArgs>;
         }

         return source;
      }

      #endregion

   }
}
