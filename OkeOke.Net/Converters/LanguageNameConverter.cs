using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Globalization;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(string), typeof(string))]
    public class LanguageNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           try
           {
              if (value == null)
                 return null;

              if (OkeDBHelper.KTVLanguageMap.ContainsKey(value.ToString()))
                 return OkeDBHelper.KTVLanguageMap[value.ToString()];
              else
              {
                 CultureInfo ci = CultureInfo.GetCultureInfo(value.ToString());
                 if (ci != null)
                    return string.Format("{0} - {1}", ci.EnglishName, ci.NativeName);
                 else
                    return null;
              }
           }
           catch 
           {
              return null;
           }
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            try
            {
                var found = OkeDBHelper.KTVLanguageMap.First(pair => pair.Value.Equals(value.ToString(), StringComparison.InvariantCultureIgnoreCase));
                return found.Key;
            }
            catch { return null; }

        }
    }
}
