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
   public class SelectedSingerTag4KTVVisibilityConverter : IMultiValueConverter
   {
      public static SelectedSingerTag4KTVVisibilityConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new SelectedSingerTag4KTVVisibilityConverter();
            return _instance;
         }
      }
      private static SelectedSingerTag4KTVVisibilityConverter _instance;

      public object Convert(object[] values, Type targetType, object parameter,
         System.Globalization.CultureInfo culture)
      {
         try
         {
            KeyValuePair<SearchType, string> searchType = (KeyValuePair<SearchType, string>)values[0];
            Singer selectedSinger = (Singer)values[1];

            if ((searchType.Key == SearchType.KTVQuickSearch || searchType.Key == SearchType.KTVNameSearch) &&
               selectedSinger == null)
               return Visibility.Visible;
            else
               return Visibility.Collapsed;            
         }
         catch 
         {
            return Visibility.Collapsed;
         }
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter,
          System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
