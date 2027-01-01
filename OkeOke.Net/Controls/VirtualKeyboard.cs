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
    public class VirtualKeyboard : Window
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

        public VirtualKeyboard()
        {
           this.AllowsTransparency = true;
           this.WindowStyle = WindowStyle.None;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        static VirtualKeyboard()
        {

            DefaultStyleKeyProperty.OverrideMetadata(typeof(VirtualKeyboard), new FrameworkPropertyMetadata(typeof(VirtualKeyboard)));

            CommandBinding bChar = new CommandBinding(CharButtonPressedCommand, ExecutedButtonPressedCommand);
            CommandBinding bEnter = new CommandBinding(EnterButtonPressedCommand, ExecutedButtonPressedCommand);
            CommandBinding bClear = new CommandBinding(ClearButtonPressedCommand, ExecutedButtonPressedCommand);
            CommandBinding bDelete = new CommandBinding(DeleteButtonPressedCommand, ExecutedButtonPressedCommand);
            CommandBinding bSpace = new CommandBinding(SpaceButtonPressedCommand, ExecutedButtonPressedCommand);

            CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboard), bChar);
            CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboard), bEnter);
            CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboard), bClear);
            CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboard), bDelete);
            CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboard), bSpace);
        }

        static void ExecutedButtonPressedCommand(object s, ExecutedRoutedEventArgs e)
        {
            //TODO
            VirtualKeyboard kbd = s as VirtualKeyboard;
            if (kbd != null)
            {
                if (e.Command == CharButtonPressedCommand)
                {
                    kbd.Input += (e.Source as Button).Content;
                }
                else if (e.Command == ClearButtonPressedCommand)
                {
                    kbd.Input = string.Empty;
                }
                else if (e.Command == EnterButtonPressedCommand)
                {
                    //kbd.Input = default(string);
                    kbd.Hide();
                    kbd.RaiseEnterEvent();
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
            DependencyProperty.RegisterReadOnly("Input", typeof(string), typeof(VirtualKeyboard), new UIPropertyMetadata(default(string)));
        public static readonly DependencyProperty InputProperty = InputPropertyKey.DependencyProperty;

        #region events
        public static readonly RoutedEvent DisableEvent = EventManager.RegisterRoutedEvent("Disable Virtual Keyboard", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(VirtualKeyboard));

        public event RoutedEventHandler Disable
        {
            add { AddHandler(DisableEvent, value); }
            remove { RemoveHandler(DisableEvent, value); }
        }

        void RaiseDisableEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(VirtualKeyboard.DisableEvent);
            RaiseEvent(newEventArgs);
        }

        public static readonly RoutedEvent EnterEvent = EventManager.RegisterRoutedEvent("Enter", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(VirtualKeyboard));

        public event RoutedEventHandler Enter
        {
            add { AddHandler(EnterEvent, value); }
            remove { RemoveHandler(EnterEvent, value); }
        }

        void RaiseEnterEvent()
        {
            RoutedEventArgs newEventArgs = new RoutedEventArgs(VirtualKeyboard.EnterEvent);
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
            DependencyProperty.RegisterAttached("AttachVirtualKeyboard", typeof(bool), typeof(VirtualKeyboard), new UIPropertyMetadata(default(bool), AttachVirtualKeyboardPropertyChanged));

        static void AttachVirtualKeyboardPropertyChanged(DependencyObject s, DependencyPropertyChangedEventArgs e)
        {
            if (s is TextBoxBase)
            {
                TextBoxBase control = s as TextBoxBase;
                if ((bool)e.NewValue)
                {
                    control.AddHandler(TextBoxBase.GotFocusEvent, new RoutedEventHandler(OnHostFocused), true);
                    control.AddHandler(TextBoxBase.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused), true);
                }
                else
                {
                    control.RemoveHandler(TextBoxBase.GotFocusEvent, new RoutedEventHandler(OnHostFocused));
                    control.RemoveHandler(TextBoxBase.LostFocusEvent, new RoutedEventHandler(OnHostUnFocused));
                }
            }
        }

        static void OnHostFocused(object s, RoutedEventArgs e)
        {
            TextBox tb = s as TextBox;

            if (tb == null)
                return;

            if (CurrentKeyboard == null)
            {
                CurrentKeyboard = new VirtualKeyboard();
                
                //this is disabled to let the main app to close this window
                //tb.Unloaded += new RoutedEventHandler(tb_Unloaded);
                
                CurrentKeyboard.HookToHandle((HwndSource)PresentationSource.FromVisual(tb));
            }
            CurrentKeyboard.SetValue(VirtualKeyboard.InputPropertyKey, tb.Text);
            Binding b = new Binding();
            b.Source = CurrentKeyboard;
            b.Path = new PropertyPath(VirtualKeyboard.InputProperty);
            b.Mode = BindingMode.OneWay;
            tb.SetBinding(TextBox.TextProperty, b);
            CurrentKeyboard.Client = tb;

            //CurrentKeyboard.Show();

        }

        static void OnHostUnFocused(object s, RoutedEventArgs e)
        {
            //TODO: why?
            TextBox tb = s as TextBox;
            tb.Tag = VKeyboardAction;
            string str = tb.Text;
            BindingOperations.ClearBinding(tb, TextBox.TextProperty);
            tb.Text = str;
            tb.Tag = null;
            if (CurrentKeyboard != null)
            {
                CurrentKeyboard.Input = default(string);
                CurrentKeyboard.Client = null;
            }
        }

        static void tb_Unloaded(object sender, RoutedEventArgs e)
        {
           if (CurrentKeyboard != null)
              CurrentKeyboard.Close();
        }

        public static VirtualKeyboard CurrentKeyboard;

        internal void HookToHandle(HwndSource source)
        {
           if (source != null)
              source.AddHook(new HwndSourceHook(WindowProc));
        }

        FrameworkElement m_client = null;
        public FrameworkElement Client
        {
            set
            {
                m_client = value;
                setPosition();
            }
        }

        void setPosition()
        {
           try
           {
              if (m_client != null)
              {

                 Point p = new Point(0, m_client.ActualHeight + 2);
                 Point sp = m_client.PointToScreen(p);
                 this.Left = sp.X;
                 this.Top = sp.Y;
                 this.Show();
              }
              else
              {
                 this.Hide();
              }
           }
           catch (Exception ex)
           {
              LocalLog.WriteMessage(ex);
           }
        }

        System.IntPtr WindowProc(
              System.IntPtr hwnd,
              int msg,
              System.IntPtr wParam,
              System.IntPtr lParam,
              ref bool handled)
        {
            switch (msg)
            {
                case 0x0003:/* WM_MOVE  */
                    setPosition();
                    break;
            }

            return IntPtr.Zero;
        }
    }
}