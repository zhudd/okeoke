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
   /// Interaction logic for VerifyPasswordWindow.xaml
   /// </summary>
   public partial class VerifyPasswordWindow : Window
   {
      public bool DontAskMeAgain { get; set; }

      public MessageBoxResult Result { get; private set; }

      public string Password { get { return txtPassword.Password; } }

      public VerifyPasswordWindow()
      {
         InitializeComponent();

         this.DataContext = this;

         Result = MessageBoxResult.Cancel;

         this.Loaded += new RoutedEventHandler(VerifyPasswordWindow_Loaded);

         this.PreviewKeyUp += new KeyEventHandler(VerifyPasswordWindow_PreviewKeyUp);
      }

      void VerifyPasswordWindow_PreviewKeyUp(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Enter ||
              e.Key == Key.Escape)
            e.Handled = true;

         if (e.Key == Key.Escape)
         {
            btnCancel_Click(this, null);
         }
         else if (e.Key == Key.Enter)
         {
            btnOK_Click(this, null);
         }
      }

      void VerifyPasswordWindow_Loaded(object sender, RoutedEventArgs e)
      {
         txtPassword.Focus();
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         Result = MessageBoxResult.OK;
         this.Close();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         Result = MessageBoxResult.Cancel;
         this.Close();
      }
   }
}
