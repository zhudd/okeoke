using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Controls;
using System.Windows;
using OkeOke.Common.Data;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{
   public class MultiSingerNameConverter : IMultiValueConverter
   {
      public static MultiSingerNameConverter Instance { get { return _instance; } }
      private static MultiSingerNameConverter _instance = new MultiSingerNameConverter();

      public object Convert(
         object[] values,
         Type targetType,
         object parameter,
         CultureInfo culture)
      {
     
         try
         {
            StringBuilder names = new StringBuilder();
            Guid singerID = (Guid)values[0];
            Guid ktvID = (Guid)values[1];

            names.Append(GetName(singerID));
            List<Guid> singerIDs;
            if (StaticAccessor.OkeDBAccessor.SongWithMultiSingerMapping != null &&
               StaticAccessor.OkeDBAccessor.SongWithMultiSingerMapping.TryGetValue(ktvID, out singerIDs))
            {
               singerIDs.Except(new Guid[] { singerID }).ToList().ForEach(id => names.Append(string.Format(", {0}", GetName(id))));
            }

            string output = names.ToString();

            if (!string.IsNullOrEmpty(output) && !StaticAccessor.Configuration.IsUINoneChinese)
            {
               output = ChineseConverter.Convert(output,
                  StaticAccessor.Configuration.IsUITraditionalChinese ?
                  ChineseConversionDirection.SimplifiedToTraditional :
                  ChineseConversionDirection.TraditionalToSimplified);
            }

            return output.Trim(',');
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         return string.Empty;
      }

      public object[] ConvertBack(
          object value,
          Type[] targetTypes,
          object parameter,
          CultureInfo culture)
      {
         throw new NotImplementedException();
      }

      string GetName(Guid singerID)
      {
         string singerName = null;

         if (StaticAccessor.OkeDBAccessor != null)
         {
            Singer singer = null;
            Execute.OnUIThread(() =>
            {
               singer = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, singerID);
               if (singer != null)
                  singerName = singer.Name;
            });
         }

         return singerName;
      }
   }
}