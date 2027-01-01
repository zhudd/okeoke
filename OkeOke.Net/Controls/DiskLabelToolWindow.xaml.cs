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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DiskLabelToolWindow.xaml
   /// </summary>
   public partial class DiskLabelToolWindow : Window
   {
      public string OldLabel { get; private set; }

      public string NewLabel { get; private set; }

      public DiskLabelToolWindow()
      {
         InitializeComponent();

         txtOldLabel.Focus();         
      }

      private void btnConvert_Click(object sender, RoutedEventArgs e)
      {
         NewLabel = txtNewLabel.Text.Trim();
         OldLabel = txtOldLabel.Text.Trim();
         if (//string.IsNullOrEmpty(NewLabel) ||
            NewLabel.Length > 1 ||
            (!string.IsNullOrEmpty(NewLabel) && !Char.IsLetter(NewLabel, 0)) ||
            //string.IsNullOrEmpty(OldLabel) ||
            OldLabel.Length > 1 ||
            (!string.IsNullOrEmpty(OldLabel) && !Char.IsLetter(OldLabel, 0))||
            string.Equals(NewLabel, OldLabel, StringComparison.InvariantCultureIgnoreCase))
         {
            MessageBox.Show(Properties.Resources.E_InvalidDiskLabel, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

            NewLabel = string.Empty;
            OldLabel = string.Empty;
         }
         else
         {
            this.DialogResult = true; 
         }        
      }

      private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (string.IsNullOrEmpty(NewLabel) &&
            string.IsNullOrEmpty(OldLabel))
            DialogResult = false;
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         DialogResult = false;
      }
   }
}
