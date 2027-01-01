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
   public class TagOptionTextVisibilityConverter : IValueConverter //IMultiValueConverter
   {
      public static TagOptionTextVisibilityConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new TagOptionTextVisibilityConverter();
            return _instance;
         }
      }
      private static TagOptionTextVisibilityConverter _instance;

      //public object Convert(object[] values, Type targetType, object parameter,
      //   System.Globalization.CultureInfo culture)
      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)        
      {
         try
         {
            if (StaticAccessor.Configuration.ShowSearchOptionText)
               return Visibility.Collapsed;

            if (value != null)
               return Visibility.Visible;
            else
               return Visibility.Collapsed;
         }
         catch 
         {
            return Visibility.Collapsed;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
