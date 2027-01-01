using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public delegate R Func<T1, T2, T3, T4, T5, R>(T1 t1, T2 t2, T3 t3, T4 t4, T5 t5);

   public class WorkFunc<R> : WorkItemBase
   {
      Func<R> _action;
      R _r;

      public WorkFunc(Func<R> action)
      {
         _action = action;
      }

      public override void CallBack()
      {
         _r = _action();
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }
   }

   public class WorkFunc<T1, R> : WorkItemBase
   {
      Func<T1, R> _action;
      R _r;
      T1 _t1;

      public WorkFunc(Func<T1, R> action, T1 t1)
      {
         _action = action;
         _t1 = t1;
      }

      public override void CallBack()
      {
         _r = _action(_t1);
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }
   }

   public class WorkFunc<T1, T2, R> : WorkItemBase
   {
      Func<T1, T2, R> _action;
      R _r;
      T1 _t1;
      T2 _t2;

      public WorkFunc(Func<T1, T2, R> action, T1 t1, T2 t2)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
      }

      public override void CallBack()
      {
         _r = _action(_t1, _t2);
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }

   }

   public class WorkFunc<T1, T2, T3, R> : WorkItemBase
   {
      Func<T1, T2, T3, R> _action;
      R _r;
      T1 _t1;
      T2 _t2;
      T3 _t3;

      public WorkFunc(Func<T1, T2, T3, R> action, T1 t1, T2 t2, T3 t3)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
      }

      public override void CallBack()
      {
         _r = _action(_t1, _t2, _t3);
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }
   }

   public class WorkFunc<T1, T2, T3, T4, R> : WorkItemBase
   {
      Func<T1, T2, T3, T4, R> _action;
      R _r;
      T1 _t1;
      T2 _t2;
      T3 _t3;
      T4 _t4;

      public WorkFunc(Func<T1, T2, T3,T4, R> action, T1 t1, T2 t2, T3 t3, T4 t4)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
         _t4 = t4;
      }

      public override void CallBack()
      {
         _r = _action(_t1, _t2, _t3, _t4);
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }
   }

   public class WorkFunc<T1, T2, T3, T4, T5, R> : WorkItemBase
   {
      Func<T1, T2, T3, T4, T5, R> _action;
      R _r;
      T1 _t1;
      T2 _t2;
      T3 _t3;
      T4 _t4;
      T5 _t5;

      public WorkFunc(Func<T1, T2, T3, T4, T5, R> action, T1 t1, T2 t2, T3 t3, T4 t4, T5 t5)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
         _t4 = t4;
         _t5 = t5;
      }

      public override void CallBack()
      {
         _r = _action(_t1, _t2, _t3, _t4, _t5);
      }

      public R Return
      {
         get { return _r; }
      }

      public override object Result
      {
         get
         {
            return _r;
         }
      }

   }

}
