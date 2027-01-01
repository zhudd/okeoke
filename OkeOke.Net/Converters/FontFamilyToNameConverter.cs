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
   [ValueConversion(typeof(FontFamily), typeof(string))]
   public class FontFamilyToNameConverter : IValueConverter
   {
      public static FontFamilyToNameConverter Instance { get { return _instance; } }
      private static FontFamilyToNameConverter _instance = new FontFamilyToNameConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         FontFamily font = value as FontFamily;
         if (font == null)
            return null;
         try
         {
            string localizedName;
            string cultureName = StaticAccessor.Configuration.CultureInfo;
            if (cultureName.StartsWith("zh"))
               cultureName = "zh-cn";
            
            if (font.FamilyNames.TryGetValue(XmlLanguage.GetLanguage(cultureName), out localizedName))
               return localizedName;
            else
               return font.ToString();
         }
         catch 
         {
            return font.ToString();
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
