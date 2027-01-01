using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    /// <summary>
    /// tag ID => tag name
    /// </summary>
    [ValueConversion(typeof(Guid), typeof(string))]
    public class TagNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            try
            {
                Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.Single((o) => o.ID == (Guid)value);
                return tag.Name;
            }
            catch
            {
                //Tag ID not existing
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
