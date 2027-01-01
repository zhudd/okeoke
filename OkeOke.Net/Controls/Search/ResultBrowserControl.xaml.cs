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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ResultBrowserControl.xaml
   /// </summary>
   public partial class ResultBrowserControl : UserControl
   {
      public event EventHandler ShowPreviousPageResults;

      public event EventHandler ShowNextPageResults;

      public event EventHandler AddSelectedItemsToPlayList;

      public ResultBrowserControl()
      {
         InitializeComponent();
      }

      private void btnPrevious_Click(object sender, RoutedEventArgs e)
      {
         if (ShowPreviousPageResults != null)
            ShowPreviousPageResults(this, null);
      }

      private void btnNext_Click(object sender, RoutedEventArgs e)
      {
         if (ShowNextPageResults != null)
            ShowNextPageResults(this, null);
      }

      private void btnAddSelected_Click(object sender, RoutedEventArgs e)
      {
         if (AddSelectedItemsToPlayList != null)
            AddSelectedItemsToPlayList(this, null);
      }
   }
}
