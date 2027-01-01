using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Threading;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Controls;

namespace OkeOke.Net
{
   partial class KTVRoom
   {
      private WindowInteropHelper _interopHelper;

      public override void OnApplyTemplate()
      {
         base.OnApplyTemplate();

         _interopHelper = new WindowInteropHelper(this);
         AttachToVisualTree();
      }

      private void AttachToVisualTree()
      {
         // Resizers
         if (ResizeMode != ResizeMode.NoResize)
         {
            Path sResizer = PART_SResizer;// GetChildControl<Path>("PART_SResizer");
            if (sResizer != null)
            {
               sResizer.MouseDown += OnSizeSouth;
            }

            Path nResizer = PART_NResizer;// GetChildControl<Path>("PART_NResizer");
            if (nResizer != null)
            {
               nResizer.MouseDown += OnSizeNorth;
            }

            Path eResizer = PART_EResizer;// GetChildControl<Path>("PART_EResizer");
            if (eResizer != null)
            {
               eResizer.MouseDown += OnSizeEast;
            }

            Path wResizer = PART_WResizer;// GetChildControl<Path>("PART_WResizer");
            if (wResizer != null)
            {
               wResizer.MouseDown += OnSizeWest;
            }

            Rectangle seResizer = PART_SEResizer;// GetChildControl<Rectangle>("PART_SEResizer");
            if (seResizer != null)
            {
               seResizer.MouseDown += OnSizeSouthEast;
            }

            Rectangle swResizer = PART_SWResizer;// GetChildControl<Rectangle>("PART_SWResizer");
            if (swResizer != null)
            {
               swResizer.MouseDown += OnSizeSouthWest;
            }

            Rectangle neResizer = PART_NEResizer;// GetChildControl<Rectangle>("PART_NEResizer");
            if (neResizer != null)
            {
               neResizer.MouseDown += OnSizeNorthEast;
            }

            Rectangle nwResizer = PART_NWResizer;// GetChildControl<Rectangle>("PART_NWResizer");
            if (nwResizer != null)
            {
               nwResizer.MouseDown += OnSizeNorthWest;
            }
         }
      }

      protected T GetChildControl<T>(string ctrlName) where T : DependencyObject
      {
         T ctrl = GetTemplateChild(ctrlName) as T;
         return ctrl;
      }

      #region Sizing Event Handlers

      private void OnSizeSouth(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.South);
      }

      private void OnSizeNorth(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.North);
      }

      private void OnSizeEast(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.East);
      }

      private void OnSizeWest(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.West);
      }

      private void OnSizeNorthWest(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.NorthWest);
      }

      private void OnSizeNorthEast(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.NorthEast);
      }

      private void OnSizeSouthEast(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.SouthEast);
      }

      private void OnSizeSouthWest(object sender, MouseButtonEventArgs e)
      {
         DragSize(_interopHelper.Handle, SizingAction.SouthWest);
      }

      #endregion

      #region P/Invoke and Helper Method

      public enum SizingAction
      {
         North = 3,
         South = 6,
         East = 2,
         West = 1,
         NorthEast = 5,
         NorthWest = 4,
         SouthEast = 8,
         SouthWest = 7
      }

      private const int SC_SIZE = 0xF000;
      private const int WM_SYSCOMMAND = 0x112;

      [DllImport("user32.dll", CharSet = CharSet.Auto)]
      private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam,
                                               IntPtr lParam);

      [DllImport("user32")]
      private static extern Boolean MoveWindow(
         IntPtr hWnd,
         Int32 x, Int32 y,
         Int32 nWidth, Int32 nHeight, Boolean bRepaint);

      private void DragSize(IntPtr handle, SizingAction sizingAction)
      {
         if (Mouse.LeftButton == MouseButtonState.Pressed)
         {
            SendMessage(handle, WM_SYSCOMMAND, (IntPtr)(SC_SIZE + sizingAction), IntPtr.Zero);
            SendMessage(handle, 514, IntPtr.Zero, IntPtr.Zero);
         }
      }

      #endregion
   }
}