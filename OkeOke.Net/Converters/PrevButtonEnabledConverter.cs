using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
   public class PrevButtonEnabledConverter : IValueConverter
    {
      public static PrevButtonEnabledConverter Instance { get { return _instance; } }
      private static PrevButtonEnabledConverter _instance = new PrevButtonEnabledConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          int start = (int)value;
          if (start > 1)
             return true;
          else
             return false;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
