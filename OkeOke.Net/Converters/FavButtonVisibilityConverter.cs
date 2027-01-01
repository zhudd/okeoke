using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Guid), typeof(System.Windows.Visibility))]
   public class FavButtonVisibilityConverter : IValueConverter
    {
       public static FavButtonVisibilityConverter Instance { get { return _instance; } }
       private static FavButtonVisibilityConverter _instance = new FavButtonVisibilityConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (StaticAccessor.OkeDBAccessor.TagMyFavorite == null ||
             AdminSetting.Instance.IsCommercialMode)
             return System.Windows.Visibility.Collapsed;
          else
             return System.Windows.Visibility.Visible;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
