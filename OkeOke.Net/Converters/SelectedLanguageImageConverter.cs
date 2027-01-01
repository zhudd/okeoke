using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OkeOke.Net.Converters
{
   public class SelectedLanguageImageConverter : IValueConverter
   {
      static public SelectedLanguageImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedLanguageImageConverter();
            return _instance;
         }
      }
      static private SelectedLanguageImageConverter _instance;

      static BitmapImage AllLanguage = null;
      static BitmapImage LanguageEnglish = null;
      static BitmapImage LanguageMandarine = null;
      static BitmapImage LanguageTaiYu = null;  
      static BitmapImage LanguageCantonese = null;
      static BitmapImage LanguageJapanese = null;
      static BitmapImage LanguageKorean = null;
      static BitmapImage LanguageIndonesian = null;
      static BitmapImage LanguageRussia = null;
      static BitmapImage LanguageVietnamese = null;
      static BitmapImage LanguageThai = null;
      static BitmapImage LanguageSpanish = null;
      static BitmapImage LanguageMalaysia = null;  
      static BitmapImage LanguageUnknown = null;  

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
         {
            if (AllLanguage == null)
            {
               AllLanguage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageAll");
            }

            return AllLanguage;
         }

         KeyValuePair<string, string> pair = (KeyValuePair<string, string>)value;

         if (pair.Key == null)
            return AllLanguage;

         switch (pair.Key.ToLowerInvariant())
         {
            case "en-us":
            case "en":
               if (LanguageEnglish == null)
               {
                  LanguageEnglish = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageEnglish");
               }
               return LanguageEnglish;
            case "zh-cn":
            case "zh-hans":
               if (LanguageMandarine == null)
               {
                  LanguageMandarine = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageMandarine");
               }
               return LanguageMandarine;
            case "zh-tw":
               if (LanguageTaiYu == null)
               {
                  LanguageTaiYu = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageTaiYu");
               }
               return LanguageTaiYu;
            case "zh-hk":
               if (LanguageCantonese == null)
               {
                  LanguageCantonese = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageCantonese");
               }
               return LanguageCantonese;
            case "ja":
            case "ja-jp":
               if (LanguageJapanese == null)
               {
                  LanguageJapanese = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageJapanese");
               }
               return LanguageJapanese;
            case "ko":
            case "ko-kr":
               if (LanguageKorean == null)
               {
                  LanguageKorean = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageKorean");
               }
               return LanguageKorean;
            case "id":
            case "id-id":
               if (LanguageIndonesian == null)
               {
                  LanguageIndonesian = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageIndonesian");
               }
               return LanguageIndonesian;
            case "ru":
            case "ru-ru":
               if (LanguageRussia == null)
               {
                  LanguageRussia = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageRussia");
               }
               return LanguageRussia;
            case "vi":
            case "vi-vn":
               if (LanguageVietnamese == null)
               {
                  LanguageVietnamese = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageVietnamese");
               }
               return LanguageVietnamese;
            case "th":
            //case "th-":
               if (LanguageThai == null)
               {
                  LanguageThai = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageThai");
               }
               return LanguageThai;
            case "ms":
            case "ms-my":
               if (LanguageMalaysia == null)
               {
                  LanguageMalaysia = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageMalaysia");
               }
               return LanguageMalaysia;
            case "es":
            case "es-mx":
               if (LanguageSpanish == null)
               {
                  LanguageSpanish = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageSpanish");
               }
               return LanguageSpanish;
            default:
               if (LanguageUnknown == null)
               {
                  LanguageUnknown = OkeOke.Net.Utilities.ImageBuilder.BuildImage("LanguageUnknown");
               }
               return LanguageUnknown;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
