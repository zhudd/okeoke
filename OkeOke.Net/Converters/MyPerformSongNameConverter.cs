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
    public class MyPerformSongNameConverter : IValueConverter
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
                  ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == myPerform.KTVID);
                  StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
               }

               string name = string.Empty;
               if (ktv != null)
                  name = ktv.SongName;
               else
                  name = System.IO.Path.GetFileNameWithoutExtension(myPerform.Path);

               if (StaticAccessor.Configuration.IsUINoneChinese)
                  return name;
               else
                  return ChineseConverter.Convert(name,
                          StaticAccessor.Configuration.IsUITraditionalChinese ?
                          ChineseConversionDirection.SimplifiedToTraditional :
                          ChineseConversionDirection.TraditionalToSimplified);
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
