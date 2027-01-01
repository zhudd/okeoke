using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;
using System.Windows.Markup;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(FontFamily))]
   public class NameToFontFamilyConverter : IValueConverter
   {
      public static NameToFontFamilyConverter Instance { get { return _instance; } }
      private static NameToFontFamilyConverter _instance = new NameToFontFamilyConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return null;

         return new FontFamily(value.ToString());

         //FontFamily font = value as FontFamily;
         //try
         //{
         //   string localizedName;
         //   string cultureName = StaticAccessor.Configuration.CultureInfo;
         //   if (cultureName.StartsWith("zh"))
         //      cultureName = "zh-cn";
         //   if (font.FamilyNames.TryGetValue(XmlLanguage.GetLanguage(cultureName), out localizedName))
         //      return localizedName;
         //   else
         //      return font.ToString();
         //}
         //catch 
         //{
         //   return font.ToString();
         //}
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return null;

         return ((FontFamily)value).ToString();
      }
   }
}
