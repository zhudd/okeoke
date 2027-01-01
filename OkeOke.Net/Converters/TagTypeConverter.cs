using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net.Properties;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(int), typeof(string))]
    public class TagTypeConverter : IValueConverter
    {
        public static OkeDBAccessor OkeDBAccessor { get; set; }

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null || !(value is int))
                return null;

            if (OkeDBHelper.TagTypes.ContainsValue((int)value))
            {
                return OkeDBHelper.TagTypes.First(pair => pair.Value == (int)value).Key;
            }
            else
                return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null || !OkeDBHelper.TagTypes.ContainsKey(value.ToString()))
                return 0;
            else
                return OkeDBHelper.TagTypes[value.ToString()];
        }
    }
}
