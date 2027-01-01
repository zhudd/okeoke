using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Controls.Primitives;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// A control to provide a visual indicator when an application is busy.
   /// </summary>
   [TemplateVisualState(Name = VisualStates.StateIdle, GroupName = VisualStates.GroupBusyStatus)]
   [TemplateVisualState(Name = VisualStates.StateBusy, GroupName = VisualStates.GroupBusyStatus)]
   [TemplateVisualState(Name = VisualStates.StateVisible, GroupName = VisualStates.GroupVisibility)]
   [TemplateVisualState(Name = VisualStates.StateHidden, GroupName = VisualStates.GroupVisibility)]
   [StyleTypedProperty(Property = "OverlayStyle", StyleTargetType = typeof(Rectangle))]
   [StyleTypedProperty(Property = "ProgressBarStyle", StyleTargetType = typeof(ProgressBar))]
   public class BusyIndicator : ContentControl
   {
      #region Private Members

      /// <summary>
      /// Timer used to delay the initial display and avoid flickering.
      /// </summary>
      private DispatcherTimer _displayAfterTimer = new DispatcherTimer();

      ProgressBar _bar;
      Grid _grid;
      TextBox _txtCode;
      
      #endregion //Private Members

      #region Constructors

      static BusyIndicator()
      {
         DefaultStyleKeyProperty.OverrideMetadata(typeof(BusyIndicator), new FrameworkPropertyMetadata(typeof(BusyIndicator)));
      }

      /// <summary>
      /// Initializes a new instance of the <see cref="BusyIndicator"/> class.
      /// </summary>
      public BusyIndicator()
      {
         _displayAfterTimer.Tick += DisplayAfterTimerElapsed;
      }

      #endregion //Constructors

      #region Base Class Overrides

      /// <summary>
      /// Overrides the OnApplyTemplate method.
      /// </summary>
      public override void OnApplyTemplate()
      {
         base.OnApplyTemplate();
         ChangeVisualState(false);

         _bar = GetTemplateChild("Part_ProgressBar") as ProgressBar;
         _grid = GetTemplateChild("Part_ProgressBarHolder") as Grid;

         _txtCode = GetTemplateChild("Part_CodeTextBox") as TextBox;
         if (_txtCode != null)
            _txtCode.TextChanged += new TextChangedEventHandler(_txtCode_TextChanged);

         Button btnClear = GetTemplateChild("Part_ClearCodeButton") as Button;
         if (btnClear != null)
            btnClear.Click += new RoutedEventHandler(btnClear_Click);

         UniformGrid grid = GetTemplateChild("Part_Keyboard") as UniformGrid;
         if (grid != null)
            grid.AddHandler(Button.ClickEvent, new RoutedEventHandler(button_Click));

         UpdateProgressBarVisuals(IsBusy);
      }

      private void UpdateProgressBarVisuals(bool isBusy)
      {
         if (_bar != null)
         {
            _bar.IsIndeterminate = isBusy;
            _bar.Visibility = isBusy ? Visibility.Visible : Visibility.Collapsed;
            if (_grid != null)
            {
               if (isBusy)
               {
                  if (!_grid.Children.Contains(_bar))
                     _grid.Children.Add(_bar);
               }
               else
               {
                  if (_grid.Children.Contains(_bar))
                     _grid.Children.Remove(_bar);
               }
            }
         }

         if (_txtCode != null)
         {
            _txtCode.Clear();
            _txtCode.Text = "";
         }
      }

      void button_Click(object sender, RoutedEventArgs e)
      {
         _txtCode.Text = _txtCode.Text + ((e.OriginalSource as Button).Content as TextBlock).Text;
      }

      void btnClear_Click(object sender, RoutedEventArgs e)
      {
         _txtCode.Clear();
      }

      void _txtCode_TextChanged(object sender, TextChangedEventArgs e)
      {
         if (_txtCode.Text == SmartRemoteServiceHost.Code)
         {
            //unlock
            Execute.OnUIThread(() =>
            {
               StaticAccessor.KTVRoom.BusyModel.IsBusy = false;
            });
         }
      }

      #endregion //Base Class Overrides

      #region Properties

      /// <summary>
      /// Gets or sets a value indicating whether the BusyContent is visible.
      /// </summary>
      protected bool IsContentVisible { get; set; }

      #endregion //Properties

      #region Dependency Properties

      #region IsBusy

      /// <summary>
      /// Identifies the IsBusy dependency property.
      /// </summary>
      public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
          "IsBusy",
          typeof(bool),
          typeof(BusyIndicator),
          new PropertyMetadata(false, new PropertyChangedCallback(OnIsBusyChanged)));

      /// <summary>
      /// Gets or sets a value indicating whether the busy indicator should show.
      /// </summary>
      public bool IsBusy
      {
         get { return (bool)GetValue(IsBusyProperty); }
         set { SetValue(IsBusyProperty, value); }
      }

      /// <summary>
      /// IsBusyProperty property changed handler.
      /// </summary>
      /// <param name="d">BusyIndicator that changed its IsBusy.</param>
      /// <param name="e">Event arguments.</param>
      private static void OnIsBusyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
      {
         BusyIndicator indicator = (BusyIndicator)d;

         indicator.OnIsBusyChanged(e);
         indicator.UpdateProgressBarVisuals((bool)e.NewValue);
      }

      /// <summary>
      /// IsBusyProperty property changed handler.
      /// </summary>
      /// <param name="e">Event arguments.</param>
      protected virtual void OnIsBusyChanged(DependencyPropertyChangedEventArgs e)
      {
         if (IsBusy)
         {
            this.Visibility = System.Windows.Visibility.Visible;
         }
         else 
         {
            this.Visibility = System.Windows.Visibility.Collapsed;
         }
         //if (IsBusy)
         //{
         //   if (DisplayAfter.Equals(TimeSpan.Zero))
         //   {
         //      // Go visible now
         //      IsContentVisible = true;
         //   }
         //   else
         //   {
         //      // Set a timer to go visible
         //      _displayAfterTimer.Interval = DisplayAfter;
         //      _displayAfterTimer.Start();
         //   }
         //}
         //else
         //{
         //   // No longer visible
         //   _displayAfterTimer.Stop();
         //   IsContentVisible = false;
         //}

         //ChangeVisualState(false);
      }

      #endregion //IsBusy

      #region Busy Content

      /// <summary>
      /// Identifies the BusyContent dependency property.
      /// </summary>
      public static readonly DependencyProperty BusyContentProperty = DependencyProperty.Register(
          "BusyContent",
          typeof(object),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the busy content to display to the user.
      /// </summary>
      public object BusyContent
      {
         get { return (object)GetValue(BusyContentProperty); }
         set { SetValue(BusyContentProperty, value); }
      }

      #endregion //Busy Content

      #region Busy Content

      /// <summary>
      /// Identifies the LockContent dependency property.
      /// </summary>
      public static readonly DependencyProperty LockContentProperty = DependencyProperty.Register(
          "LockContent",
          typeof(object),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the Lock content to display to the user.
      /// </summary>
      public object LockContent
      {
         get { return (object)GetValue(LockContentProperty); }
         set { SetValue(LockContentProperty, value); }
      }

      #endregion //Lock Content

      #region CancelButtonVisibility

      /// <summary>
      /// Identifies the CancelButtonVisibility dependency property.
      /// </summary>
      public static readonly DependencyProperty CancelButtonVisibilityProperty = DependencyProperty.Register(
          "CancelButtonVisibility",
          typeof(Visibility),
          typeof(BusyIndicator),
          new PropertyMetadata(Visibility.Hidden));

      /// <summary>
      /// Gets or sets a value indicating the busy content to display to the user.
      /// </summary>
      public System.Windows.Visibility CancelButtonVisibility
      {
         get { return (System.Windows.Visibility)GetValue(CancelButtonVisibilityProperty); }
         set { SetValue(CancelButtonVisibilityProperty, value); }
      }

      #endregion //CancelButtonVisibility

      #region CanCancel

      /// <summary>
      /// Identifies the CanCancel dependency property.
      /// </summary>
      public static readonly DependencyProperty CanCancelProperty = DependencyProperty.Register(
          "CanCancel",
          typeof(bool),
          typeof(BusyIndicator),
          new PropertyMetadata(false, new PropertyChangedCallback(OnCanCancelChanged)));

      protected static void OnCanCancelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
      {
      }

      /// <summary>
      /// Gets or sets a value indicating the busy content to display to the user.
      /// </summary>
      public bool CanCancel
      {
         get { return (bool)GetValue(CanCancelProperty); }
         set { SetValue(CanCancelProperty, value); }
      }

      #endregion //CanCancel

      #region CanEnterCode

      /// <summary>
      /// Identifies the CanEnterCode dependency property.
      /// </summary>
      public static readonly DependencyProperty CanEnterCodeProperty = DependencyProperty.Register(
          "CanEnterCode",
          typeof(bool),
          typeof(BusyIndicator),
          new PropertyMetadata(false, new PropertyChangedCallback(OnCanEnterCodeChanged)));

      protected static void OnCanEnterCodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
      {
      }

      /// <summary>
      /// Gets or sets a value indicating the busy content to display to the user.
      /// </summary>
      public bool CanEnterCode
      {
         get { return (bool)GetValue(CanEnterCodeProperty); }
         set { SetValue(CanEnterCodeProperty, value); }
      }

      #endregion //CanEnterCode

      #region ButtonContent

      /// <summary>
      /// Identifies the ButtonContent dependency property.
      /// </summary>
      public static readonly DependencyProperty ButtonContentProperty = DependencyProperty.Register(
          "ButtonContent",
          typeof(object),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the content in the button.
      /// </summary>
      public object ButtonContent
      {
         get { return (object)GetValue(ButtonContentProperty); }
         set { SetValue(ButtonContentProperty, value); }
      }

      #endregion //ButtonContent

      #region CancelCommand

      /// <summary>
      /// Identifies the CancelButtonVisibility dependency property.
      /// </summary>
      public static readonly DependencyProperty CancelCommandProperty = DependencyProperty.Register(
          "CancelCommand",
          typeof(ICommand),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the busy content to display to the user.
      /// </summary>
      public object CancelCommand
      {
         get { return (object)GetValue(CancelCommandProperty); }
         set { SetValue(CancelCommandProperty, value); }
      }

      #endregion //CancelButtonVisibility

      #region Busy Content Template

      /// <summary>
      /// Identifies the BusyTemplate dependency property.
      /// </summary>
      public static readonly DependencyProperty BusyContentTemplateProperty = DependencyProperty.Register(
          "BusyContentTemplate",
          typeof(DataTemplate),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the template to use for displaying the busy content to the user.
      /// </summary>
      public DataTemplate BusyContentTemplate
      {
         get { return (DataTemplate)GetValue(BusyContentTemplateProperty); }
         set { SetValue(BusyContentTemplateProperty, value); }
      }

      #endregion //Busy Content Template

      #region Display After

      /// <summary>
      /// Identifies the DisplayAfter dependency property.
      /// </summary>
      public static readonly DependencyProperty DisplayAfterProperty = DependencyProperty.Register(
          "DisplayAfter",
          typeof(TimeSpan),
          typeof(BusyIndicator),
          new PropertyMetadata(TimeSpan.FromSeconds(0.1)));

      /// <summary>
      /// Gets or sets a value indicating how long to delay before displaying the busy content.
      /// </summary>
      public TimeSpan DisplayAfter
      {
         get { return (TimeSpan)GetValue(DisplayAfterProperty); }
         set { SetValue(DisplayAfterProperty, value); }
      }

      #endregion //Display After

      #region Overlay Style

      /// <summary>
      /// Identifies the OverlayStyle dependency property.
      /// </summary>
      public static readonly DependencyProperty OverlayStyleProperty = DependencyProperty.Register(
          "OverlayStyle",
          typeof(Style),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the style to use for the overlay.
      /// </summary>
      public Style OverlayStyle
      {
         get { return (Style)GetValue(OverlayStyleProperty); }
         set { SetValue(OverlayStyleProperty, value); }
      }
      #endregion //Overlay Style

      #region ProgressBar Style

      /// <summary>
      /// Identifies the ProgressBarStyle dependency property.
      /// </summary>
      public static readonly DependencyProperty ProgressBarStyleProperty = DependencyProperty.Register(
          "ProgressBarStyle",
          typeof(Style),
          typeof(BusyIndicator),
          new PropertyMetadata(null));

      /// <summary>
      /// Gets or sets a value indicating the style to use for the progress bar.
      /// </summary>
      public Style ProgressBarStyle
      {
         get { return (Style)GetValue(ProgressBarStyleProperty); }
         set { SetValue(ProgressBarStyleProperty, value); }
      }

      #endregion //ProgressBar Style

      #endregion //Dependency Properties

      #region Methods

      /// <summary>
      /// Handler for the DisplayAfterTimer.
      /// </summary>
      /// <param name="sender">Event sender.</param>
      /// <param name="e">Event arguments.</param>
      private void DisplayAfterTimerElapsed(object sender, EventArgs e)
      {
         _displayAfterTimer.Stop();
         IsContentVisible = true;
         ChangeVisualState(false);
      }

      /// <summary>
      /// Changes the control's visual state(s).
      /// </summary>
      /// <param name="useTransitions">True if state transitions should be used.</param>
      protected virtual void ChangeVisualState(bool useTransitions)
      {
         return;
         VisualStateManager.GoToState(this, IsBusy ? VisualStates.StateBusy : VisualStates.StateIdle, useTransitions);
         VisualStateManager.GoToState(this, IsContentVisible ? VisualStates.StateVisible : VisualStates.StateHidden, useTransitions);
      }

      #endregion //Methods
   }
}
