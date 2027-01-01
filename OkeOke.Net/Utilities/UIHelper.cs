using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Media;

namespace OkeOke.Net.Utilities
{
   class UIHelper
   {
      public static RenderTargetBitmap RenderBitmap(FrameworkElement element)
      {
         double topLeft = 0;
         double topRight = 0;

         int width = (int)element.ActualWidth;
         int height = (int)element.ActualHeight;

         if (width == 0)
            width = 100;

         if (height == 0)
            height = 100;

         double dpiX = 96; // this is the magic number
         double dpiY = 96; // this is the magic number

         PixelFormat pixelFormat = PixelFormats.Default;
         VisualBrush elementBrush = new VisualBrush(element);
         DrawingVisual visual = new DrawingVisual();
         DrawingContext dc = visual.RenderOpen();

         dc.DrawRectangle(elementBrush, null, new Rect(topLeft, topRight, width, height));
         dc.Close();

         RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, dpiX, dpiY, pixelFormat);

         bitmap.Render(visual);

         return bitmap;
      }
   }
}
