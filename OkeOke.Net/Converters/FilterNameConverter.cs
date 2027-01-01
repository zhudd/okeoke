using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;
using DirectX.Capture;
using System.Windows.Data;

namespace OkeOke.Net.Converters
{
   public class FilterNameConverter : IValueConverter
   {
      public static FilterNameConverter Instance { get { return _instance; } }
      private static FilterNameConverter _instance = new FilterNameConverter();

      public object Convert(
          object value,
          Type targetType,
          object parameter,
          CultureInfo culture)
      {
         try
         {
            FilterCollection collection = null;

            switch (parameter.ToString())
            {
               case "VideoDevice":
                  collection = StaticAccessor.Filters.VideoInputDevices;
                  break;
               case "VideoCompressor":
                  collection = StaticAccessor.Filters.VideoCompressors;
                  break;
               case "AudioDevice":
                  collection = StaticAccessor.Filters.AudioInputDevices;
                  break;
               case "AudioCompressor":
                  collection = StaticAccessor.Filters.AudioCompressors;
                  break;
            }

            foreach (Filter filter in collection)
            {
               if (filter.Name == value.ToString())
                  return filter;
            }
         }
         catch
         {
         }

         return null;
      }

      public object ConvertBack(
          object value,
          Type targetType,
          object parameter,
          CultureInfo culture)
      {
         Filter filter = value as Filter;
         return filter.Name;
      }
   }
}
