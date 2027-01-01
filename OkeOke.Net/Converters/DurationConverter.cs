using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(float), typeof(string))]
    public class DurationConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           if (value == null)
              return string.Empty;

           float duration = value.GetType() == typeof(float)? (float)value :
              value.GetType() == typeof(double) ? System.Convert.ToSingle((double)value) :
              System.Convert.ToSingle(value);
           return ConvertTimeValue(duration);
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private string ConvertTimeValue(float time)
        {
           try
           {
              string timeString = string.Empty;

              TimeSpan ts = new TimeSpan(System.Convert.ToInt64(time * 1e7));

              if (time >= 3600)
              {
                 timeString = string.Format("{0}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds);

              }
              else
              {
                 timeString = string.Format("{0}:{1:00}", ts.Minutes, ts.Seconds);
              }

              return timeString;
           }
           catch
           {
              return "99:99:99";
           }
        }
    }
}
