using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Globalization;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(double))]
   public class LanguageNameWidthConverter : IValueConverter
   {
      public static LanguageNameWidthConverter Instance = new LanguageNameWidthConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         string content = string.Empty;
         try
         {
            if (value == null)
               content = null;

            if (OkeDBHelper.KTVLanguageMap.ContainsKey(value.ToString()))
               content = OkeDBHelper.KTVLanguageMap[value.ToString()];
            else
            {
               CultureInfo ci = CultureInfo.GetCultureInfo(value.ToString());
               if (ci != null)
                  content = string.Format("{0} - {1}", ci.EnglishName, ci.NativeName);
               else
                  content = null;
            }
         }
         catch
         {
            content = null;
         }

         if (string.IsNullOrEmpty(content))
            return 80;
         else
         {
            return content.Length * StaticAccessor.Configuration.FontSize;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
