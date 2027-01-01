using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Guid), typeof(KTV))]
    public class KTVID2KTVConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            KTV ktv = null;
            if (StaticAccessor.OkeDBAccessor != null && value != null)
            {
                try
                {
                    ktv = StaticAccessor.OkeDBAccessor.Database.KTV.Single((o) => o.ID == (Guid)value);
                }
                catch
                {
                    //ktv ID not existing
                }
            }

            return ktv;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is KTV)
            {
                return ((KTV)value).ID;
            }

            return null;
        }
    }
}
