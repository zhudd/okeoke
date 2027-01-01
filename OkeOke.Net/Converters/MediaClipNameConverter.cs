using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Guid), typeof(string))]
    public class MediaClipNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            MediaClip mediaClip = null;
            if (StaticAccessor.OkeDBAccessor != null && value != null)
            {
                try
                {
                    mediaClip = StaticAccessor.OkeDBAccessor.Database.MediaClip.Single((o) => o.ID == (Guid)value);
                }
                catch
                {
                    //ID not existing
                }
            }

            return mediaClip.Name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is MediaClip)
            {
                return ((MediaClip)value).ID;
            }

            return null;
        }
    }
}
