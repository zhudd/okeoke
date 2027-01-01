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
   public class SelectedSingerTypeConverter : IValueConverter
    {
       static public SelectedSingerTypeConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SelectedSingerTypeConverter();
             return _instance;
          }
       }
       static private SelectedSingerTypeConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
               return Properties.Resources.N_SingerType;

            KeyValuePair<string, byte> pair = (KeyValuePair<string, byte>)value;

            return pair.Key;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
