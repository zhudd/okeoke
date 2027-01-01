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
   public class SongIDInPlayList2CheckConverter : IValueConverter
    {
       public static SongIDInPlayList2CheckConverter Instance { get { return _instance; } }
       private static SongIDInPlayList2CheckConverter _instance = new SongIDInPlayList2CheckConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          if (value == null || value.GetType() != typeof(Guid))
             return System.Windows.Visibility.Collapsed;

          Guid ID = (Guid)value;

          if (StaticAccessor.PlayListManager.IsIDInPlayList(ID))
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
