using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Oker), typeof(string))]
    public class OkerNameStringConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           string name = null;
           Oker oker = value as Oker;
           if (oker != null)
           {
              if (string.Equals(oker.Name, "$Guest"))
              {
                 name = Properties.Resources.N_Guest;
              }
              else
              {
                 name = oker.Name;
              }
           }

           return name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();

            //if (value is Oker)
            //{
            //    return ((Oker)value).ID;
            //}

            //return null;
        }
    }
}
