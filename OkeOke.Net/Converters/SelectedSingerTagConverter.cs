using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(Tag), typeof(string))]
   public class SelectedSingerTagConverter : IValueConverter
    {
       static public SelectedSingerTagConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new SelectedSingerTagConverter();
             return _instance;
          }
       }
       static private SelectedSingerTagConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
               return Properties.Resources.N_SingerTag;

            Tag tag = (Tag)value;
            string localizedName = tag.Name;
            switch (localizedName)
            {
               case OkeDBHelper.N_MyFavorite:
                  localizedName = Properties.Resources.N_MyFavorite;
                  break;
               case OkeDBHelper.N_Solo:
                  localizedName = Properties.Resources.N_Solo;
                  break;
               case OkeDBHelper.N_Twosome:
                  localizedName = Properties.Resources.N_Twosome;
                  break;
               case OkeDBHelper.N_Threesome:
                  localizedName = Properties.Resources.N_Threesome;
                  break;
               case OkeDBHelper.N_MultipleSingers:
                  localizedName = Properties.Resources.N_MultipleSingers;
                  break;
               default:
                  break;
            }

            return localizedName;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
