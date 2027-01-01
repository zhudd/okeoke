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
   public class False2VisibilityConverter : IValueConverter
    {
       public static False2VisibilityConverter Instance { get { return _instance; } }
       private static False2VisibilityConverter _instance = new False2VisibilityConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (value == null || value.GetType() != typeof(bool))
             return System.Windows.Visibility.Visible;
          
          if (!(bool)value)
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
