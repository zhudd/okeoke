namespace OkeOke.Net.Controls
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Navigation;
   using OkeOke.Common.Data;
   using OkeOke.Net.Utilities;

    public partial class WizardPageCreateLocalAccount : PageFunction<WizardResult>
    {
       Oker _oker;

       public WizardPageCreateLocalAccount(WizardData wizardData)
        {
            InitializeComponent();
            this.Title = Properties.Resources.N_CreateNewLocalUser;
            _oker = new Oker();
            _oker.ID = Guid.NewGuid();
            _oker.Active = true;

            // Bind wizard state to UI
            localUserDetails.Oker = _oker;
            //buttonPanel.DataContext = WizardData.Instance;

            buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
            buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
            buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
            buttonPanel.Finish += new EventHandler(buttonPanel_Finish);

            WizardData.Instance.CanCancel = false;
            WizardData.Instance.CanFinish = false;
            WizardData.Instance.CanGoBack = true;
            WizardData.Instance.CanGoNext = true;

            localUserDetails.cbxIsActive.Visibility = Visibility.Hidden;
            localUserDetails.cbxIsDisabled.Visibility = Visibility.Hidden;
            localUserDetails.cbxIsOnline.Visibility = Visibility.Hidden;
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
          if (UserAccountHelper.ValidateNewLocalAccount(localUserDetails))
          {
             _oker = localUserDetails.Oker;

             StaticAccessor.OkeDBAccessor.AddOker(_oker);
             StaticAccessor.Configuration.DefaultOkerID = _oker.ID;
             StaticAccessor.Configuration.Save();

             StaticAccessor.OkeDBAccessor.CurrentOker = _oker;

             // Go to next wizard page
             WizardPageAddFile wizardPage2 = new WizardPageAddFile(WizardData.Instance);
             //wizardPage2.Return += new ReturnEventHandler<WizardResult>(wizardPage_Return);
             this.NavigationService.Navigate(wizardPage2);
          }
       }
    }
}