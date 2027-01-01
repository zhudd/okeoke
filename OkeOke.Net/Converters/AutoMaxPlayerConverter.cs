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

    [ValueConversion(typeof(Enum), typeof(string))]
    public class AutoMaxPlayerConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            string displayOption = null;

            if (value.GetType() == typeof(DisplayOption))
            {
                switch ((DisplayOption)value)
                {
                    case DisplayOption.None:
                        displayOption = OkeOke.Net.Properties.Resources.N_NotMaximizePlayer;
                        break;
                    case DisplayOption.Primary:
                        displayOption = OkeOke.Net.Properties.Resources.N_PrimaryDisplay;
                        break;
                    case DisplayOption.Secondary:
                        displayOption = OkeOke.Net.Properties.Resources.N_SecondaryDisplay;
                        break;
                }
            }

            return displayOption;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is string)
            {
                if (value.ToString() == OkeOke.Net.Properties.Resources.N_NotMaximizePlayer)
                {
                    return DisplayOption.None;
                }
                else if (value.ToString() == OkeOke.Net.Properties.Resources.N_PrimaryDisplay)
                {
                    return DisplayOption.Primary;
                }
                else if (value.ToString() == OkeOke.Net.Properties.Resources.N_SecondaryDisplay)
                {
                    return DisplayOption.Secondary;
                }

            }

            return null;
        }
    }
}
