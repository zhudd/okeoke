using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public class EventArgs<T1, T2> : EventArgs
   {
      private T1 _t1;
      private T2 _t2;

      public EventArgs(T1 t1, T2 t2)
      {
         _t1 = t1;
         _t2 = t2;
      }

      public T1 Value1
      {
         get { return _t1; }
      }

      public T2 Value2
      {
         get { return _t2; }
      }
   }
}
