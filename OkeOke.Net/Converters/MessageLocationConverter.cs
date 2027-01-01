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
   [ValueConversion(typeof(string), typeof(int))]
   public class MessageLocationConverter : IValueConverter
   {
      public static MessageLocationConverter Instance { get { return _instance; } }
      private static MessageLocationConverter _instance = new MessageLocationConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         switch ((int)value)
         {
            case 0:
               return Properties.Resources.N_UpperLeftCorner;
            case 1:
               return Properties.Resources.N_LowerLeftCorner;
            default:
               return Properties.Resources.N_UpperLeftCorner;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (string.Equals(value, Properties.Resources.N_UpperLeftCorner))
            return 0;
         else if (string.Equals(value, Properties.Resources.N_LowerLeftCorner))
            return 1;

         return 0;
      }
   }
}
