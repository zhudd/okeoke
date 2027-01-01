using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    //convert from my perform ID to original song name
    [ValueConversion(typeof(Guid), typeof(string))]
    public class MyPerformNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {

            try
            {
                MyPerformance myPerformance = StaticAccessor.OkeDBAccessor.Database.MyPerformance.Single((o) => o.ID == (Guid)value);
                return ConvertersHolder.MyPerformSongNameConverter.Convert(myPerformance, typeof(string), null, null);
            }
            catch
            {
                //ID not existing
            }

            return string.Empty;

        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is MyPerformance)
            {
                return ((MyPerformance)value).ID;
            }

            return null;
        }
    }
}
