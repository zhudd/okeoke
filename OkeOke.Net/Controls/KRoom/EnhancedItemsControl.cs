using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Windows;

namespace WPFtest2
{
   [TemplatePart(Name = "PART_ButtonContentPresenter", Type = typeof(ContentPresenter))]
   [TemplatePart(Name = "PART_PopupContentPresenter", Type = typeof(ContentPresenter))]
   public class EnhancedItemsControl : Button
   {
      static EnhancedItemsControl()
      {
         DefaultStyleKeyProperty.OverrideMetadata(
                 typeof(EnhancedItemsControl),
                 new FrameworkPropertyMetadata(typeof(EnhancedItemsControl)));
      }
      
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
              typeof(EnhancedItemsControl) /*type of 'owner' - our control's class*/,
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
              typeof(EnhancedItemsControl) /*type of 'owner' - our control's class*/,
              new UIPropertyMetadata(null) /*default value for property*/);
    }
}
