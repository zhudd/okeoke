using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public delegate TResult O1Func<O1, TResult>(out O1 o1);
   public delegate TResult O1Func<T1, O1, TResult>(T1 t1, out O1 o1);
   public delegate TResult O1Func<T1, T2, O1, TResult>(T1 t1, T2 t2, out O1 o1);

   public delegate TResult O2Func<O1, O2, TResult>(out O1 o1, out O2 o2);
   public delegate TResult O2Func<T1, O1, O2, TResult>(T1 t1, out O1 o1, out O2 o2);

   public class WorkOut1Func<O1, R> : WorkItemBase
   {
      private O1Func<O1, R> _action;
      private R _r;
      private O1 _o1;

      public WorkOut1Func(O1Func<O1, R> action)
      {
         _action = action;
      }

      public override void CallBack()
      {
         _r = _action(out _o1);
      }

      public R Return
      {
         get { return _r; }
      }

      public O1 O1Return
      {
         get { return _o1; }
      }
   }

   public class WorkOut1Func<T1, O1, R> : WorkItemBase
   {
      private O1Func<T1, O1, R> _action;
      private R _r;
      private O1 _o1;
      private T1 _t1;

      public WorkOut1Func(O1Func<T1, O1, R> action, T1 t1)
      {
         _action = action;
         _t1 = t1;
      }

      public override void CallBack()
      {
         _r = _action(_t1, out _o1);
      }

      public R Return
      {
         get { return _r; }
      }

      public O1 O1Return
      {
         get { return _o1; }
      }
   }

   public class WorkOut1Func<T1, T2, O1, R> : WorkItemBase
   {
      private O1Func<T1, T2, O1, R> _action;
      private R _r;
      private O1 _o1;
      private T1 _t1;
      private T2 _t2;

      public WorkOut1Func(O1Func<T1, T2, O1, R> action, T1 t1, T2 t2)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
      }

      public override void CallBack()
      {
         _r = _action(_t1, _t2, out _o1);
      }

      public R Return
      {
         get { return _r; }
      }

      public O1 O1Return
      {
         get { return _o1; }
      }
   }

   public class WorkOut2Func<O1, O2, R> : WorkItemBase
   {
      private O2Func<O1, O2, R> _action;
      private R _r;
      private O1 _o1;
      private O2 _o2;

      public WorkOut2Func(O2Func<O1, O2, R> action)
      {
         _action = action;
      }

      public override void CallBack()
      {
         _r = _action(out _o1, out _o2);
      }

      public R Return
      {
         get { return _r; }
      }

      public O1 O1Return
      {
         get { return _o1; }
      }

      public O2 O2Return
      {
         get { return _o2; }
      }
   }

   public class WorkOut2Func<T1, O1, O2, R> : WorkItemBase
   {
      private O2Func<T1, O1, O2, R> _action;
      private R _r;
      private T1 _t1;
      private O1 _o1;
      private O2 _o2;

      public WorkOut2Func(O2Func<T1, O1, O2, R> action, T1 t1)
      {
         _action = action;
         _t1 = t1;
      }

      public override void CallBack()
      {
         _r = _action(_t1, out _o1, out _o2);
      }

      public R Return
      {
         get { return _r; }
      }

      public O1 O1Return
      {
         get { return _o1; }
      }

      public O2 O2Return
      {
         get { return _o2; }
      }
   }

}
