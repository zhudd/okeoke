using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
    public delegate void Action<T1, T2, T3, T4, T5, T6, T7>(T1 t1, T2 t2, T3 t3, T4 t4, T5 t5, T6 t6, T7 t7);

   public class WorkAction : WorkItemBase
   {
      Action _action;

      public WorkAction(Action action)
      {
         _action = action;
      }

      public override void CallBack()
      {
         _action();
      }
   }

   public class WorkAction<T1>: WorkItemBase
   {
      Action<T1> _action;
      T1 _t1;

      public WorkAction(Action<T1> action, T1 t1)
      {
         _action = action;
         _t1 = t1;
      }

      public override void CallBack()
      {
         _action(_t1);
      }
   }

   public class WorkAction<T1, T2> : WorkItemBase
   {
      Action<T1, T2> _action;
      T1 _t1;
      T2 _t2;

      public WorkAction(Action<T1, T2> action, T1 t1, T2 t2)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
      }

      public override void CallBack()
      {
         _action(_t1, _t2);
      }
   }

   public class WorkAction<T1, T2, T3> : WorkItemBase
   {
      Action<T1, T2, T3> _action;
      T1 _t1;
      T2 _t2;
      T3 _t3;

      public WorkAction(Action<T1, T2, T3> action, T1 t1, T2 t2, T3 t3)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
      }

      public override void CallBack()
      {
         _action(_t1, _t2, _t3);
      }
   }

   public class WorkAction<T1, T2, T3, T4> : WorkItemBase
   {
      Action<T1, T2, T3, T4> _action;
      T1 _t1;
      T2 _t2;
      T3 _t3;
      T4 _t4;

      public WorkAction(Action<T1, T2, T3, T4> action, T1 t1, T2 t2, T3 t3, T4 t4)
      {
         _action = action;
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
         _t4 = t4;
      }

      public override void CallBack()
      {
         _action(_t1, _t2, _t3, _t4);
      }
   }

   //public class WorkAction<T1, T2, T3, T4, T5> : WorkItemBase
   //{
   //   Action<T1, T2, T3, T4, T5> _action;
   //   T1 _t1;
   //   T2 _t2;
   //   T3 _t3;
   //   T4 _t4;
   //   T5 _t5;

   //   public WorkAction(Action<T1, T2, T3, T4, T5> action, T1 t1, T2 t2, T3 t3, T4 t4, T5 t5)
   //   {
   //      _action = action;
   //      _t1 = t1;
   //      _t2 = t2;
   //      _t3 = t3;
   //      _t4 = t4;
   //      _t5 = t5;
   //   }

   //   public override void CallBack()
   //   {
   //      _action(_t1, _t2, _t3, _t4, _t5);
   //   }
   //}

   
   public class WorkAction<T1, T2, T3, T4, T5, T6, T7> : WorkItemBase
   {
       Action<T1, T2, T3, T4, T5, T6, T7> _action;
       T1 _t1;
       T2 _t2;
       T3 _t3;
       T4 _t4;
       T5 _t5;
       T6 _t6;
       T7 _t7;

       public WorkAction(Action<T1, T2, T3, T4, T5, T6, T7> action, T1 t1, T2 t2, T3 t3, T4 t4, T5 t5, T6 t6, T7 t7)
       {
           _action = action;
           _t1 = t1;
           _t2 = t2;
           _t3 = t3;
           _t4 = t4;
           _t5 = t5;
           _t6 = t6;
           _t7 = t7;
       }

       public override void CallBack()
       {
           _action(_t1, _t2, _t3, _t4, _t5, _t6, _t7);
       }
   }
}
