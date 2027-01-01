using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;

namespace OkeOke.Net.Converters
{
   public class TotalSearchResultCountConverter : IMultiValueConverter
   {
      public static TotalSearchResultCountConverter Instance
      {
         get 
         {
            if (_instance == null)
               _instance = new TotalSearchResultCountConverter();

            return _instance; 
         }
      }
      static TotalSearchResultCountConverter _instance;

      public object Convert(object[] values, Type targetType, object parameter,
          System.Globalization.CultureInfo culture)
      {
         int totalFound = (int)values[0];
         int totalLoaded = (int)values[1];
         bool maxFound = (bool)values[2];
         if (!maxFound)
            return totalLoaded.ToString();

         if (totalFound > 0)
            return totalFound.ToString();
         else
            return totalLoaded.ToString();
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter,
          System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
