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
   public class PopupVisibilityConverter : IMultiValueConverter
   {
      public object Convert(
         object[] values,
         Type targetType,
         object parameter,
         CultureInfo culture)
      {         
         try
         {
            if (parameter == null &&
                  StaticAccessor.Configuration.ClickOpenPopupMenu &&
                  (bool)values[0])
               return false;

            if (values[2] is ContentPresenter &&
               (values[2] as ContentPresenter).Content != null)
            {
               

               return (bool)values[0];// || (values[1] as Popup).IsMouseOver;
            }
            else
            {
               return false;
            }
         }
         catch
         {
            return false;
         }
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