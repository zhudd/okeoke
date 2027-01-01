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
    public class PlayItemKTVNameConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            PlayItem playItem = value as PlayItem;
            string name = string.Empty;

            if (playItem == null)
               return name;

            try
            {
               if (playItem.MyPerformance != null)
               {
                  //get KTV
                  KTV ktv = StaticAccessor.OkeDBAccessor.GetKTVofMyPerform(playItem.MyPerformance);

                  if (ktv != null)
                     name = ktv.SongName;
                  else
                     name = System.IO.Path.GetFileNameWithoutExtension(playItem.MyPerformance.Path);
               }
               else if (playItem.KTV != null)
               {
                  try
                  {
                     name = playItem.KTV.SongName;
                  }
                  catch (Exception ex1)
                  {
                     ex1 = new Exception("playItem.KTV.SongName failed,  playItem.KTV == null ? " + (playItem.KTV == null).ToString(), ex1);
                     ExceptionHandler.HandleException(ex1);
                  }
               }
               else if (playItem.MediaClip != null)
               {
                  try
                  {
                     name = playItem.MediaClip.Name;
                  }
                  catch (Exception ex1)
                  {
                     try
                     {
                        ex1 = new Exception("playItem.MediaClip.Name failed,  playItem.MediaClip == null ? " + (playItem.MediaClip == null).ToString(), ex1);
                     }
                     catch { }
                     ExceptionHandler.HandleException(ex1);
                  }
               }

               name = (string)ConvertersHolder.ChineseNameConverter.Convert(name, typeof(string), null, null);
            }
            catch (Exception ex)
            {  
               ExceptionHandler.HandleException(ex);
            }

            return name;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
