using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;
using OkeOke.Net.Controls;
using System.Threading;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{
   public class NextButtonEnabledConverter : IMultiValueConverter
   {
      public static NextButtonEnabledConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new NextButtonEnabledConverter();
            return _instance;
         }
      }
      private static NextButtonEnabledConverter _instance;

      public object Convert(object[] values, Type targetType, object parameter,
         System.Globalization.CultureInfo culture)
      {
         try
         {
            int start = (int)values[0];
            int end = (int)values[1];
            int total = (int)values[2];

            if (Search.Instance.SelectedSearchType.Key == SearchType.KTVNameSearch &&
               KTVNameSearchResult.Instance.MaxResultFound)
               return true;

            if (Search.Instance.SelectedSearchType.Key == SearchType.KTVQuickSearch &&
               KTVSearchResult.Instance.MaxResultFound)
               return true;

            if (end >= total)
               return false;
            else
               return true;
         }
         catch
         {
            return false;
         }
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter,
          System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
