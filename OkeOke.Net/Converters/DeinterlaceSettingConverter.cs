using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;
using System.Windows.Markup;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(string))]
   public class DeinterlaceSettingConverter : IValueConverter
   {
      public static DeinterlaceSettingConverter Instance { get { return _instance; } }
      private static DeinterlaceSettingConverter _instance = new DeinterlaceSettingConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null ||
            string.IsNullOrEmpty(value.ToString()))
            return Properties.Resources.N_None;
         else
            return value.ToString();
         
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null ||
            value.ToString() == Properties.Resources.N_None)
            return string.Empty;
         else
            return value.ToString();
      }
   }
}
