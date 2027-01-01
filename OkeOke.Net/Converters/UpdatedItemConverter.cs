using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;

namespace OkeOke.Net.Converters
{
   public class UpdatedItemConverter : IMultiValueConverter
   {
      public object Convert(object[] values, Type targetType, object parameter,
          System.Globalization.CultureInfo culture)
      {
         bool isEqual = true;

         //if (values[0] is string)
         //{
         //   if (string.IsNullOrEmpty(values[0] as string))
         //   {
         //      isEqual = string.IsNullOrEmpty(values[1] as string);
         //   }
         //   else
         //   {
         //      isEqual = (values[0] as string).IsEqualInChinese(values[1] as string);
         //   }
         //}
         //else
         //{
         //      isEqual = string.Equals(string.Format("{0}", values[0]), string.Format("{0}", values[1]));
         //}

         isEqual = string.Equals(string.Format("{0}", values[0]), string.Format("{0}", values[1]));
          
         if (isEqual)
         {
            return null;
         }
         else
         {
            return string.Format("({0})", values[1]);
         }
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter,
          System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }
   }
}
