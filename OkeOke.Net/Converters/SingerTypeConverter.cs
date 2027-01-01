using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{

    [ValueConversion(typeof(Byte), typeof(string))]
    public class SingerTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
                return null;

            string singerTypeName = null;
            if (OkeDBHelper.SingerTypes.ContainsValue((byte)value))
            {
               singerTypeName = OkeDBHelper.SingerTypes.Single(pair => pair.Value == (byte)value).Key;
            }
            else
            {
               singerTypeName = value.ToString();
            }
            return singerTypeName;

        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
                return null;

            if (OkeDBHelper.SingerTypes.ContainsKey(value.ToString()))
                return OkeDBHelper.SingerTypes[value.ToString()];
            else 
                return null;
        }
    }
}
