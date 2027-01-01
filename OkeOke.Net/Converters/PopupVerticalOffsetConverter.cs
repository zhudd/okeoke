using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Controls;

namespace OkeOke.Net.Converters
{
   public class PopupVerticalOffsetConverter : IValueConverter
   {
      public static PopupVerticalOffsetConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new PopupVerticalOffsetConverter();
            return _instance;
         }
      }
      private static PopupVerticalOffsetConverter _instance;

      public object Convert(
         object value,
         Type targetType,
         object parameter,
         CultureInfo culture)
      {
         if ((PlacementMode)value == PlacementMode.Bottom)
            return -2;
         else
            return 2;
      }

      public object ConvertBack(
          object value,
          Type targetType,
          object parameter,
          CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}