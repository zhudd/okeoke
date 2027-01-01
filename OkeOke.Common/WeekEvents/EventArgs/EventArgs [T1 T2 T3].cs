using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public class EventArgs<T1, T2, T3> : EventArgs
   {
      private T1 _t1;
      private T2 _t2;
      private T3 _t3;

      public EventArgs(T1 t1, T2 t2, T3 t3)
      {
         _t1 = t1;
         _t2 = t2;
         _t3 = t3;
      }

      public T1 Value1
      {
         get { return _t1; }
      }

      public T2 Value2
      {
         get { return _t2; }
      }

      public T3 Value3
      {
         get { return _t3; }
      }
   }

}
