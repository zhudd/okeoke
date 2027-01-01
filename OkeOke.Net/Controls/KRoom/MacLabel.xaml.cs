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
using System.ComponentModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for MacLabel.xaml
   /// </summary>
   [TemplatePart(Name = "PART_LabelContentPresenter", Type = typeof(ContentPresenter))]
   [TemplatePart(Name = "PART_PopupContentPresenter", Type = typeof(ContentPresenter))]
   public partial class MacLabel : ButtonBase 
   {
      private static List<MacLabel> Instances = new List<MacLabel>();

      Window _parentWindow;

      //static MacLabel()
      //{
      //   DefaultStyleKeyProperty.OverrideMetadata(
      //           typeof(MacLabel),
      //           new FrameworkPropertyMetadata(typeof(MacLabel)));
      //}

      public MacLabel()
      {
         InitializeComponent();

         Instances.Add(this);
      }

      public static void EnableClickPopup4All()
      {
         foreach (MacLabel control in Instances)
            control.EnableClickPopup();
      }

      public static void DisableClickPopup4All()
      {
         foreach (MacLabel control in Instances)
            control.DisableClickPopup();
      }

      public void EnableClickPopup()
      {
         this.Click += new RoutedEventHandler(MacLabel_Click);
         this.MouseLeave += new MouseEventHandler(MacLabel_MouseLeave);
         popup1.MouseLeave += new MouseEventHandler(MacLabel_MouseLeave);
      }

      public void DisableClickPopup()
      {
         this.Click -= new RoutedEventHandler(MacLabel_Click);
         this.MouseLeave -= new MouseEventHandler(MacLabel_MouseLeave);
         popup1.MouseLeave -= new MouseEventHandler(MacLabel_MouseLeave);
      }

      void MacLabel_Loaded(object sender, RoutedEventArgs e)
      {
         _parentWindow = Window.GetWindow(this);         
      }

      void MacLabel_Click(object sender, RoutedEventArgs e)
      {
         Console.WriteLine(DateTime.Now.ToString() +  " Click");
         if (e.OriginalSource != this)
         {
            e.Handled = true;
            return;
         }

         popup1.IsOpen = !popup1.IsOpen;
      }

      void MacLabel_MouseLeave(object sender, MouseEventArgs e)
      {
         if (!this.IsMouseOverMe)
            popup1.IsOpen = false;
      }

      #region Properties
      public object LabelContent
      {
         get { return (object)GetValue(LabelContentProperty); }
         set { SetValue(LabelContentProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty LabelContentProperty =
              DependencyProperty.Register(
              "LabelContent" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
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
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public PlacementMode PopupPlacement
      {
         get { return (PlacementMode)GetValue(PopupPlacementProperty); }
         set { SetValue(PopupPlacementProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty PopupPlacementProperty =
              DependencyProperty.Register(
              "PopupPlacement" /*name of property*/,
              typeof(PlacementMode) /*type of property*/,
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(PlacementMode.Bottom) /*default value for property*/);

      public object LabelBackground
      {
         get { return (object)GetValue(LabelBackgroundProperty); }
         set { SetValue(LabelBackgroundProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty LabelBackgroundProperty =
              DependencyProperty.Register(
              "LabelBackground" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);

      public object BorderCornerRadius
      {
         get { return (object)GetValue(BorderCornerRadiusProperty); }
         set { SetValue(BorderCornerRadiusProperty, value); }
      }

      // Using a DependencyProperty as the backing store for AlternativeContent.  This enables animation, styling, binding, etc... 
      public static readonly DependencyProperty BorderCornerRadiusProperty =
              DependencyProperty.Register(
              "BorderCornerRadius" /*name of property*/,
              typeof(object) /*type of property*/,
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(new CornerRadius(15)) /*default value for property*/);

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
              typeof(MacLabel) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(false) /*default value for property*/);
      #endregion

      public static readonly RoutedEvent MouseEnterMeEvent = EventManager.RegisterRoutedEvent(
    "MouseEnterMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacLabel));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseEnterMe
      {
         add { AddHandler(MouseEnterMeEvent, value); }
         remove { RemoveHandler(MouseEnterMeEvent, value); }
      }

      // This method raises the MouseEnterMe event
      void RaiseMouseEnterMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacLabel.MouseEnterMeEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent MouseLeaveMeEvent = EventManager.RegisterRoutedEvent(
    "MouseLeaveMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacLabel));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseLeaveMe
      {
         add { AddHandler(MouseLeaveMeEvent, value); }
         remove { RemoveHandler(MouseLeaveMeEvent, value); }
      }

      // This method raises the MouseLeaveMe event
      void RaiseMouseLeaveMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacLabel.MouseLeaveMeEvent);
         RaiseEvent(newEventArgs);
      }

      public static readonly RoutedEvent MouseOverMeEvent = EventManager.RegisterRoutedEvent(
   "MouseOverMe", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(MacLabel));

      // Provide CLR accessors for the event
      public event RoutedEventHandler MouseOverMe
      {
         add { AddHandler(MouseOverMeEvent, value); }
         remove { RemoveHandler(MouseOverMeEvent, value); }
      }

      // This method raises the MouseOverMe event
      void RaiseMouseOverMeEvent()
      {
         RoutedEventArgs newEventArgs = new RoutedEventArgs(MacLabel.MouseOverMeEvent);
         RaiseEvent(newEventArgs);
      }


      private void popup1_MouseLeave(object sender, MouseEventArgs e)
      {
         if (Mouse.Captured != null)
            return;

         Point point = Mouse.GetPosition(this);

         if (_parentWindow == null || !_parentWindow.IsActive ||
            point.X < 0 || point.X > this.ActualWidth || point.Y < 0 || point.Y > this.ActualHeight)
         {
            IsMouseOverMe = false;
            RaiseMouseLeaveMeEvent();
         }
      }

      private void UserControl_MouseEnter(object sender, MouseEventArgs e)
      {
         if (!IsMouseOverMe)
         {
            IsMouseOverMe = true;

            RaiseMouseEnterMeEvent();
         }
      }

      private void UserControl_MouseLeave(object sender, MouseEventArgs e)
      {
         if (Mouse.Captured != null)
            return;

         if (!popup1.IsMouseOver)
         {
            Point point = Mouse.GetPosition(this);
            if (_parentWindow == null || !_parentWindow.IsActive ||
               point.X < 0 || point.X > this.ActualWidth || point.Y < 0 || point.Y > this.ActualHeight)
            {
               IsMouseOverMe = false;
               RaiseMouseLeaveMeEvent();
            }
         }
      }
   }
}