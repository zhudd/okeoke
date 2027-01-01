using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;
using System.Windows.Markup;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(string))]
   public class DeinterlaceSetting2ToolTipConverter : IValueConverter
   {
      public static DeinterlaceSetting2ToolTipConverter Instance { get { return _instance; } }
      private static DeinterlaceSetting2ToolTipConverter _instance = new DeinterlaceSetting2ToolTipConverter();

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null ||
            string.IsNullOrEmpty(value.ToString()))
            return Properties.Resources.N_None;
         else
         {
            switch (value.ToString())
            {
               case "yadif  normal":
                  return "Yet another deinterlacing filter";
               case "yadif double framerate":
                  return "Yet another deinterlacing filter (double framerate)";
               case "kerndeint":
                  return "Donald Graft’s adaptive kernel deinterlacer. Deinterlaces parts of a video if a configurable threshold is exceeded.";
               case "linear blend":
                  return "Linear blend deinterlacing filter that deinterlaces the given block by filtering all lines with a (1 2 1) filter.";
               case "lowpass5":
                  return "Vertically applied FIR lowpass deinterlacing filter that deinterlaces the given block by filtering all lines with a (-1 2 6 2 -1) filter.";
            }
         }

         return string.Empty;         
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
