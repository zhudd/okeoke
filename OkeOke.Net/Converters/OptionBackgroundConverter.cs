using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;

namespace OkeOke.Net.Converters
{
    [ValueConversion(typeof(bool), typeof(System.Windows.Visibility))]
   public class OptionBackgroundConverter : IValueConverter
    {
       //<LinearGradientBrush x:Key="MacLabelBackground" EndPoint="0.5,1" StartPoint="0.5,0">
       //     <GradientStop Color="#FF152133" Offset="1"/>
       //     <GradientStop Color="#FF88A9D9"/>
       // </LinearGradientBrush>
       private static LinearGradientBrush DefaultBrush
       {
          get 
          {
             if (_defaultBrush == null)
             {
                _defaultBrush = new LinearGradientBrush(Color.FromRgb(0x15, 0x21, 0x33), Color.FromRgb(0x88, 0xa9, 0xd9), 
                   new System.Windows.Point(0.5, 1), new System.Windows.Point(0.5, 0));
             }
             return _defaultBrush;
          }
       } static LinearGradientBrush _defaultBrush;

       //<LinearGradientBrush x:Key="MacLabelBackground" EndPoint="0.5,1" StartPoint="0.5,0">
       //     <GradientStop Color="#FF152133" Offset="1"/>
       //     <GradientStop Color="#FF7bd86e"/>
       // </LinearGradientBrush>
       private static LinearGradientBrush NoneDefaultBrush
       {
          get
          {
             if (_noneDefaultBrush == null)
             {
                //darkgreen
                //_noneDefaultBrush = new LinearGradientBrush(Color.FromRgb(0x15, 0x21, 0x33), Color.FromRgb(0x7b, 0xd8, 0x6e),
                //   new System.Windows.Point(0.5, 1), new System.Windows.Point(0.5, 0));

                //orange
                _noneDefaultBrush = new LinearGradientBrush(Color.FromRgb(0x7c, 0x4d, 0x08), Color.FromRgb(0xFF, 0xee, 0x00), 
                   new System.Windows.Point(0.5, 1), new System.Windows.Point(0.5, 0));
             }
             return _noneDefaultBrush;
          }
       } static LinearGradientBrush _noneDefaultBrush;

       public static OptionBackgroundConverter Instance { get { return _instance; } }
       private static OptionBackgroundConverter _instance = new OptionBackgroundConverter();

       public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
       {
          try
          {
             bool isDefault = true;
             switch (parameter.ToString())
             {
                case "SelectedNameLetterCount":
                case "SelectedSingerType":
                case "SelectedLanguage":
                case "SelectedTag":
                case "SelectedSingerTag":
                case "SelectedSinger":
                case "SelectedKTVType":
                   isDefault = (value == null);
                   break;
                //case "SelectedKTVType":
                //   isDefault = ((KTVType)value == OkeDBHelper.AllKTVType);
                //   break;
             }

             if (isDefault)
                return DefaultBrush;
             else
                return NoneDefaultBrush; 
          }
          catch
          {
             return DefaultBrush;
          }
       }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           throw new NotImplementedException();
        }
    }
}
