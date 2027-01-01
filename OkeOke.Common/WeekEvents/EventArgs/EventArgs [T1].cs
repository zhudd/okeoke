using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public class EventArgs<T> : EventArgs
   {
      public EventArgs(T value)
      {
         _value = value;
      }

      private T _value;

      public T Value
      {
         get { return _value; }
      }
   }

}
