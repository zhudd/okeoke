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
using System.IO;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for NewOnlineAccountControl.xaml
   /// </summary>
   public partial class NewOnlineAccountControl : UserControl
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

      public string Password2 { get { return txtPassword2.Password; } }

      public string NickName 
      { 
         get { return txtNickName.Text.Trim(); }
         set { txtNickName.Text = value; }
      }

      public bool IsRememberComputer 
      {
         get { return cbxRememberComputer.IsChecked?? false; }
         set { cbxRememberComputer.IsChecked = value; }
      }

      public bool IsAckUserAgreement { get { return cbxAckUserAgreement.IsChecked ?? false; } }

      public NewOnlineAccountControl()
      {
         InitializeComponent();

         if (File.Exists(AppDomain.CurrentDomain.BaseDirectory + "\\useragreement.txt"))
         {
            using (StreamReader reader = new StreamReader(AppDomain.CurrentDomain.BaseDirectory + "\\useragreement.txt"))
            {
               txtUserAgreement.Text = reader.ReadToEnd();
            }
         }
      }
   }
}
