using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;
using OkeOke.Net.Controls;
using System.Threading;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Guid), typeof(string))]
    public class ChineseNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string name = (string)value;

            if (!string.IsNullOrEmpty(name) && !StaticAccessor.Configuration.IsUINoneChinese)
            {
               name = ChineseConverter.Convert(name, 
                  StaticAccessor.Configuration.IsUITraditionalChinese ?
                  ChineseConversionDirection.SimplifiedToTraditional :
                  ChineseConversionDirection.TraditionalToSimplified);
               if (string.IsNullOrEmpty(name))
                  name = (string)value;
            }

            return name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotSupportedException();
        }
    }
}
