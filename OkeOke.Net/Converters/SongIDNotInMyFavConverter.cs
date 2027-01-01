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
   public class SongIDNotInMyFavConverter : IValueConverter
    {
       public static SongIDNotInMyFavConverter Instance { get { return _instance; } }
       private static SongIDNotInMyFavConverter _instance = new SongIDNotInMyFavConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (value == null || value.GetType() != typeof(Guid) || parameter == null)
             return System.Windows.Visibility.Collapsed;

          Guid ID = (Guid)value;

          bool visible = false;
          switch (parameter.ToString())
          {
             case "KTV":
                visible = !StaticAccessor.OkeDBAccessor.IsSongIDInMyFavorite(ID);
                break;
             case "MediaClip":
                visible = !StaticAccessor.OkeDBAccessor.IsMediaClipIDInMyFavorite(ID);
                break;
             case "MyPerformance":
                visible = !StaticAccessor.OkeDBAccessor.IsMyPerformanceIDInMyFavorite(ID);
                break;
          }

          if (visible)
             return System.Windows.Visibility.Visible;
          else
             return System.Windows.Visibility.Collapsed;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
