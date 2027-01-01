using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net.Properties;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(float), typeof(string))]
   public class Double2RoundedStringConverter : IValueConverter
   {
      public static Double2RoundedStringConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new Double2RoundedStringConverter();
            return _instance;
         }
      }private static Double2RoundedStringConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return "0";

         return string.Format("{0:0.0}", value);
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         return StaticAccessor.GetClosestVolumeAdjust(System.Convert.ToSingle(value.ToString()));
      }
   }
}
