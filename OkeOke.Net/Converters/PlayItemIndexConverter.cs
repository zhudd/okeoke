using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(PlayItem), typeof(int))]
    public class PlayItemIndexConverter : IValueConverter
    {
        public static PlayListManager PlayListManager;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (PlayListManager == null)
                throw new ArgumentNullException("PlayListManager");

            if (PlayListManager.PlayList.Contains(value as PlayItem))
            {
                return PlayListManager.PlayList.IndexOf(value as PlayItem) + 1;
            }
            else
            {
                return -1;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (PlayListManager == null)
                throw new ArgumentNullException("PlayListManager");

            if ((int)value > 0 && (int)value <= PlayListManager.PlayList.Count)
            {
                return PlayListManager.PlayList[(int)value - 1];
            }
            else
            {
                return null;
            }
        }
    }
}
