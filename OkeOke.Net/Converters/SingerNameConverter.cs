using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;
using OkeOke.Net.Controls;
using System.Threading;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Converters
{

   [ValueConversion(typeof(Guid), typeof(string))]
   public class SingerNameConverter : IValueConverter
   {
      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return string.Empty;

         string singerName = null;

         if (StaticAccessor.OkeDBAccessor != null)
         {
//#if DEBUG
//            LocalLog.WriteMessage(DateTime.Now.ToLongTimeString() +  " Locate singer enter");
//#endif
            Singer singer = null;
            Execute.OnUIThread(() =>
               {
                  singer = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, (Guid)value);
               });
            if (singer != null)
               singerName = singer.Name;
//#if DEBUG
//            LocalLog.WriteMessage(DateTime.Now.ToLongTimeString() + " Locate singer exit");
//#endif
         }

         if (!string.IsNullOrEmpty(singerName) && !StaticAccessor.Configuration.IsUINoneChinese)
         {
            singerName = ChineseConverter.Convert(singerName,
               StaticAccessor.Configuration.IsUITraditionalChinese ?
               ChineseConversionDirection.SimplifiedToTraditional :
               ChineseConversionDirection.TraditionalToSimplified);
         }

         return singerName;
      }

      int _keyLock = 0;
      Guid _singerID = Guid.Empty;
      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
#if DEBUG
         LocalLog.WriteMessage(DateTime.Now.ToLongTimeString() + "Convertback singer enter");
#endif
         try
         {
            if (0 == Interlocked.CompareExchange(ref _keyLock, 1, 0))
            {
               try
               {
                  if (string.IsNullOrEmpty((string)value))
                     return null;

                  Execute.OnUIThread(() =>
                  {
                     if (StaticAccessor.OkeDBAccessor != null)
                     {
                        Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, (string)value);

                        if (singer != null)
                           _singerID = singer.ID;
                        else
                        {
                           singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, (string)value);

                           if (singer != null)
                           {
                              _singerID = singer.ID;
                              singer = OkeDBHelper.CloneEntity(singer) as Singer;
                              if (StaticAccessor.Configuration.IsUITraditionalChinese)
                              {
                                 singer.Name = string.IsNullOrEmpty(singer.Name) ? singer.Name : singer.Name.ToTraditionalChinese();
                                 singer.Alias = string.IsNullOrEmpty(singer.Alias) ? singer.Alias : singer.Alias.ToTraditionalChinese();
                              }                              
                              singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
                              StaticAccessor.SubmitMyDBChanges();
                              StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();
                           }
                           else
                           {
                              singer = new Singer()
                              {
                                 ID = Guid.NewGuid(),
                                 Name = value.ToString(),
                                 Acronym = OkeOke.SDK.chs2py.ConvertToAcr(value.ToString()),
                                 Version = -1,
                              };
                              _singerID = singer.ID;
                              singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, true);
                              StaticAccessor.SubmitMyDBChanges();
                              StaticAccessor.OkeDBAccessor.TriggerSingerAddedRemovedEvent();

                              SingerDetailWindow window = new SingerDetailWindow(false);
                              window.SingerDetailsControl.Singer = singer;
                              window.ShowDialog();
                              StaticAccessor.SubmitMyDBChanges();
                           }
                        }
                     }
                  });
               }
               finally
               {
                  _keyLock = 0;
               }
            }
         }
         catch { }
#if DEBUG
         LocalLog.WriteMessage(DateTime.Now.ToLongTimeString() + "Convertback singer exit");
#endif
         return _singerID;
      }
   }
}
