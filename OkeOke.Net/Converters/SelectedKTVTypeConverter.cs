using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Tag), typeof(string))]
   public class SelectedKTVTypeConverter : IValueConverter
    {
       static public SelectedKTVTypeConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SelectedKTVTypeConverter();
             return _instance;
          }
       }
       static private SelectedKTVTypeConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
               return Properties.Resources.N_KTVType;

            KTVType type = (KTVType)value;

            return type.Name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
