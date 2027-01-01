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
using System.Reflection;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for FeedbackWindow.xaml
   /// </summary>
   public partial class FeedbackWindow : Window
   {
      public FeedbackWindow()
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;

         if (StaticAccessor.Configuration != null)
         {
            txtEmail.Text = StaticAccessor.Configuration.FeedbackEmail;
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.FeedbackEmail))
            {
               if (StaticAccessor.OkeDBAccessor != null && StaticAccessor.OkeDBAccessor.CurrentOker != null)
               {
                  if (!string.IsNullOrEmpty(StaticAccessor.OkeDBAccessor.CurrentOker.Email))
                  {
                     txtEmail.Text = StaticAccessor.OkeDBAccessor.CurrentOker.Email;
                  }
               }
            }
         }
      }

      private void ButtonYes_Click(object sender, RoutedEventArgs e)
      {
         string feedback = string.Empty;
         try
         {
            if (StaticAccessor.Configuration != null)
            {
               if (txtEmail.Text != StaticAccessor.Configuration.FeedbackEmail)
               {
                  StaticAccessor.Configuration.FeedbackEmail = txtEmail.Text;
                  StaticAccessor.Configuration.Save();
               }

               feedback = string.Format("Email: {0}\n", StaticAccessor.Configuration.FeedbackEmail) + txtFeedback.Text;
            }
            else
            {
               feedback = txtFeedback.Text;
            }

            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code;
            bool success;

            string error = client.SendFeedback("letsokok@gmail.com", feedback, "okeoke.net Feedback", out code, out success);
//#if DEBUG
            if (!success)
            {
               MessageBox.Show(error, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               LocalLog.WriteMessage(error);
            }
//#endif
         }
         catch { }

         this.Close();
      }

      private void ButtonNo_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }
   }
}
