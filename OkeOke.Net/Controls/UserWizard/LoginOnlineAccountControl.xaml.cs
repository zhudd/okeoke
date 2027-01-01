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
   /// Interaction logic for LoginOnlineAccountControl.xaml
   /// </summary>
   public partial class LoginOnlineAccountControl : UserControl
   {
      public string UserName
      {
         get { return txtName.Text.Trim(); }
         set { txtName.Text = value; }
      }

      public string Email 
      {
         get { return txtEmail.Text.Trim(); }
         set { txtEmail.Text = value; }
      }

      public string Password { get { return txtPassword.Password; } }

      public bool IsRememberComputer { get { return cbxRememberComputer.IsChecked ?? false; } }

      public LoginOnlineAccountControl()
      {
         InitializeComponent();
      }
   }
}
