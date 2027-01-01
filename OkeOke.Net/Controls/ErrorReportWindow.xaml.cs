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
   /// Interaction logic for ErrorReportWindow.xaml
   /// </summary>
   public partial class ErrorReportWindow : Window
   {
      string _errorReport;
      string _subject;

      public ErrorReportWindow(string subject, string errorReport)
      {
         try
         {
            InitializeComponent();

            _errorReport = errorReport;
            txtErrorReport.Text = _errorReport;
            try
            {
               _subject = subject.Contains("\n") ? subject.Substring(0, subject.IndexOf("\n")) : subject;
            }
            catch { }

            if (StaticAccessor.Configuration != null)
            {
               txtEmail.Text = StaticAccessor.Configuration.FeedbackEmail;

               try
               {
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
               catch { }
            }

            txtExtraDetails.Text = Properties.Resources.N_HowErrorOccursSample;

            this.Closing += new System.ComponentModel.CancelEventHandler(ErrorReportWindow_Closing);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format("{0}\n{1}", ex.Message, ex.StackTrace), "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Application.Current.Shutdown();
         }
      }

      void ErrorReportWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         ReportError();
      }

      public void ReportError()
      {
         try
         {
            if (StaticAccessor.Configuration != null)
            {
               if (txtEmail.Text != StaticAccessor.Configuration.FeedbackEmail)
               {
                  StaticAccessor.Configuration.FeedbackEmail = txtEmail.Text;
                  StaticAccessor.Configuration.Save();

                  _errorReport = string.Format("Email: {0}\n", StaticAccessor.Configuration.FeedbackEmail) +
                     _errorReport;

                  if (txtExtraDetails.Text != Properties.Resources.N_HowErrorOccursSample &&
                     !string.IsNullOrEmpty(txtExtraDetails.Text))
                  {
                     _errorReport = string.Format("Extra details: {0}\n", txtExtraDetails.Text) +
                                        _errorReport;
                  }
               }
            }
            else
            {
               if (!string.IsNullOrEmpty(txtEmail.Text))
                  _errorReport = string.Format("Email: {0}\n", txtEmail.Text) + _errorReport;
            }

            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code;
            bool success;

            string error = client.SendFeedback("support@okeoke.net", _errorReport, _subject, out code, out success);
#if DEBUG
            if (!success)
            {
               MessageBox.Show(error);
               LocalLog.WriteMessage(error);
            }
#endif
         }
         catch { }
      }

      private void ButtonYes_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void ButtonNo_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void txtExtraDetails_GotFocus(object sender, RoutedEventArgs e)
      {
         if (txtExtraDetails.Text == Properties.Resources.N_HowErrorOccursSample)
         {
            txtExtraDetails.Text = string.Empty;
         }
      }
   }
}
