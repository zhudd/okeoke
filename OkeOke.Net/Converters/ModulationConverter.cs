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
   public class ModulationConverter : IValueConverter
   {
      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         string modulationOption = null;

         if (value.GetType() == typeof(Modulation))
         {
            switch ((Modulation)value)
            {
               case Modulation.Sinusoidal:
                  modulationOption = OkeOke.Net.Properties.Resources.N_Sinusoidal;
                  break;
               case Modulation.Triangular:
                  modulationOption = OkeOke.Net.Properties.Resources.N_Triangular;
                  break;
            }
         }

         return modulationOption;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value is string)
         {
            if (value.ToString() == OkeOke.Net.Properties.Resources.N_Sinusoidal)
            {
               return Modulation.Sinusoidal;
            }
            else if (value.ToString() == OkeOke.Net.Properties.Resources.N_Triangular)
            {
               return Modulation.Triangular;
            }
         }

         return null;
      }
   }
}
