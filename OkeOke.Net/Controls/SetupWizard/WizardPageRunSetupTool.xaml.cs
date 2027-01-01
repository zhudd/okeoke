namespace OkeOke.Net.Controls
{
    using System;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Navigation;

   public partial class WizardPageRunSetupTool : PageFunction<WizardResult>
   {
      public WizardPageRunSetupTool(WizardData wizardData)
      {
         InitializeComponent();

         this.Title = Properties.Resources.N_RunSetupTool;

         // Bind wizard state to UI
         //this.DataContext = WizardData.Instance;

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
         try
         {
            //run setup tool
            OkeOke.Net.FirewallToolExecuter.ApplyDefault();
            StaticAccessor.Configuration.FirewallToolExecuted = true;
            StaticAccessor.Configuration.Save();

            // Go to next wizard page
            WizardPageSelectUserType wizardPage2 = new WizardPageSelectUserType(WizardData.Instance);
            //wizardPage2.Return += new ReturnEventHandler<WizardResult>(wizardPage_Return);
            this.NavigationService.Navigate(wizardPage2);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
   }
}