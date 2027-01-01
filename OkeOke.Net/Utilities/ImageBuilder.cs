using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;

namespace OkeOke.Net.Utilities
{
   class ImageBuilder
   {
      public static BitmapImage BuildImage(string imageName)
      {
         try
         {
            BitmapImage bmImage = new BitmapImage();
            bmImage.BeginInit();
            bmImage.UriSource = new Uri(string.Format("pack://application:,,,/Themes/images/{0}.png", imageName), UriKind.Absolute);
            bmImage.EndInit();
            return bmImage;
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }
   }
}
