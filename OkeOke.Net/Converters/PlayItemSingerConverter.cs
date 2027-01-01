using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(PlayItem), typeof(string))]
    public class PlayItemSingerConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            PlayItem playItem = value as PlayItem;
            string name = string.Empty;

            if (playItem.MyPerformance != null)
            {
               if (playItem.MyPerformance.Oker != null)
                  name = playItem.MyPerformance.Oker.Name;
               else
                  name = string.Empty;
            }
            else if(playItem.KTV != null)
            {
                if (playItem.KTV.Singer != null)
                    name = playItem.KTV.Singer.Name;
                else
                    name = string.Empty;
            }

            name = (string)ConvertersHolder.ChineseNameConverter.Convert(name, typeof(string), null, null);

            return name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
