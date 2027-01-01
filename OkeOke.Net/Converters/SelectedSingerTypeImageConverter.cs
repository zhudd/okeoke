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
   public class SelectedSingerTypeImageConverter : IValueConverter
   {
      static public SelectedSingerTypeImageConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SelectedSingerTypeImageConverter();
            return _instance;
         }
      }
      static private SelectedSingerTypeImageConverter _instance;

      static BitmapImage AllType = null;
      static BitmapImage TypeFemale = null;
      static BitmapImage TypeMale = null;
      static BitmapImage TypeGroup = null; 
      static BitmapImage TypeDefault = null;
      static BitmapImage TypeOther = null;
      static BitmapImage TypeUnknown = null;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
         {
            if (AllType == null)
            {
               AllType = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeAll");
            }

            return AllType;
         }

         KeyValuePair<string, byte> pair = (KeyValuePair<string, byte>)value;

         switch (((SingerType)pair.Value))
         {
            case SingerType.Female:
               if (TypeFemale == null)
               {
                  TypeFemale = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeFemale");
               }
               return TypeFemale;
            case SingerType.Male:
               if (TypeMale == null)
               {
                  TypeMale = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeMale");
               }
               return TypeMale;

            case SingerType.Group:
               if (TypeGroup == null)
               {
                  TypeGroup = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeGroup");
               }
               return TypeGroup;

            case SingerType.Other:
               if (TypeOther == null)
               {
                  TypeOther = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeUnknown");
               }
               return TypeOther;

            case SingerType.Unknown:
               if (TypeUnknown == null)
               {
                  TypeUnknown = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeUnknown");
               }
               return TypeUnknown;

            default:
               if (TypeDefault == null)
               {
                  TypeDefault = OkeOke.Net.Utilities.ImageBuilder.BuildImage("SingerTypeUnknown");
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
