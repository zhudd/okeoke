using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using System.Windows;

namespace OkeOke.Net.Converters
{
   public class SearchOptionVisibilityConverter : IValueConverter
   {
      public static SearchOptionVisibilityConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SearchOptionVisibilityConverter();
            return _instance;
         }
      }
      private static SearchOptionVisibilityConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (parameter != null && parameter.ToString() == "SearchLRC" && StaticAccessor.Configuration.HideLyricsSearchButton)
            return Visibility.Collapsed;

         if (value.ToString() == parameter.ToString() ||
             ((value.ToString() == SearchType.KTVQuickSearch.ToString() || value.ToString() == SearchType.KTVNameSearch.ToString())
             && parameter.ToString() == "SearchLRC"))
            return Visibility.Visible;
         else
         {
            if (parameter.ToString() == SearchType.KTVQuickSearch.ToString() &&
               value.ToString() == SearchType.KTVNameSearch.ToString())
               return Visibility.Visible;
            else
               return Visibility.Collapsed;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
