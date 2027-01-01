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
   public class SelectedTagImageConverter : IValueConverter
   {
      static public SelectedTagImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedTagImageConverter();
            return _instance;
         }
      }
      static private SelectedTagImageConverter _instance;

      static BitmapImage AllTag = null;
      static BitmapImage AllTagKTV = null;
      static BitmapImage AllTagSinger = null;
      static BitmapImage AllTagMediaClip = null;
      static BitmapImage AllTagMyPerformance = null;
      static BitmapImage TagDefault = null;
      static BitmapImage TagFavorite = null;
      static BitmapImage TagFavoriteKTV = null;
      static BitmapImage TagFavoriteSinger = null;
      static BitmapImage TagSolo = null;
      static BitmapImage TagTwosome = null;
      static BitmapImage TagThreesome = null;
      static BitmapImage TagMultipleSingers = null;
      static BitmapImage TagSinger = null;
      static BitmapImage TagKTV = null;
      static BitmapImage TagMediaClip = null;
      static BitmapImage TagMyPerformance = null;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
         {
            switch (parameter.ToString())
            {
               case "KTV":
                  if (AllTagKTV == null)
                  {
                     AllTagKTV = OkeOke.Net.Utilities.ImageBuilder.BuildImage("KTVTagAll");
                  }
                  return AllTagKTV;
               case "MediaClip":
                  if (AllTagMediaClip == null)
                  {
                     AllTagMediaClip = OkeOke.Net.Utilities.ImageBuilder.BuildImage("MediaClipTagAll");
                  }
                  return AllTagMediaClip;
               case "Singer":
                  if (AllTagSinger == null)
                  {
                     AllTagSinger = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTagAll");
                  }
                  return AllTagSinger;
               case "MyPerformance":
                  if (AllTagMyPerformance == null)
                  {
                     AllTagMyPerformance = OkeOke.Net.Utilities.ImageBuilder.BuildImage("MyPerformanceTagAll");
                  }
                  return AllTagMyPerformance;
               default:
                  if (AllTag == null)
                  {
                     AllTag = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagAll");
                  }

                  return AllTag;
            }
         }

         switch (((Tag)value).Name)
         {
            case OkeDBHelper.N_MyFavorite:
               switch (((Tag)value).Type)
               {
                  case 1:
                     if (TagFavoriteKTV == null)
                     {
                        TagFavoriteKTV = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagFavoriteKTV");
                     }
                     return TagFavoriteKTV;
                  case 2:
                     if (TagFavoriteSinger == null)
                     {
                        TagFavoriteSinger = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagFavoriteSinger");
                     }
                     return TagFavoriteSinger;
                  default:
                     if (parameter != null && parameter.ToString() == "KTV")
                     {
                        if (TagFavoriteKTV == null)
                        {
                           TagFavoriteKTV = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagFavoriteKTV");
                        }
                        return TagFavoriteKTV;
                     }
                     else if (parameter != null && parameter.ToString() == "Singer")
                     {
                        if (TagFavoriteSinger == null)
                        {
                           TagFavoriteSinger = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagFavoriteSinger");
                        }
                        return TagFavoriteSinger;
                     }
                     else
                     {
                        if (TagFavorite == null)
                        {
                           TagFavorite = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagFavorite");
                        }
                        return TagFavorite;
                     }
               }
               break;
            case OkeDBHelper.N_Solo:
               if (TagSolo == null)
               {
                  TagSolo = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagSolo");
               }
               return TagSolo;
            case OkeDBHelper.N_Twosome:
               if (TagTwosome == null)
               {
                  TagTwosome = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagTwosome");
               }
               return TagTwosome;
            case OkeDBHelper.N_Threesome:
               if (TagThreesome == null)
               {
                  TagThreesome = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagThreesome");
               }
               return TagThreesome;
            case OkeDBHelper.N_MultipleSingers:
               if (TagMultipleSingers == null)
               {
                  TagMultipleSingers = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagMultipleSingers");
               }
               return TagMultipleSingers; 
            default:
               switch (((Tag)value).Type)
               {
                  case (int)TagType.KTV:
                     if (TagKTV == null)
                     {
                        TagKTV = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagKTV");
                     }
                     return TagKTV;
                  case (int)TagType.Singer:
                     if (TagSinger == null)
                     {
                        TagSinger = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagSinger");
                     }
                     return TagSinger;
                  case (int)TagType.MediaClip:
                     if (TagMediaClip == null)
                     {
                        TagMediaClip = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagMediaClip");
                     }
                     return TagMediaClip;
                  case (int)TagType.MyPerformance:
                     if (TagMyPerformance == null)
                     {
                        TagMyPerformance = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagMyPerformance");
                     }
                     return TagMyPerformance;
                  default:
                     if (TagDefault == null)
                     {
                        TagDefault = OkeOke.Net.Utilities.ImageBuilder.BuildImage("TagDefault");
                     }
                     return TagDefault;
               }
         }
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
