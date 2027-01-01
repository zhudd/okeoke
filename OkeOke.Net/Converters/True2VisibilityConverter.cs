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
   public class True2VisibilityConverter : IValueConverter
    {
       public static True2VisibilityConverter Instance { get { return _instance; } }
       private static True2VisibilityConverter _instance = new True2VisibilityConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (value == null || value.GetType() != typeof(bool))
             return System.Windows.Visibility.Collapsed;
          
          if ((bool)value)
             return System.Windows.Visibility.Visible;
          else
             return System.Windows.Visibility.Collapsed;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
