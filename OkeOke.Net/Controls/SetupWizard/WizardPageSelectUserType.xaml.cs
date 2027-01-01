namespace OkeOke.Net.Controls
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Navigation;
   using OkeOke.Net.Utilities;
   using OkeOke.Common.Data;
   using Facebook;

    public partial class WizardPageSelectUserType : PageFunction<WizardResult>
    {
       public WizardPageSelectUserType(WizardData wizardData)
       {
          try
          {
             InitializeComponent();
             this.Title = Properties.Resources.N_SelectUserType;

             // Bind wizard state to UI
             //this.DataContext = wizardData;
             //buttonPanel.DataContext = WizardData.Instance;

             buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
             buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
             buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
             buttonPanel.Finish += new EventHandler(buttonPanel_Finish);


             WizardData.Instance.CanCancel = false;
             WizardData.Instance.CanFinish = false;
             WizardData.Instance.CanGoBack = false;
             WizardData.Instance.CanGoNext = true;
          }
          catch (Exception ex)
          {
             ExceptionHandler.HandleException(ex);
          }
       }

       void buttonPanel_GoBack(object sender, EventArgs e)
       {
          this.NavigationService.GoBack();
       }

       void buttonPanel_Cancel(object sender, EventArgs e)
       {
          throw new NotImplementedException();
       }

       void buttonPanel_Finish(object sender, EventArgs e)
       {
          throw new NotImplementedException();
       }

       void buttonPanel_GoNext(object sender, EventArgs e)
       {
          switch (userTypeSelector.SelectedType)
          {
             case CreateAccountType.NewLocal:
                WizardPageCreateLocalAccount wizardPagelocal = new WizardPageCreateLocalAccount(WizardData.Instance);
                this.NavigationService.Navigate(wizardPagelocal);
                break;
             case CreateAccountType.NewOnline:
                WizardPageCreateOnlineAccount wizardPageOnline = new WizardPageCreateOnlineAccount(WizardData.Instance);
                this.NavigationService.Navigate(wizardPageOnline);
                break;
             case CreateAccountType.ExistingOnline:
                WizardPageLoginOnlineAccount wizardPageLogin = new WizardPageLoginOnlineAccount(WizardData.Instance);
                this.NavigationService.Navigate(wizardPageLogin);
                break;
             case CreateAccountType.FacebookAcc:
                FacebookOAuthResult result;
                if (FacebookHelper.Login(null, out result))
                {
                   bool existed;
                   string error;
                   Oker oker = FacebookHelper.CreateUser(result.AccessToken, out existed, out error);
                   if (oker != null)
                   {
                      StaticAccessor.OkeDBAccessor.CurrentOker = oker;
                      StaticAccessor.Configuration.DefaultOkerID = oker.ID;
                      StaticAccessor.Configuration.Save();

                      MessageBox.Show(string.Format(Properties.Resources.P_AutoPostFacebookAfterSongUploadedWarning, oker.Name),
                         Properties.Resources.N_Welcome, MessageBoxButton.OK, MessageBoxImage.Information);

                      WizardPageCreateOnlineAccountFinished wizardPage2 = new WizardPageCreateOnlineAccountFinished(WizardData.Instance);
                      this.NavigationService.Navigate(wizardPage2);
                   }
                   else
                   {
                      MessageBox.Show(string.Format(Properties.Resources.P_FailedToLoginFacebook, error),
                                              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Information);
                   }
                }
                break;
          }
       }
    }
}