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
   [ValueConversion(typeof(bool), typeof(bool))]
   public class BoolFlipConverter : IValueConverter
   {
      public static BoolFlipConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new BoolFlipConverter();
            return _instance;
         }
      }private static BoolFlipConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         return !((bool)value);
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         return !((bool)value);
      }
   }
}
