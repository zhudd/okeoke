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
   public class NameLetterCountConverter : IValueConverter
    {
       static public NameLetterCountConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new NameLetterCountConverter();
             return _instance;
          }
       }
       static private NameLetterCountConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value == null)
               return Properties.Resources.N_LetterCount;

            switch ((int)value)
            {
               case 1:
                  return Properties.Resources.N_Letter1;
               case 2:
                  return Properties.Resources.N_Letter2;
               case 3:
                  return Properties.Resources.N_Letter3;
               case 4:
                  return Properties.Resources.N_Letter4;
               case 5:
                  return Properties.Resources.N_Letter5;
               case 6:
                  return Properties.Resources.N_Letter6;
               case 7:
                  return Properties.Resources.N_Letter7;
               case 8:
                  return Properties.Resources.N_Letter8;
               case 9:
                  return Properties.Resources.N_Letter8More;
            }

            return Properties.Resources.N_LetterCount;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
