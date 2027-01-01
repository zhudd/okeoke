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
   public class QuickSearchOptionConverter : IValueConverter
   {
      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         string quickSearchOption = null;

         if (value.GetType() == typeof(QuickSearchOption))
         {
            switch ((QuickSearchOption)value)
            {
               case QuickSearchOption.ExactMatch:
                  quickSearchOption = OkeOke.Net.Properties.Resources.N_MatchWholeString;
                  break;
               case QuickSearchOption.MatchFromStart:
                  quickSearchOption = OkeOke.Net.Properties.Resources.N_MatchFromStart;
                  break;
               case QuickSearchOption.MatchAnySubstring:
                  quickSearchOption = OkeOke.Net.Properties.Resources.N_MatchAnySubstring;
                  break;
            }
         }

         return quickSearchOption;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value is string)
         {
            if (value.ToString() == OkeOke.Net.Properties.Resources.N_MatchWholeString)
            {
               return QuickSearchOption.ExactMatch;
            }
            else if (value.ToString() == OkeOke.Net.Properties.Resources.N_MatchFromStart)
            {
               return QuickSearchOption.MatchFromStart;
            }
            else if (value.ToString() == OkeOke.Net.Properties.Resources.N_MatchAnySubstring)
            {
               return QuickSearchOption.MatchAnySubstring;
            }
         }

         return null;
      }
   }
}
