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
   public class VirtualKeyboardPanel : UserControl
   {
      public const string VKeyboardAction = "vKeyboardAction";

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

      public VirtualKeyboardPanel()
      {
         this.PreviewLostKeyboardFocus += new KeyboardFocusChangedEventHandler(VirtualKeyboardPanel_PreviewLostKeyboardFocus);
      }

      void VirtualKeyboardPanel_PreviewLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
      {
         bool quit = true;
         DependencyObject control = e.NewFocus as DependencyObject;
         while (control != null)
         {
            if (control is ComboBoxItem)
            {
               control = ItemsControl.ItemsControlFromItemContainer(control);
            }
            else
            {
               control = VisualTreeHelper.GetParent(control);
            }
            if (control == CurrentKeyboard)
            {
               quit = false;
               break;
            }
         }

         if (quit)
         {
            OnHostUnFocused(m_client, null);
         }
      }

      public override void OnApplyTemplate()
      {
         base.OnApplyTemplate();

         AddHandWriting();
      }

      static VirtualKeyboardPanel()
      {
         DefaultStyleKeyProperty.OverrideMetadata(typeof(VirtualKeyboardPanel), new FrameworkPropertyMetadata(typeof(VirtualKeyboardPanel)));

         CommandBinding bChar = new CommandBinding(CharButtonPressedCommand, ExecutedButtonPressedCommand);
         CommandBinding bEnter = new CommandBinding(EnterButtonPressedCommand, ExecutedButtonPressedCommand);
         CommandBinding bClear = new CommandBinding(ClearButtonPressedCommand, ExecutedButtonPressedCommand);
         CommandBinding bDelete = new CommandBinding(DeleteButtonPressedCommand, ExecutedButtonPressedCommand);
         CommandBinding bSpace = new CommandBinding(SpaceButtonPressedCommand, ExecutedButtonPressedCommand);

         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardPanel), bChar);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardPanel), bEnter);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardPanel), bClear);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardPanel), bDelete);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardPanel), bSpace);
      }

      static void ExecutedButtonPressedCommand(object s, ExecutedRoutedEventArgs e)
      {
         VirtualKeyboardPanel kbd = s as VirtualKeyboardPanel;
         if (kbd != null)
         {
            if (e.Command == CharButtonPressedCommand)
            {
               DependencyObject content = (e.OriginalSource as Button).Content as DependencyObject;
               while (content != null && 
                  !(content is TextBlock) &&
                  !(content is StackPanel))
                  content = VisualTreeHelper.GetChild(content, 0);
               if (content is TextBlock)
               {
                  kbd.Input += (content as TextBlock).Text;
               }
               else if (content is StackPanel)
               {
                  string py = ((content as StackPanel).Children[1] as TextBlock).Text;
                  if (StaticAccessor.Configuration.UseKyeboardTaiwanQWER)
                     py = OkeOke.SDK.PinYinHelper.MapZhuYin(py);
                  if (StaticAccessor.Configuration.UseKyeboardVietnameseQWER)
                  {
                     bool canToned = false;
                     if (!string.IsNullOrEmpty(kbd.Input))
                     {
                        string tone = ((content as StackPanel).Children[0] as TextBlock).Text;
                        string lastChar = kbd.Input.Last().ToString();
                        string tonedChar = OkeOke.SDK.VietnameseHelper.GetToneMarkedChar(lastChar, tone);
                        if (tonedChar != null)
                        {
                           kbd.Input = kbd.Input.Substring(0, kbd.Input.Length - 1) + tonedChar;
                           canToned = true;
                        }
                     }

                     if (!canToned)
                     {
                        if (string.IsNullOrEmpty(py))
                           py = ((content as StackPanel).Children[0] as TextBlock).Text;
                        kbd.Input += py;
                     }
                  }
                  else
                  {
                     if (string.IsNullOrEmpty(py))
                        py = ((content as StackPanel).Children[0] as TextBlock).Text;
                     kbd.Input += py;
                  }
               }
            }
            else if (e.Command == ClearButtonPressedCommand)
            {
               kbd.Input = string.Empty;
            }
            else if (e.Command == EnterButtonPressedCommand)
            {
               //kbd.Input = default(string);
               //kbd.RaiseHideEvent();
               OnHostUnFocused(kbd.m_client, null);
            }
            else if (e.Command == DeleteButtonPressedCommand)
            {
               kbd.Input = !string.IsNullOrEmpty(kbd.Input) ? kbd.Input.Substring(0, kbd.Input.Length - 1) : string.Empty;
            }
            else if (e.Command == SpaceButtonPressedCommand)
            {
               kbd.Input += " ";
            }
            else
            {
               throw (new NotImplementedException());
            }
         }
      }

      public string Input
      {
         get { return (string)GetValue(InputProperty); }
         private set { SetValue(InputPropertyKey, value); }
      }

      private static readonly DependencyPropertyKey InputPropertyKey =
          DependencyProperty.RegisterReadOnly("Input", typeof(string), typeof(VirtualKeyboardPanel), new UIPropertyMetadata(default(string)));
      public static readonly DependencyProperty InputProperty = InputPropertyKey.DependencyProperty;

      #region events
      public static readonly RoutedEvent DisableEvent = EventManager.RegisterRoutedEvent("Disable Virtual Keyboard", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(VirtualKeyboardPanel));

      public event RoutedEventHandler Disable
      {
         add { AddHandler(DisableEvent, value); }
         remove { RemoveHandler(DisableEvent, value); }
      }

      void RaiseDisableEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(VirtualKeyboardPanel.DisableEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent EnterEvent = EventManager.RegisterRoutedEvent("Enter", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(VirtualKeyboardPanel));
      public static readonly RoutedEvent HideEvent = EventManager.RegisterRoutedEvent("Hide", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(VirtualKeyboardPanel));

      public event RoutedEventHandler Enter
      {
         add { AddHandler(EnterEvent, value); }
         remove { RemoveHandler(EnterEvent, value); }
      }

      public event RoutedEventHandler Hide
      {
         add { AddHandler(HideEvent, value); }
         remove { RemoveHandler(HideEvent, value); }
      }

      void RaiseEnterEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(VirtualKeyboardPanel.EnterEvent);
         RaiseEvent(newEventArgs);
      }

      void RaiseHideEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(VirtualKeyboardPanel.HideEvent);
         RaiseEvent(newEventArgs);
      }
      #endregion

      public static bool GetAttachVirtualKeyboard(DependencyObject obj)
      {
         return (bool)obj.GetValue(AttachVirtualKeyboardProperty);
      }

      public static void SetAttachVirtualKeyboard(DependencyObject obj, bool value)
      {
         obj.SetValue(AttachVirtualKeyboardProperty, value);
      }

      public static readonly DependencyProperty AttachVirtualKeyboardProperty =
          DependencyProperty.RegisterAttached("AttachVirtualKeyboard", typeof(bool), typeof(VirtualKeyboardPanel), new UIPropertyMetadata(default(bool), AttachVirtualKeyboardPropertyChanged));

      static void AttachVirtualKeyboardPropertyChanged(DependencyObject s, DependencyPropertyChangedEventArgs e)
      {
         if (s is TextBoxBase)
         {
            TextBoxBase control = s as TextBoxBase;
            if ((bool)e.NewValue)
            {
               control.AddHandler(TextBoxBase.GotFocusEvent, new RoutedEventHandler(OnHostFocused), true);
               control.AddHandler(TextBoxBase.PreviewLostKeyboardFocusEvent, new RoutedEventHandler(OnPreviewLostKeyboardFocusEvent), true);
               //control.AddHandler(TextBoxBase.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused), true);
            }
            else
            {
               control.RemoveHandler(TextBoxBase.GotFocusEvent, new RoutedEventHandler(OnHostFocused));
               control.RemoveHandler(TextBoxBase.PreviewLostKeyboardFocusEvent, new RoutedEventHandler(OnPreviewLostKeyboardFocusEvent));
               //control.RemoveHandler(TextBoxBase.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused));
            }
         }
         else if (s is AutoCompleteBox)
         {
            AutoCompleteBox control = s as AutoCompleteBox;
            if ((bool)e.NewValue)
            {
               control.AddHandler(AutoCompleteBox.GotFocusEvent, new RoutedEventHandler(OnHostFocused), true);
               control.AddHandler(AutoCompleteBox.PreviewLostKeyboardFocusEvent, new RoutedEventHandler(OnPreviewLostKeyboardFocusEvent), true);
               //control.AddHandler(AutoCompleteBox.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused), true);
            }
            else
            {
               control.RemoveHandler(AutoCompleteBox.GotFocusEvent, new RoutedEventHandler(OnHostFocused));
               control.RemoveHandler(AutoCompleteBox.PreviewLostKeyboardFocusEvent, new RoutedEventHandler(OnPreviewLostKeyboardFocusEvent));
               //control.RemoveHandler(AutoCompleteBox.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused));
            }
         }
      }

      static void OnHostFocused(object s, RoutedEventArgs e)
      {
         if (s is TextBox)
         {
            TextBox tb = s as TextBox;

            if (tb == null)
               return;

            if (CurrentKeyboard == null)
            {
               CurrentKeyboard = new VirtualKeyboardPanel();

               //this is disabled to let the main app to close this window
               //tb.Unloaded += new RoutedEventHandler(tb_Unloaded);

               CurrentKeyboard.HookToHandle((HwndSource)PresentationSource.FromVisual(tb));
            }
            CurrentKeyboard.SetValue(VirtualKeyboardPanel.InputPropertyKey, tb.Text);
            Binding b = new Binding();
            b.Source = CurrentKeyboard;
            b.Path = new PropertyPath(VirtualKeyboardPanel.InputProperty);
            b.Mode = BindingMode.OneWay;
            tb.SetBinding(TextBox.TextProperty, b);
            CurrentKeyboard.Client = tb;
         }
         else if (s is AutoCompleteBox)
         {
            AutoCompleteBox tb = s as AutoCompleteBox;

            if (tb == null)
               return;

            if (CurrentKeyboard == null)
            {
               CurrentKeyboard = new VirtualKeyboardPanel();

               //this is disabled to let the main app to close this window
               //tb.Unloaded += new RoutedEventHandler(tb_Unloaded);

               CurrentKeyboard.HookToHandle((HwndSource)PresentationSource.FromVisual(tb));
            }
            CurrentKeyboard.SetValue(VirtualKeyboardPanel.InputPropertyKey, tb.Text);
            Binding b = new Binding();
            b.Source = CurrentKeyboard;
            b.Path = new PropertyPath(VirtualKeyboardPanel.InputProperty);
            b.Mode = BindingMode.OneWay;
            tb.SetBinding(AutoCompleteBox.TextProperty, b);
            CurrentKeyboard.Client = tb;
         }


      }

      static void OnHostUnFocused(object s, RoutedEventArgs e)
      {
         if (s is TextBox)
         {
            //TODO: why?
            TextBox tb = s as TextBox;
            if (tb != null)
            {
               tb.Tag = VKeyboardAction;
               string str = tb.Text;
               BindingOperations.ClearBinding(tb, TextBox.TextProperty);
               tb.Text = str;
               tb.Tag = null;
            }
         }
         else if (s is AutoCompleteBox)
         {
            //TODO: why?
            AutoCompleteBox tb = s as AutoCompleteBox;
            if (tb != null)
            {
               tb.Tag = VKeyboardAction;
               string str = tb.Text;
               BindingOperations.ClearBinding(tb, AutoCompleteBox.TextProperty);
               tb.Text = str;
               tb.Tag = null;
            }
         }

         if (CurrentKeyboard != null)
         {
            CurrentKeyboard.Input = default(string);
            CurrentKeyboard.Client = null;
         }
      }

      static void OnPreviewLostKeyboardFocusEvent(object s, RoutedEventArgs e)
      {
         bool quit = true;
         DependencyObject control = (e as System.Windows.Input.KeyboardFocusChangedEventArgs).NewFocus as DependencyObject;
         while (control != null)
         {
            if (control is ComboBoxItem)
            {
               control = ItemsControl.ItemsControlFromItemContainer(control);
            }
            else
            {
               control = VisualTreeHelper.GetParent(control);
            }
            if (control == CurrentKeyboard)
            {
               quit = false;
               break;
            }
         }

         if (quit)
         {
            OnHostUnFocused(s, e);
         }
      }

      static void tb_Unloaded(object sender, RoutedEventArgs e)
      {
         if (CurrentKeyboard != null)
            CurrentKeyboard.RaiseHideEvent();
      }

      public static VirtualKeyboardPanel CurrentKeyboard;

      FrameworkElement m_client = null;
      public FrameworkElement Client
      {
         set
         {
            m_client = value;

            if (value == null)
            {
               CurrentKeyboard.Visibility = System.Windows.Visibility.Collapsed;
            }
            else
            {
               CurrentKeyboard.Visibility = System.Windows.Visibility.Visible;
            }
         }
      }

      internal void HookToHandle(HwndSource source)
      {
         source.AddHook(new HwndSourceHook(WindowProc));
      }

      System.IntPtr WindowProc(
              System.IntPtr hwnd,
              int msg,
              System.IntPtr wParam,
              System.IntPtr lParam,
              ref bool handled)
      {
         //switch (msg)
         //{
         //   case 0x0003:/* WM_MOVE  */
         //      setPosition();
         //      break;
         //}

         return IntPtr.Zero;
      }

      #region handwriting
      HandwritingRecognizer _recognizer;
      private void AddHandWriting()
      {
         if (StaticAccessor.HandwritingSupported)
         {

            _recognizer = new HandwritingRecognizer();
            _recognizer.Opacity = 0.95;

            Grid holder = (Grid)GetTemplateChild("Part_HandWritingPanel");
            holder.Children.Add(_recognizer);

            _recognizer.RaiseInkEvent += new EventHandler<HandwritingRecognizer.InkEventArgs>(recognizer_RaiseInkEvent);
            _recognizer.RaiseClearEvent += new EventHandler(_recognizer_RaiseClearEvent);
            _recognizer.RaiseDeleteEvent += new EventHandler(_recognizer_RaiseDeleteEvent);
            _recognizer.RaiseHideEvent += new EventHandler(_recognizer_RaiseHideEvent);
         }
         else
         {
            Grid holder = (Grid)GetTemplateChild("Part_HandWritingPanel");
            holder.Visibility = System.Windows.Visibility.Collapsed;
         }
      }

      void _recognizer_RaiseHideEvent(object sender, EventArgs e)
      {
         OnHostUnFocused(m_client, null);
      }

      void recognizer_RaiseInkEvent(object sender, HandwritingRecognizer.InkEventArgs e)
      {
         this.Input += e.Message;
      }

      void _recognizer_RaiseDeleteEvent(object sender, EventArgs e)
      {
         if (Input.Length > 0)
            Input = Input.Substring(0, Input.Length - 1);
      }

      void _recognizer_RaiseClearEvent(object sender, EventArgs e)
      {
         if (Input.Length > 0)
            Input = string.Empty;
      }
      #endregion

   }
}
