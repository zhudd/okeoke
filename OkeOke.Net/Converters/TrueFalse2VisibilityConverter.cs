using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Controls;
using System.Windows;

namespace OkeOke.Net.Converters
{
   public class TrueFalse2VisibilityConverter : IMultiValueConverter
   {
      public static TrueFalse2VisibilityConverter Instance { get { return _instance; } }
      private static TrueFalse2VisibilityConverter _instance = new TrueFalse2VisibilityConverter();

      public object Convert(
         object[] values,
         Type targetType,
         object parameter,
         CultureInfo culture)
      {
     
         try
         {
            if (values[0] == null || values[1] == null || values[0].GetType() != typeof(bool) && values[1].GetType() != typeof(bool))
            {
               return Visibility.Hidden;
            }
            else if ((bool)values[0] && !(bool)values[1])
            {
               return Visibility.Visible; 
            }
            else
            {
               return Visibility.Hidden;
            }
         }
         catch
         {            
         }

         return Visibility.Hidden;
      }

      public object[] ConvertBack(
          object value,
          Type[] targetTypes,
          object parameter,
          CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}