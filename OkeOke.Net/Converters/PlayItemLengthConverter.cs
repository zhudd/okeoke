using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(PlayItem), typeof(string))]
    public class PlayItemLengthConverter : IValueConverter
    {
       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          //PlayItem playItem = value as PlayItem;
          //if (playItem.MyPerformance != null)
          //{
          //    return playItem.MyPerformance.Length == null ? string.Empty : ConvertTimeValue(playItem.MyPerformance.Length.Value);
          //}
          //else if(playItem.KTV != null)
          //{
          //    return playItem.KTV.Length == null ? string.Empty : ConvertTimeValue(playItem.KTV.Length.Value);
          //}
          //else if (playItem.MediaClip != null)
          //{
          //    return playItem.MediaClip.Length == null ? string.Empty : ConvertTimeValue(playItem.MediaClip.Length.Value);
          //}

          if ((double)value != 0)
             return ConvertTimeValue((double)value);
          else
             return string.Empty;
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }

        private string ConvertTimeValue(double time)
        {
            string timeString = string.Empty;

            try
            {
               TimeSpan ts = new TimeSpan(System.Convert.ToInt64(time * 1e7));

               if (time >= 3600)
               {
                  timeString = string.Format("{0}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds);

               }
               else
               {
                  timeString = string.Format("{0}:{1:00}", ts.Minutes, ts.Seconds);
               }
            }
            catch 
            {
               timeString = "99:99:99";
            }

            return timeString;
        }
    }
}
