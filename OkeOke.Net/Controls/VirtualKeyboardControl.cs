using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace OkeOke.Net.Controls
{
   public class VirtualKeyboardControl : UserControl
   {
      /// <summary>
      /// any char input 0-9, a-z, space
      /// </summary>
      public static RoutedUICommand CharButtonPressedCommand = new RoutedUICommand("Char", "Char", typeof(Button));

      public static RoutedUICommand DeleteButtonPressedCommand = new RoutedUICommand("Delete", "Delete", typeof(Button),
          new InputGestureCollection(new KeyGesture[] { new KeyGesture(Key.Delete), new KeyGesture(Key.Back) }));

      public static RoutedUICommand EnterButtonPressedCommand = new RoutedUICommand("Enter", "Enter", typeof(Button),
          new InputGestureCollection(new KeyGesture[] { new KeyGesture(Key.Enter) }));

      public static RoutedUICommand ClearButtonPressedCommand = new RoutedUICommand("Clear", "Clear", typeof(Button),
                  new InputGestureCollection(new KeyGesture[] { new KeyGesture(Key.Clear) }));

      public static RoutedUICommand SpaceButtonPressedCommand = new RoutedUICommand("Space", "Space", typeof(Button),
                 new InputGestureCollection(new KeyGesture[] { new KeyGesture(Key.Space) }));

      public VirtualKeyboardControl()
      {
         this.Loaded += new RoutedEventHandler(VirtualKeyboardControl_Loaded);

         this.LostFocus += new RoutedEventHandler(VirtualKeyboardControl_LostFocus);
      }

      void VirtualKeyboardControl_LostFocus(object sender, RoutedEventArgs e)
      {
         
      }

      void VirtualKeyboardControl_Loaded(object sender, RoutedEventArgs e)
      {
         SetFontSize(this);
      }

      private void SetFontSize(DependencyObject element)
      {
         if (element is TextBlock)
         {
            (element as TextBlock).FontSize = StaticAccessor.Configuration.FontSize;
         }
         else if (element is Button)
         {
            (element as Button).FontSize = StaticAccessor.Configuration.FontSize;
         }

         int count = VisualTreeHelper.GetChildrenCount(element);
         for (int i = 0; i < count; i++)
         {
            DependencyObject e2 = VisualTreeHelper.GetChild(element, i);
            SetFontSize(e2);
         }
      }
   }
}