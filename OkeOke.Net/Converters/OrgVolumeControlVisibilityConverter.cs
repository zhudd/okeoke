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

   //[ValueConversion(typeof(Configuration), typeof(Visibility))]
   public class OrgVolumeControlVisibilityConverter : IMultiValueConverter// : IValueConverter
   {
      public static OrgVolumeControlVisibilityConverter Instance
      {
         get
         {
            if (_instance == null) _instance = new OrgVolumeControlVisibilityConverter();
            return _instance;
         }
      }
      private static OrgVolumeControlVisibilityConverter _instance;

      public object Convert(object[] values, Type targetType, object parameter,
         System.Globalization.CultureInfo culture)
      {
         try
         {
            bool smoothSwitch = !(bool)(values[0]);
            bool streamPlay = (bool)(values[1]);
            PlayMode mode = (PlayMode)(values[2]);
            bool isPlayingOrg = (bool)(values[3]);

            if (!smoothSwitch ||
               streamPlay ||
               mode != PlayMode.Karaoke || 
               isPlayingOrg)
               return Visibility.Collapsed;
            else
               return Visibility.Visible;
         }
         catch 
         {
            return Visibility.Collapsed;
         }
      }

      public object[] ConvertBack(object value, Type[] targetTypes, object parameter,
          System.Globalization.CultureInfo culture)
      {
         throw new NotImplementedException();
      }

      //public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      //{
      //   Configuration config = value as Configuration;
      //   if (config == null)
      //      return Visibility.Collapsed;
      //   else
      //   {
      //      if (config.DisableSmoothAudioSwitch || config.UseStreamPlayServer)
      //         return Visibility.Collapsed;
      //      else
      //         return Visibility.Visible;
      //   }
      //}

      //public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      //{
      //   throw new NotImplementedException();
      //}
   }
}
