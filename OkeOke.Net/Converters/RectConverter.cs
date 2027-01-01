using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Drawing;
using System.Windows.Media;
using System.Windows;

namespace OkeOke.Net.Converters
{
   public class RectConverter : IMultiValueConverter
   {
      public static RectConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new RectConverter();
            return _instance;
         }
      }
      private static RectConverter _instance;

      #region IMultiValueConverter Members

      public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         try
         {
            Rect rect = new Rect();
            double param = 0;
            double width = 0;
            double height = 0;
            try
            {
               param = System.Convert.ToDouble(parameter);
            }
            catch { }

            try
            {
               width = System.Convert.ToDouble(values[0]);
            }
            catch { }

            try
            {
               height = System.Convert.ToDouble(values[1]);
            }
            catch { }

            rect.Width = width + param * 2;
            rect.Height = height + param * 2;
            rect.X = 5 - param;
            rect.Y = 5 - param;

            return rect;
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            return new Rect(0, 0, 0, 0);
         }
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }

      #endregion
   }
}
