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
    public class KTVTypeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string typeName = null;
            if (StaticAccessor.OkeDBAccessor != null && value != null)
            {
                try
                {
                    KTVType type = StaticAccessor.OkeDBAccessor.Database.KTVType.Single((t) => t.ID == (Guid)value);
                    if (type != null)
                        typeName = type.Name;
                }
                catch { return null; }
            }

            return typeName;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            Guid typeID = Guid.Empty;
            if (StaticAccessor.OkeDBAccessor != null && value != null)
            {
               try
               {
                  KTVType type = StaticAccessor.OkeDBAccessor.Database.KTVType.Single((t) => t.Name == (string)value);
                  if (type != null)
                     typeID = type.ID;
               }
               catch { return null; }
            }
            else
               return null;

            return typeID;

        }
    }
}
