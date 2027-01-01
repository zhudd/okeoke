using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Windows.Data;
using System.Globalization;

namespace OkeOke.Net.Converters
{
    public sealed class ListViewRowBackgroundConverter : IValueConverter
    {
    //        <LinearGradientBrush x:Key="horizontalLineColor1" EndPoint="0.494,0.081" StartPoint="0.494,1.083">
    //    <GradientStop Color="#FF6495C3" Offset="0"/>
    //    <GradientStop Color="#FFFBFBFB" Offset="1"/>
    //</LinearGradientBrush>

    //<LinearGradientBrush x:Key="horizontalLineColor2" EndPoint="0.5,0.229" StartPoint="0.482,0.938">
    //    <GradientStop Color="#FF73B571" Offset="0"/>
    //    <GradientStop Color="#FFBCE0C3" Offset="1"/>
    //</LinearGradientBrush>

        private static LinearGradientBrush _brush1;
        private static LinearGradientBrush _brush2;

        static ListViewRowBackgroundConverter()
        {
            _brush1 = new LinearGradientBrush();
            _brush1.StartPoint = new Point(0.494, 1.083);
            _brush1.EndPoint = new Point(0.494, 0.081);
            _brush1.GradientStops.Add(new GradientStop(Color.FromRgb(165, 214, 228), 0));
            _brush1.GradientStops.Add(new GradientStop(Color.FromRgb(251, 251, 251), 1));

             _brush2 = new LinearGradientBrush();
             _brush2.StartPoint = new Point(0.494, 1.083);
             _brush2.EndPoint = new Point(0.494, 0.081);
            //_brush2.StartPoint = new Point(0.482,0.938);
            //_brush2.EndPoint = new Point(0.5,0.229);
            _brush2.GradientStops.Add(new GradientStop(Color.FromRgb(170, 200, 170), 0));
            _brush2.GradientStops.Add(new GradientStop(Color.FromRgb(251, 251, 251), 1));
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            ListView listView = ItemsControl.ItemsControlFromItemContainer((DependencyObject)value) as ListView;
            int index = listView.ItemContainerGenerator.IndexFromContainer((DependencyObject)value);
            if (index % 2 == 0)
                return _brush1;//Brushes.AliceBlue;
            else
                return _brush2; //Brushes.WhiteSmoke;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    } 
}
