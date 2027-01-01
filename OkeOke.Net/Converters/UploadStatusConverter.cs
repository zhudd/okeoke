using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(UploadItem), typeof(string))]
   public class UploadStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           UploadStatus status = (UploadStatus)value;

           switch (status)
           {
              case UploadStatus.Failed:
                 return Properties.Resources.N_Failed;
              case UploadStatus.Finished:
                 return Properties.Resources.N_Finished;
              case UploadStatus.Pending:
                 return Properties.Resources.N_Pending;
              case UploadStatus.Uploading:
                 return Properties.Resources.N_Uploading;
           }

           return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
