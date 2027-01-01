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
   public class SelectedSinger2SearchTypeVisibilityConverter : IValueConverter
    {
       static public SelectedSinger2SearchTypeVisibilityConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SelectedSinger2SearchTypeVisibilityConverter();
             return _instance;
          }
       }
       static private SelectedSinger2SearchTypeVisibilityConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           try
           {
              if (value != null &&
                 (Search.Instance.SelectedSearchType.Key == SearchType.KTVQuickSearch || Search.Instance.SelectedSearchType.Key == SearchType.KTVNameSearch))
                 return Visibility.Collapsed;
           }
           catch
           {
           }
           return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
