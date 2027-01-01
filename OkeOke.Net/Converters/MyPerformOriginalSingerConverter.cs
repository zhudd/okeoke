using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(MyPerformance), typeof(string))]
    public class MyPerformOriginalSingerConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            MyPerformance myPerform = value as MyPerformance;

            if (myPerform == null)
                return string.Empty;

            try
            {
                KTV ktv;
                if (StaticAccessor.MyPerformKTVMappingCache.ContainsKey(myPerform.KTVID))
                    ktv = StaticAccessor.MyPerformKTVMappingCache[myPerform.KTVID];
                else
                {
                    ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID == myPerform.KTVID);
                    StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
                }

                if (ktv.Singer != null)
                {
                   if (StaticAccessor.Configuration.IsUINoneChinese)
                      return ktv.Singer.Name;
                   else
                      return ChineseConverter.Convert(ktv.Singer.Name,
                           StaticAccessor.Configuration.IsUITraditionalChinese ?
                           ChineseConversionDirection.SimplifiedToTraditional :
                           ChineseConversionDirection.TraditionalToSimplified);
                }
                else
                   return string.Empty;
            }
            catch { }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
