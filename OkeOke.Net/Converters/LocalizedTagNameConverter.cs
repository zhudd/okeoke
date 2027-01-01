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
    public class LocalizedTagNameConverter : IValueConverter
    {
       static public LocalizedTagNameConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new LocalizedTagNameConverter();
             return _instance;
          }
       }
       static private LocalizedTagNameConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string localizedName = null;
            if (value != null && value is Tag)
            {
                try
                {
                    Tag tag = value as Tag;

                    localizedName = tag.Name;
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
                }
                catch
                {
                    //Tag ID not existing
                }
            }

            return localizedName;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
