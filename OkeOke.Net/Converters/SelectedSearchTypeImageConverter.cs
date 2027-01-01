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
   public class SelectedSearchTypeImageConverter : IValueConverter
   {
      static public SelectedSearchTypeImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedSearchTypeImageConverter();
            return _instance;
         }
      }
      static private SelectedSearchTypeImageConverter _instance;

      static BitmapImage SearchKTVImage = null;
      static BitmapImage SearchKTVNameImage = null;
      static BitmapImage SearchSingerImage = null;
      static BitmapImage SearchMediaClipImage = null;
      static BitmapImage SearchMyPerformanceImage = null;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         switch ((SearchType)value)
         {
            case SearchType.KTVQuickSearch:
               if (SelectedSearchTypeImageConverter.SearchKTVImage == null)
               {
                  SelectedSearchTypeImageConverter.SearchKTVImage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("AudioOrg");
               }
               return SelectedSearchTypeImageConverter.SearchKTVImage;
            case SearchType.KTVNameSearch:
               if (SelectedSearchTypeImageConverter.SearchKTVNameImage == null)
               {
                  SelectedSearchTypeImageConverter.SearchKTVNameImage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("KTVQuickSearch");
               }
               return SelectedSearchTypeImageConverter.SearchKTVNameImage;
            case SearchType.Singer:
               if (SelectedSearchTypeImageConverter.SearchSingerImage == null)
               {
                  SelectedSearchTypeImageConverter.SearchSingerImage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SearchSinger");
               }
               return SelectedSearchTypeImageConverter.SearchSingerImage;
            case SearchType.MediaClip:
               if (SelectedSearchTypeImageConverter.SearchMediaClipImage == null)
               {
                  SelectedSearchTypeImageConverter.SearchMediaClipImage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SearchMediaClip");
               }
               return SelectedSearchTypeImageConverter.SearchMediaClipImage;
            case SearchType.MyPerformance:
               if (SelectedSearchTypeImageConverter.SearchMyPerformanceImage == null)
               {
                  SelectedSearchTypeImageConverter.SearchMyPerformanceImage = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SearchMyPerformance");
               }
               return SelectedSearchTypeImageConverter.SearchMyPerformanceImage;
         }

         return null;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
