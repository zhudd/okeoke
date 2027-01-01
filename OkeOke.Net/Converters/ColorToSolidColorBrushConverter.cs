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
   [ValueConversion(typeof(Color), typeof(Brush))]
   public class ColorToSolidColorBrushConverter : IValueConverter
   {
      public static ColorToSolidColorBrushConverter Instance { get { return _instance; } }
      private static ColorToSolidColorBrushConverter _instance = new ColorToSolidColorBrushConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null || !(value is Color))
            return null;

         return new SolidColorBrush((Color)value);
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
