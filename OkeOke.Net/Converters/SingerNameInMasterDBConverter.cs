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
   public class SingerNameInMasterDBConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
                return string.Empty;

            string singerName = null;

            if (StaticAccessor.OkeDBAccessor != null)
            {
                Singer singer = StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.FirstOrDefault((s) => s.ID == (Guid)value);
                if (singer != null)
                   singerName = singer.Name;                
            }

            if (!string.IsNullOrEmpty(singerName) && !StaticAccessor.Configuration.IsUINoneChinese)
            {
               singerName = ChineseConverter.Convert(singerName, 
                  StaticAccessor.Configuration.IsUITraditionalChinese ?
                  ChineseConversionDirection.SimplifiedToTraditional :
                  ChineseConversionDirection.TraditionalToSimplified);               
            }

            return singerName;
        }

         public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
