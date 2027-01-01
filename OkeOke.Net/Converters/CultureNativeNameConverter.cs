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
    public class CultureNativeNameConverter : IValueConverter
    {
       public static CultureNativeNameConverter Instance 
       {
          get 
          {
             if (_instance == null)
             {
                _instance = new CultureNativeNameConverter();
             }

             return _instance;
          }
       } private static CultureNativeNameConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           try
           {
              if (value == null)
                 return null;

              //if (OkeDBHelper.KnownCultures.ContainsKey(value.ToString()))
              //   return OkeDBHelper.KnownCultures[value.ToString()];
              //else
              //{

              CultureInfo ci = CultureInfo.GetCultureInfo(value.ToString());
              if (ci != null)
                 return string.Format("{0}", ci.NativeName);
              else
                 return null;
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
                var found = OkeDBHelper.KnownCultures.First(pair => pair.Value.Equals(value.ToString(), StringComparison.InvariantCultureIgnoreCase));
                return found.Key;
            }
            catch { return null; }

        }
    }
}
