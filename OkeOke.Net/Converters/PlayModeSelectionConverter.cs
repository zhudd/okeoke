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
   public class PlayModeSelectionConverter : IMultiValueConverter
   {
      public static PlayModeSelectionConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new PlayModeSelectionConverter();
            return _instance;
         }
      }
      private static PlayModeSelectionConverter _instance;

      public object Convert(object[] values, Type targetType, object parameter,
         System.Globalization.CultureInfo culture)
      {
         try
         {
            return (PlayMode)values[0] == (PlayMode)PlayModeConverter.Instance.ConvertBack(values[1], null, null, null);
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
