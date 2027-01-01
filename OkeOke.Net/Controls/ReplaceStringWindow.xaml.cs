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
   public partial class ReplaceStringWindow : Window
   {
      public string OldString{ get; private set; }

      public string NewString { get; private set; }

      public ReplaceStringWindow()
      {
         InitializeComponent();

         txtOldLabel.Focus();         
      }

      private void btnConvert_Click(object sender, RoutedEventArgs e)
      {
         NewString = txtNewLabel.Text.Trim();
         OldString = txtOldLabel.Text.Trim();
         if (string.IsNullOrEmpty(OldString))
         {
            MessageBox.Show(Properties.Resources.E_StringTobeReplaceCantBeEmpty, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

            NewString = string.Empty;
            OldString = string.Empty;
         }
         else
         {
            this.DialogResult = true; 
         }        
      }

      private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (string.IsNullOrEmpty(NewString) &&
            string.IsNullOrEmpty(OldString))
            DialogResult = false;
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         DialogResult = false;
      }
   }
}
