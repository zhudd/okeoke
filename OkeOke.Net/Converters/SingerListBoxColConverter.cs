using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Controls.Primitives;
using System.Windows;

namespace OkeOke.Net.Converters
{
   public class SingerListBoxColConverter : IValueConverter
   {
      public static int ImageMinWidth = 120;
      public static int ImageMaxColumns = 8;

      //private static int ImageMinHeight = 183;
      //private static int ImageMaxRows = 3;

      static public SingerListBoxColConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new SingerListBoxColConverter();
            return _instance;
         }
      }
      static private SingerListBoxColConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         FrameworkElement grid = (FrameworkElement)value;
         if (grid == null)
            return 2;

         if (!grid.IsLoaded)
            return 2;

         //int rows = System.Convert.ToInt32(grid.ActualHeight) / ImageMinHeight;
         //if (rows > ImageMaxRows)
         //   rows = ImageMaxRows;

         int cols = System.Convert.ToInt32(grid.ActualWidth) / ImageMinWidth;
        
         if (cols > ImageMaxColumns)
            cols = ImageMaxColumns;

         return cols;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
