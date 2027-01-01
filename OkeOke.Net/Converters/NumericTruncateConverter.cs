using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(float), typeof(int))]
   public class NumericTruncateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           float val = (float)value;
           return Truncate(val, 2);
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }

        //public static float Truncate(this float value, int digits)
        public int Truncate(float value, int digits)
        {
           double mult = Math.Pow(10.0, digits);
           double result = Math.Truncate(mult * value) / mult;
           return (int)Math.Round(result);
        }

    }
}
