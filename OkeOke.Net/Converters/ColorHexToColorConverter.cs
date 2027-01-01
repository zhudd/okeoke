using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(Color))]
   public class ColorHexToColorConverter : IValueConverter
   {
      public static ColorHexToColorConverter Instance { get { return _instance; } }
      private static ColorHexToColorConverter _instance = new ColorHexToColorConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         try
         {
            return ColorConverter.ConvertFromString(value.ToString());            
         }
         catch 
         {
            return Colors.Gold;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         Color color = (Color)value;         
         return color.ToString();
      }
   }
}
