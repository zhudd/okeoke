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
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ChangePasswordWindow.xaml
   /// </summary>
   public partial class ChangePasswordWindow : Window
   {
      public bool IsFirstPassword 
      {
         get { return _isFirstPassword; }
         set 
         {
            _isFirstPassword = value;
            if (value)
            {
               btnCancel.Visibility = System.Windows.Visibility.Hidden;
               txtOldPassword.Visibility = System.Windows.Visibility.Collapsed;
               lblOldPassword.Visibility = System.Windows.Visibility.Collapsed;
            }
         }
      }
      private bool _isFirstPassword = false;

      public MessageBoxResult Result { get; private set; }

      public string Password { get { return txtNewPassword1.Password; } }

      public ChangePasswordWindow()
      {
         InitializeComponent();

         Result = MessageBoxResult.Cancel;

         this.Loaded += new RoutedEventHandler(ChangePasswordWindow_Loaded);
         this.PreviewKeyUp += new KeyEventHandler(ChangePasswordWindow_PreviewKeyUp);

         this.Closing += new System.ComponentModel.CancelEventHandler(ChangePasswordWindow_Closing);
      }

      void ChangePasswordWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (_isFirstPassword &&
            Result != MessageBoxResult.OK)
         {
            if (!ValidateInput())
            {
               e.Cancel = true;
            }
         }
      }

      void ChangePasswordWindow_PreviewKeyUp(object sender, KeyEventArgs e)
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

      void ChangePasswordWindow_Loaded(object sender, RoutedEventArgs e)
      {
         if (IsFirstPassword)
         {
            txtNewPassword1.Focus();
         }
         else
         {
            txtOldPassword.Focus();
         }
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         if (ValidateInput())
         {
            Result = MessageBoxResult.OK;
            this.Close();
         }
      }

      private bool ValidateInput()
      {
         if (!_isFirstPassword)
         {
            if (!AdminAuthHelper.VerifyPassword(txtOldPassword.Password))
            {
               MessageBox.Show(Properties.Resources.N_PasswordNotCorrect, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return false;
            }
         }

         if (txtNewPassword1.Password != txtNewPassword2.Password)
         {
            MessageBox.Show(Properties.Resources.N_PasswordsDoNotMatch, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         return true;
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         Result = MessageBoxResult.Cancel;
         this.Close();
      }
   }
}
