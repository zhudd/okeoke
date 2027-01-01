using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OkeOke.Net.Controls
{
   public class SortListViewColumn : GridViewColumn
   {
      public string Tag
      {
         get { return (string)GetValue(TagProperty); }
         set { SetValue(TagProperty, value); }
      }

      // Using a DependencyProperty as the backing store for SortPropertyName.  This enables animation, styling, binding, etc...
      public static readonly DependencyProperty TagProperty =
          DependencyProperty.Register(
          "Tag",
          typeof(string),
          typeof(SortListViewColumn),
          new UIPropertyMetadata(""));

      public string SortPropertyName
      {
         get { return (string)GetValue(SortPropertyNameProperty); }
         set { SetValue(SortPropertyNameProperty, value); }
      }

      // Using a DependencyProperty as the backing store for SortPropertyName.  This enables animation, styling, binding, etc...
      public static readonly DependencyProperty SortPropertyNameProperty =
          DependencyProperty.Register(
          "SortPropertyName",
          typeof(string),
          typeof(SortListViewColumn),
          new UIPropertyMetadata(""));


      public Visibility Visibility
      {
         get { return (Visibility)GetValue(IsVisibleProperty); }
         set { SetValue(IsVisibleProperty, value); }
      }

      public static readonly DependencyProperty IsVisibleProperty =
         DependencyProperty.Register(
         "Visibility",
         typeof(Visibility),
         typeof(SortListViewColumn),
         new PropertyMetadata(OnVisibilityChanged));

      private static void OnVisibilityChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
      {
         SortListViewColumn column = sender as SortListViewColumn;
         Visibility visiblity = (Visibility)args.NewValue;
         if (visiblity == Visibility.Visible)
         {
            column.Width = double.NaN;
         }
         else
            column.Width = 0;
      }

      public bool IsDefaultSortColumn
      {
         get { return (bool)GetValue(IsDefaultSortColumnProperty); }
         set { SetValue(IsDefaultSortColumnProperty, value); }
      }

      public static readonly DependencyProperty IsDefaultSortColumnProperty =
          DependencyProperty.Register(
          "IsDefaultSortColumn",
          typeof(bool),
          typeof(SortListViewColumn),
          new UIPropertyMetadata(false));

   }
}

