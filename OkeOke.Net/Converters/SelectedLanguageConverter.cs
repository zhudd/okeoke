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
   public class SelectedLanguageConverter : IValueConverter
    {
       static public SelectedLanguageConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SelectedLanguageConverter();
             return _instance;
          }
       }
       static private SelectedLanguageConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
               return Properties.Resources.N_Language;

            KeyValuePair<string, string> pair = (KeyValuePair<string, string>)value;

            return pair.Value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
