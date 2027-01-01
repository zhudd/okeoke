using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(int), typeof(string))]
    public class AudioIDConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is int && OkeDBHelper.AudioChannelMap.ContainsKey((int)value))
            {
                return OkeDBHelper.AudioChannelMap[(int)value];
            }
            else
                return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
                return 0;

            string name = value.ToString();

            if (OkeDBHelper.AudioChannelMap.Values.Contains(name))
            {
                return OkeDBHelper.AudioChannelMap.Keys.First(i => OkeDBHelper.AudioChannelMap[i] == name);
            }
            else
                return 0;

        }
    }
}
