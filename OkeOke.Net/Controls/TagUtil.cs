using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace OkeOke.Net.Controls
{
   class TagUtil
   {
      public static readonly DependencyProperty TagProperty = DependencyProperty.RegisterAttached(
        "Tag",
        typeof(string),
        typeof(TagUtil),
        new FrameworkPropertyMetadata("")
      );

      public static void SetTag(UIElement element, string value)
      {
         element.SetValue(TagProperty, value);
      }
      public static string GetTag(UIElement element)
      {
         return (string)element.GetValue(TagProperty);
      }

      #region IsUnderDragCursor

      /// <summary>
      /// Identifies the ListViewItemDragState's IsUnderDragCursor attached property.  
      /// This field is read-only.
      /// </summary>
      public static readonly DependencyProperty IsUnderDragCursorProperty =
         DependencyProperty.RegisterAttached(
            "IsUnderDragCursor",
            typeof(bool),
            typeof(System.Windows.Controls.ListViewItem),
            new UIPropertyMetadata(false));

      /// <summary>
      /// Returns true if the specified ListViewItem is currently underneath the cursor 
      /// during a drag-drop operation, else false.
      /// </summary>
      /// <param name="item">The ListViewItem to check.</param>
      public static bool GetIsUnderDragCursor(System.Windows.Controls.ListViewItem item)
      {
         return (bool)item.GetValue(IsUnderDragCursorProperty);
      }

      /// <summary>
      /// Sets the IsUnderDragCursor attached property for the specified ListViewItem.
      /// </summary>
      /// <param name="item">The ListViewItem to set the property on.</param>
      /// <param name="value">Pass true if the element is underneath the drag cursor, else false.</param>
      internal static void SetIsUnderDragCursor(System.Windows.Controls.ListViewItem item, bool value)
      {
         item.SetValue(IsUnderDragCursorProperty, value);
      }

      #endregion // IsUnderDragCursor
   }

}
