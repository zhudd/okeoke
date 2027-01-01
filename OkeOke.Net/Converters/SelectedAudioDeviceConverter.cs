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
   [ValueConversion(typeof(int), typeof(string))]
   public class SelectedAudioDeviceConverter : IValueConverter
   {
      public static SelectedAudioDeviceConverter Instance { get { return _instance; } }
      private static SelectedAudioDeviceConverter _instance = new SelectedAudioDeviceConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (StaticAccessor.Configuration.MPlayerAudioDevices == null ||
            StaticAccessor.Configuration.MPlayerAudioDevices.Count == 0)
            return null;

         if (StaticAccessor.Configuration.MPlayerAudioDevices.ContainsKey((int)value))
            return StaticAccessor.Configuration.MPlayerAudioDevices.First(p => p.Key == (int)value);

         return null;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         try
         {
            if (value.GetType() == typeof(KeyValuePair<int, string>))
               return ((KeyValuePair<int, string>)value).Key;
            else
               return 0;
         }
         catch { return 0; }
      }
   }
}
