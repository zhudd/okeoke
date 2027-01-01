using System;
using System.Windows;

namespace OkeOke.Net
{

   /// <summary>
   /// 
   /// </summary>
   public static class Execute
   {
      private static Action<Action> _executorAsync = action => action();

      private static Action<Action> _executor = action => action();

      /// <summary>
      /// Initializes the with dispatcher.
      /// </summary>
      public static void InitializeWithDispatcher()
      {
         var dispatcher = Application.Current.Dispatcher;

         _executorAsync = action =>
         {
            if (dispatcher.CheckAccess())
               action();
            else dispatcher.BeginInvoke(action);
         };

         _executor = action =>
         {
            if (dispatcher.CheckAccess())
               action();
            else dispatcher.Invoke(action);
         };
      }

      /// <summary>
      /// Called the action on UI thread.
      /// </summary>
      /// <param name="action">The action.</param>
      public static void OnUIThread(this Action action, bool runAsAsync = false)
      {
         if (runAsAsync)
            _executorAsync(action);
         else
            _executor(action);
      }

      public static void OnUIThreadAsync(this Action action)
      {
         _executorAsync(action);
      }

      //internal static void OnUIThread(Action action)
      //{
      //   throw new NotImplementedException();
      //}
   }
}