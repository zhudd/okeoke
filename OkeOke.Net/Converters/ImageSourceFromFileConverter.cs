using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
   public class ImageSourceFromFileConverter : IValueConverter
    {
       static public ImageSourceFromFileConverter Instance
       {
          get 
          {
             if (_instance == null)
                _instance = new ImageSourceFromFileConverter();
             return _instance;
          }
       }
       static private ImageSourceFromFileConverter _instance;

        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
           try 
           {
              string imageFile = System.IO.Path.GetFullPath(value.ToString());
              var uriSource = new Uri(imageFile);
              return new System.Windows.Media.Imaging.BitmapImage(uriSource); 
           }
           catch { return null; }
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
