namespace OkeOke.Net.Controls
{
   using System;
   using System.Windows;
   using System.Windows.Controls;
   using System.Windows.Navigation;
   using OkeOke.Common.Data;
   using OkeOke.Net.Utilities;
   using System.Linq;
   using System.Data.SqlServerCe;

   public partial class WizardPageCreateOnlineAccount : PageFunction<WizardResult>
   {
      Oker _oker;

      public WizardPageCreateOnlineAccount(WizardData wizardData)
      {
         InitializeComponent();
         this.Title = Properties.Resources.N_CreateOnlineAccount;
         _oker = new Oker();
         _oker.ID = Guid.NewGuid();
         while (StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => o.ID == _oker.ID) != null)
         {
            _oker.ID = Guid.NewGuid();
         }
         _oker.DateCreated = DateTime.Now;
         _oker.IsOnline = true;

         // Bind wizard state to UI
         newOnlineAccountControl.DataContext = _oker;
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
         if (newOnlineAccountControl.IsRememberComputer)
            _oker.Token = StaticAccessor.SystemToken;
         else
            _oker.Token = Guid.Empty;

         Guid _saltedPassword;
         if (UserAccountHelper.ValidateNewOnlineAccount(
            _oker,
            newOnlineAccountControl,
            false,
            null,
            null,
            out _saltedPassword))
         {
            if (newOnlineAccountControl.IsRememberComputer)
               _oker.Token = StaticAccessor.SystemToken;
            else
               _oker.Token = Guid.Empty;

            OkerIdentityAccess.Identities[_oker.ID] =
                       new OkerIdentity()
                       {
                          Name = _oker.Name,
                          Email = _oker.Email,
                          SaltedPassword = _saltedPassword,
                          IsRemainLogin = false

                       };

            StaticAccessor.OkeDBAccessor.AddOker(_oker);
            StaticAccessor.Configuration.DefaultOkerID = _oker.ID;
            StaticAccessor.OkeDBAccessor.CurrentOker = _oker;
            StaticAccessor.Configuration.Save();

            // Go to next wizard page
            WizardPageCreateOnlineAccountFinished wizardPage2 = new WizardPageCreateOnlineAccountFinished(WizardData.Instance);
            wizardPage2.Return += new ReturnEventHandler<WizardResult>(wizardPage_Return);
            this.NavigationService.Navigate(wizardPage2);
         }
      }

      public void wizardPage_Return(object sender, ReturnEventArgs<WizardResult> e)
      {
         // If returning, wizard was completed (finished or canceled),
         // so continue returning to calling page
         OnReturn(e);
      } 
   }
}