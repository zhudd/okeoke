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
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;
using System.Diagnostics;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for MacButton.xaml
   /// </summary>
   [TemplatePart(Name = "PART_ButtonContentPresenter", Type = typeof(ContentPresenter))]
   [TemplatePart(Name = "PART_PopupContentPresenter", Type = typeof(ContentPresenter))]
   public partial class MacButton : UserControl
   {
      Window _parentWindow;

      //static MacButton()
      //{
      //   DefaultStyleKeyProperty.OverrideMetadata(
      //           typeof(MacButton),
      //           new FrameworkPropertyMetadata(typeof(MacButton)));
      //}

      public MacButton()
      {
         InitializeComponent();
      }
      
      void MacButton_Loaded(object sender, RoutedEventArgs e)
      {
         _parentWindow = Window.GetWindow(this);
      }

      #region Properties
      public object ButtonTitle
      {
         get { return (object)GetValue(ButtonTitleProperty); }
         set { SetValue(ButtonTitleProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty ButtonTitleProperty =
              DependencyProperty.Register(
              "ButtonTitle" /*name of property*/,
              typeof(string) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public object ButtonContent
      {
         get { return (object)GetValue(ButtonContentProperty); }
         set { SetValue(ButtonContentProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty ButtonContentProperty =
              DependencyProperty.Register(
              "ButtonContent" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public object PopupContent
      {
         get { return (object)GetValue(PopupContentProperty); }
         set { SetValue(PopupContentProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty PopupContentProperty =
              DependencyProperty.Register(
              "PopupContent" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public object ButtonBackground
      {
         get { return (object)GetValue(ButtonBackgroundProperty); }
         set { SetValue(ButtonBackgroundProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty ButtonBackgroundProperty =
              DependencyProperty.Register(
              "ButtonBackground" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public bool IsPressed
      {
         get { return (bool)GetValue(IsPressedProperty); }
         set { SetValue(IsPressedProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty IsPressedProperty =
              DependencyProperty.Register(
              "IsPressed" /*name of property*/,
              typeof(bool) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(false) /*default value for property*/);

      public bool IsMouseOverMe
      {
         get { return (bool)GetValue(IsMouseOverMeProperty); }
         set 
         {
            SetValue(IsMouseOverMeProperty, value);
         }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty IsMouseOverMeProperty =
              DependencyProperty.Register(
              "IsMouseOverMe" /*name of property*/,
              typeof(bool) /*type of property*/,
              typeof(MacButton) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(false) /*default value for property*/); 
      #endregion
      
      public static readonly RoutedEvent MouseEnterMeEvent = EventManager.RegisterRoutedEvent(
    "MouseEnterMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacButton));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseEnterMe
      {
         add { AddHandler(MouseEnterMeEvent, value); }
         remove { RemoveHandler(MouseEnterMeEvent, value); }
      }

      // This method raises the MouseEnterMe event
      void RaiseMouseEnterMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacButton.MouseEnterMeEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent MouseLeaveMeEvent = EventManager.RegisterRoutedEvent(
    "MouseLeaveMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacButton));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseLeaveMe
      {
         add { AddHandler(MouseLeaveMeEvent, value); }
         remove { RemoveHandler(MouseLeaveMeEvent, value); }
      }

      // This method raises the MouseLeaveMe event
      void RaiseMouseLeaveMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacButton.MouseLeaveMeEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent MouseOverMeEvent = EventManager.RegisterRoutedEvent(
   "MouseOverMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacButton));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseOverMe
      {
         add { AddHandler(MouseOverMeEvent, value); }
         remove { RemoveHandler(MouseOverMeEvent, value); }
      }

      // This method raises the MouseOverMe event
      void RaiseMouseOverMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacButton.MouseOverMeEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
   "Click", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacButton));

      // Provide CLR accessors for the event
      public event RoutedEventHandler Click
      {
         add { AddHandler(ClickEvent, value); }
         remove { RemoveHandler(ClickEvent, value); }
      }

      // This method raises the Click event
      void RaiseClickEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacButton.ClickEvent);
         RaiseEvent(newEventArgs);
      }

      private void popup1_MouseLeave(object sender, MouseEventArgs e)
      {
         Console.WriteLine("Popup {0} > leave popup", DateTime.Now);

         Point point = Mouse.GetPosition(PART_PopupGrid);

         ////occurs at margin
         //if (point.X > 0 && point.X < 62 && point.Y <= PART_PopupGrid.ActualHeight && point.Y >= 0)
         //   return;

         Console.WriteLine("Popup Mouse position: {0}, Is Window Active: {1}, W: {2} H: {3}", point, _parentWindow.IsActive, this.Width, this.Height);

         point = Mouse.GetPosition(this);
         if ( !_parentWindow.IsActive || 
            point.X < 0 || point.X > this.ActualWidth || point.Y < 0 || point.Y > this.ActualHeight)
         {
            IsMouseOverMe = false;
            IsPressed = false;
            RaiseMouseLeaveMeEvent();

            Console.WriteLine("Popup {0} > leave 1 popup", DateTime.Now);
         }
      }

      private void UserControl_MouseEnter(object sender, MouseEventArgs e)
      {
         if (!IsMouseOverMe)
         {
            IsMouseOverMe = true;

            RaiseMouseEnterMeEvent();

            //Console.WriteLine("{0} {1} > enter", DateTime.Now, this.GetHashCode());
         }

         _mouseDown = false;
      }

      private void UserControl_MouseLeave(object sender, MouseEventArgs e)
      {
         Console.WriteLine("Button {0} {1} > leave 1 {2}", DateTime.Now, this.GetHashCode(), popup1.IsMouseOver); 
         if (!popup1.IsMouseOver)
         {
            Point point;

            //if (PART_PopupGrid.Visibility == System.Windows.Visibility.Visible)
            //{
            //   point = e.GetPosition(PART_PopupGrid);

            //   //occurs at margin
            //   if (point.X > 0 && point.X < 62 && point.Y <= PART_PopupGrid.ActualHeight && point.Y >= 0)
            //      return;
            //}

            point = e.GetPosition(this);
            Console.WriteLine("Button  Mouse position: {0}, Is Window Active: {1}, W: {2} H: {3}", point, _parentWindow.IsActive, this.Width, this.Height);
           
            if (!_parentWindow.IsActive ||
               point.X < 0 || point.X > this.ActualWidth || point.Y < 0 || point.Y > this.ActualHeight)
            {
               IsMouseOverMe = false;
               IsPressed = false;
               RaiseMouseLeaveMeEvent();

               Console.WriteLine("Button {0} {1} > leave", DateTime.Now, this.GetHashCode());
            }
         }

         _mouseDown = false;
      }

      private bool _mouseDown = false;
      private void UserControl_MouseDown(object sender, MouseButtonEventArgs e)
      {
         if (this.IsMouseOver)
         {
            IsPressed = true;
            _mouseDown = true;
         }
      }

      private void UserControl_MouseUp(object sender, MouseButtonEventArgs e)
      {
         if (this.IsMouseOver)
         {
            IsPressed = false;
            if (_mouseDown)
            {
               RaiseClickEvent();
            }
         }
         _mouseDown = false;
      }

      private void popup1_MouseDown(object sender, MouseButtonEventArgs e)
      {
         if (buttonMask.IsMouseOver)
         {
            IsPressed = true;
            _mouseDown = true;
         }
         else
            e.Handled = true;
      }

      private void popup1_MouseUp(object sender, MouseButtonEventArgs e)
      {
         if (buttonMask.IsMouseOver)
         {
            IsPressed = false;
            if (_mouseDown)
            {
               RaiseClickEvent();
            }
         }
         else
            e.Handled = true;
      }

      //private void popup1_MouseMove(object sender, MouseEventArgs e)
      //{
      //   Point point = Mouse.GetPosition(this);
      //   Console.WriteLine("Mouse position: {0}, Is Window Active: {1}, W: {2} H: {3}", point, _parentWindow.IsActive, popup1.Width, popup1.Height);
           
      //}

   }
}
