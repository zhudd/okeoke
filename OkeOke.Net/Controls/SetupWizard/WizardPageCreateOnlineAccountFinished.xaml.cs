namespace OkeOke.Net.Controls
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Navigation;
   using OkeOke.Net.Utilities;

    public partial class WizardPageCreateOnlineAccountFinished : PageFunction<WizardResult>
    {
       public WizardPageCreateOnlineAccountFinished(WizardData wizardData)
        {
            InitializeComponent();
            
            // Bind wizard state to UI
            //this.DataContext = WizardData.Instance;
            this.Title = Properties.Resources.N_CreateOnlineAccount;

            //buttonPanel.DataContext = WizardData.Instance;

            buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
            buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
            buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
            buttonPanel.Finish += new EventHandler(buttonPanel_Finish);

            WizardData.Instance.CanCancel = false;
            WizardData.Instance.CanFinish = false;
            WizardData.Instance.CanGoBack = false;
            WizardData.Instance.CanGoNext = true;

            if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
            {
               txtStepDescription.Text = string.Format(Properties.Resources.P_NewFacebookAccountWelcome, StaticAccessor.OkeDBAccessor.CurrentOker.Name);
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
          // Go to next wizard page
          WizardPageAddFile wizardPage2 = new WizardPageAddFile(WizardData.Instance); 
          this.NavigationService.Navigate(wizardPage2);
       }

        
    }
}