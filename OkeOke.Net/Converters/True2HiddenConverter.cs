using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(bool), typeof(System.Windows.Visibility))]
   public class True2HiddenConverter : IValueConverter
    {
       public static True2HiddenConverter Instance { get { return _instance; } }
       private static True2HiddenConverter _instance = new True2HiddenConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (value == null || value.GetType() != typeof(bool))
             return System.Windows.Visibility.Visible;
          
          if (!(bool)value)
             return System.Windows.Visibility.Visible;
          else
             return System.Windows.Visibility.Hidden;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
