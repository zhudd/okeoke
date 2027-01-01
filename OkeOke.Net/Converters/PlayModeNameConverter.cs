using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;

namespace OkeOke.Net.Converters
{

    [ValueConversion(typeof(string), typeof(Enum))]
    public class PlayModeNameConverter : IValueConverter
    {
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string playModeName = null;

            if (value.GetType() == typeof(PlayMode))
            {
                switch ((PlayMode)value)
                {
                    case PlayMode.Karaoke:
                        playModeName = OkeOke.Net.Properties.Resources.EN_Karaoke;
                        break;
                    case PlayMode.OrderedReplay:
                        playModeName = OkeOke.Net.Properties.Resources.EN_OrderedReplay;
                        break;
                    case PlayMode.RandomReplay:
                        playModeName = OkeOke.Net.Properties.Resources.EN_RandomReplay;
                        break;
                }
            }

            return playModeName;
        }

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is string)
            {
                if (value.ToString() == OkeOke.Net.Properties.Resources.EN_Karaoke)
                {
                    return PlayMode.Karaoke;
                }
                else if (value.ToString() == OkeOke.Net.Properties.Resources.EN_OrderedReplay)
                {
                    return PlayMode.OrderedReplay;
                }
                else if (value.ToString() == OkeOke.Net.Properties.Resources.EN_RandomReplay)
                {
                    return PlayMode.RandomReplay;
                }

            }

            return null;
        }
    }
}
