using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Guid), typeof(Oker))]
    public class OkerID2OkerConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            Oker oker = null;
            if (StaticAccessor.OkeDBAccessor != null && value != null)
            {
                try
                {
                    oker = StaticAccessor.OkeDBAccessor.Database.Oker.Single((o) => o.ID == (Guid)value);
                }
                catch
                {
                    //user ID not existing
                }
            }

            return oker;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is Oker)
            {
                return ((Oker)value).ID;
            }

            return null;
        }
    }
}
