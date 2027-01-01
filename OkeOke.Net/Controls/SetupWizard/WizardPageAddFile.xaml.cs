using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace OkeOke.Net.Controls
{
   public partial class WizardPageAddFile : PageFunction<WizardResult>
    {
       public WizardPageAddFile(WizardData wizardData)
        {
            InitializeComponent();
            this.Title = Properties.Resources.N_AddFiles;

            buttonPanel.Visibility = System.Windows.Visibility.Hidden;

            // Bind wizard state to UI
            this.DataContext = WizardData.Instance;
            buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
            buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
            buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
            buttonPanel.Finish += new EventHandler(buttonPanel_Finish);

            WizardData.Instance.CanCancel = false;
            WizardData.Instance.CanFinish = false;
            WizardData.Instance.CanGoBack = false;
            WizardData.Instance.CanGoNext = false;

            StaticAccessor.Configuration.Save();
        }

       void buttonPanel_GoBack(object sender, EventArgs e)
       {
          throw new NotImplementedException();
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
          throw new NotImplementedException();
       }

       private void btnAddKTV_Click(object sender, RoutedEventArgs e)
       {
          WizardData.Instance.AddKTV = true;
          var navWindow = Window.GetWindow(this) as NavigationWindow;
          if (navWindow != null)
             navWindow.Close();
       }

       private void btnAddMediaClip_Click(object sender, RoutedEventArgs e)
       {
          WizardData.Instance.AddMediaClip = true;
          var navWindow = Window.GetWindow(this) as NavigationWindow;
          if (navWindow != null)
             navWindow.Close();
       }
    }
}