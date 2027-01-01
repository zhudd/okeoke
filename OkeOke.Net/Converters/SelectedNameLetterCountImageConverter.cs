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
   public class SelectedNameLetterCountImageConverter : IValueConverter
   {
      static public SelectedNameLetterCountImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedNameLetterCountImageConverter();
            return _instance;
         }
      }
      static private SelectedNameLetterCountImageConverter _instance;

      static BitmapImage LetterAll = null;
      static BitmapImage Letter1 = null;
      static BitmapImage Letter2 = null;
      static BitmapImage Letter3 = null;
      static BitmapImage Letter4 = null;
      static BitmapImage Letter5 = null;
      static BitmapImage Letter6 = null;
      static BitmapImage Letter7 = null;
      static BitmapImage Letter8 = null;
      static BitmapImage Letter8More = null;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
         {
            if (LetterAll == null)
            {
               LetterAll = OkeOke.Net.Utilities.ImageBuilder.BuildImage("NumberAll");
            }

            return LetterAll;
         }

         switch ((int)value)
         {
            case 1:
               if (Letter1 == null)
               {
                  Letter1 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-1-icon");
               }
               return Letter1;
            case 2:
               if (Letter2 == null)
               {
                  Letter2 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-2-icon");
               }
               return Letter2;
            case 3:
               if (Letter3 == null)
               {
                  Letter3 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-3-icon");
               }
               return Letter3;
            case 4:
               if (Letter4 == null)
               {
                  Letter4 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-4-icon");
               }
               return Letter4;
            case 5:
               if (Letter5 == null)
               {
                  Letter5 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-5-icon");
               }
               return Letter5;
            case 6:
               if (Letter6 == null)
               {
                  Letter6 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-6-icon");
               }
               return Letter6;
            case 7:
               if (Letter7 == null)
               {
                  Letter7 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-7-icon");
               }
               return Letter7;
            case 8:
               if (Letter8 == null)
               {
                  Letter8 = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-8-icon");
               }
               return Letter8;
            case 9:
               if (Letter8More == null)
               {
                  Letter8More = OkeOke.Net.Utilities.ImageBuilder.BuildImage("Number-8-more-icon");
               }
               return Letter8More;
         }

         return null;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
