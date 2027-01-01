using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace OkeOke.Net
{
   static class Win32
   {
      [StructLayout(LayoutKind.Sequential)]
      public struct POINT
      {
         public int X;
         public int Y;

         public POINT(int x, int y)
         {
            this.X = x;
            this.Y = y;
         }
         public POINT(Point pt)
         {
            X = Convert.ToInt32(pt.X);
            Y = Convert.ToInt32(pt.Y);
         }
      };

      [DllImport("user32.dll")]
      internal static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

      [DllImport("user32.dll")]
      internal static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

      public static Int32 GWL_EXSTYLE = -20;
      public static Int32 WS_EX_LAYERED = 0x00080000;
      public static Int32 WS_EX_TRANSPARENT = 0x00000020;


      [DllImport("user32.dll", CharSet = CharSet.Auto)]
      public static extern bool GetCursorPos(out POINT pt);

      [DllImport("user32.dll", CharSet = CharSet.Auto)]
      public static extern Int32 GetWindowLong(IntPtr hWnd, Int32 nIndex);

      [DllImport("user32.dll", CharSet = CharSet.Auto)]
      public static extern Int32 SetWindowLong(IntPtr hWnd, Int32 nIndex, Int32 newVal);

      public static Point CorrectGetPosition(Visual relativeTo)
      {
         POINT w32Mouse = new POINT();
         GetCursorPos(out w32Mouse);
         return relativeTo.PointFromScreen(new Point(w32Mouse.X, w32Mouse.Y));
      }
    };
}
