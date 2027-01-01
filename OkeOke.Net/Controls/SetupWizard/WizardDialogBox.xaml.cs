using System;
using System.Windows;
using System.Windows.Navigation;

namespace OkeOke.Net.Controls
{
    public partial class WizardDialogBox : NavigationWindow
    {
        public WizardDialogBox()
        {
            InitializeComponent();

            this.Title = Properties.Resources.N_ConfigAppSetting;

            // Launch the wizard
            WizardLauncher wizardLauncher = new WizardLauncher();
            wizardLauncher.WizardReturn += new WizardReturnEventHandler(wizardLauncher_WizardReturn);
            this.Navigate(wizardLauncher);
        }

        void wizardLauncher_WizardReturn(object sender, WizardReturnEventArgs e)
        {
            //// Handle wizard return
            //this.wizardData = e.Data as WizardData;
            //if (this.DialogResult == null)
            //{
            //    this.DialogResult = (e.Result == WizardResult.Finished);
            //}
           this.DialogResult = true;
        }
    }
}