using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;
using OkeOke.Net.Controls;
using System.Threading;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{

   [ValueConversion(typeof(long), typeof(string))]
   public class LongToStringConverter : IValueConverter
   {
      public static LongToStringConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new LongToStringConverter();
            return _instance;
         }
      }
      private static LongToStringConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         long number = (long)value;

         return string.Format("{0:0,0}", number);
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
