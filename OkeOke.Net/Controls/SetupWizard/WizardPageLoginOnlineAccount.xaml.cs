
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using OkeOke.Net.Utilities;
using OkeOke.Common.Data;

namespace OkeOke.Net.Controls
{
    public partial class WizardPageLoginOnlineAccount : PageFunction<WizardResult>
    {
       Oker _oker;
       
       public WizardPageLoginOnlineAccount(WizardData wizardData)
        {
            InitializeComponent();
            this.Title = Properties.Resources.N_LoginOnlineAccount;
            _oker = new Oker();
            _oker.ID = Guid.NewGuid();
            _oker.DateCreated = DateTime.Now;
            _oker.IsOnline = true;

            // Bind wizard state to UI

            loginOnlineAccountControl.DataContext = _oker;
            //buttonPanel.DataContext = WizardData.Instance;

            buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
            buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
            buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
            buttonPanel.Finish += new EventHandler(buttonPanel_Finish);

            WizardData.Instance.CanCancel = false;
            WizardData.Instance.CanFinish = false;
            WizardData.Instance.CanGoBack = true;
            WizardData.Instance.CanGoNext = true;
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
          if (loginOnlineAccountControl.IsRememberComputer)
             _oker.Token = StaticAccessor.SystemToken;
          else
             _oker.Token = Guid.Empty;

          if (UserAccountHelper.LoginOnlineAccount(_oker, loginOnlineAccountControl))
          {
             StaticAccessor.OkeDBAccessor.AddOker(_oker);
             StaticAccessor.OkeDBAccessor.CurrentOker = _oker;
             StaticAccessor.Configuration.DefaultOkerID = _oker.ID;
             StaticAccessor.Configuration.Save();

             WizardPageCreateOnlineAccountFinished wizardPage2 = new WizardPageCreateOnlineAccountFinished(WizardData.Instance);
             this.NavigationService.Navigate(wizardPage2);
          }
       }
    }
}