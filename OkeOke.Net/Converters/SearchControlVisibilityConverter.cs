using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Tag), typeof(string))]
   public class SearchControlVisibilityConverter : IValueConverter
    {
       static public SearchControlVisibilityConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SearchControlVisibilityConverter();
             return _instance;
          }
       }
       static private SearchControlVisibilityConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           try
           {
              if (value == null)
                 return Visibility.Collapsed;
            
              if (((KeyValuePair<SearchType, string>)value).Key.ToString() == parameter.ToString())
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
