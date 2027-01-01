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
   [ValueConversion(typeof(float), typeof(float))]
   public class Double2Rounded1DecimalConverter : IValueConverter
   {
      public static Double2Rounded1DecimalConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new Double2Rounded1DecimalConverter();
            return _instance;
         }
      }private static Double2Rounded1DecimalConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         try
         {
            if (value == null)
               return 0;

            decimal dec = System.Convert.ToDecimal((float)value);
            return StaticAccessor.GetClosestVolumeAdjust(System.Convert.ToSingle(Math.Round(dec, 1)));
         }
         catch 
         {
            return 0;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         try
         {
            if (value == null ||
               ((double)value == 0))
               return null;

            decimal dec = System.Convert.ToDecimal((double)value);
            return StaticAccessor.GetClosestVolumeAdjust(System.Convert.ToSingle(Math.Round(dec, 1)));
         }
         catch
         {
            return null;
         }
      }
   }
}
