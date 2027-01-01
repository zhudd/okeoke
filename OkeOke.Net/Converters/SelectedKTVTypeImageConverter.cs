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
   public class SelectedKTVTypeImageConverter : IValueConverter
   {
      static public SelectedKTVTypeImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedKTVTypeImageConverter();
            return _instance;
         }
      }
      static private SelectedKTVTypeImageConverter _instance;

      static BitmapImage AllType = null;
      static BitmapImage TypeDefault = null; 
      static BitmapImage TypePop = null;
      static BitmapImage TypeDanceMusic = null;
      static BitmapImage TypeCouple = null;
      static BitmapImage TypeOldArmy = null;
      static BitmapImage TypeTradMusic = null; 
      

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
         {
            if (AllType == null)
            {
               AllType = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeAll");
            }

            return AllType;
         }

         //"流行音乐",
         //       "各类舞曲" ,
         //       "民族歌曲",
         //       "情歌对唱",
         //       "革命老歌",
         //       "戏曲片段",
         //       "新歌推荐",
         //       "精彩片段",
         //       "电影欣赏"
         string name = ((KTVType)value).Name.ToSimplifiedChinese();
         if(name.Contains("流行"))
            name = "流行音乐";
         switch (((KTVType)value).Name.ToSimplifiedChinese())
         {
            case "流行音乐":
               if (TypePop == null)
               {
                  TypePop = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypePop");
               }
               return TypePop;
            case "各类舞曲":
               if (TypeDanceMusic == null)
               {
                  TypeDanceMusic = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeDanceMusic");
               }
               return TypeDanceMusic;
            case "情歌对唱":
               if (TypeCouple == null)
               {
                  TypeCouple = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeCouple");
               }
               return TypeCouple;
            case "革命老歌":
               if (TypeOldArmy == null)
               {
                  TypeOldArmy = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeOldArmy");
               }
               return TypeOldArmy;
            case "戏曲片段":
               if (TypeTradMusic == null)
               {
                  TypeTradMusic = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeTradMusic");
               }
               return TypeTradMusic;
            case "民族歌曲":
               if (TypeTradMusic == null)
               {
                  TypeTradMusic = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeLocalMusic");
               }
               return TypeTradMusic;
            default:
               if (TypeDefault == null)
               {
                  TypeDefault = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TypeDefault");
               }
               return TypeDefault;
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
