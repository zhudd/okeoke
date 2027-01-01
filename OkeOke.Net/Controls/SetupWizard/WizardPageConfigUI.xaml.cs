
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using System.Data.Linq;
using System.Linq;
using OkeOke.Net.Cultures;
using System.Collections.Generic;
using System.Globalization;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   public partial class WizardPageConfigUI : PageFunction<WizardResult>
   {
      public WizardPageConfigUI(WizardData wizardData)
      {
         this.Title = Properties.Resources.N_RunSetupTool;
         
         InitializeComponent();

         // Bind wizard state to UI
         this.DataContext = StaticAccessor.Configuration;
         //buttonPanel.DataContext = WizardData.Instance;

         buttonPanel.GoBack += new EventHandler(buttonPanel_GoBack);
         buttonPanel.GoNext += new EventHandler(buttonPanel_GoNext);
         buttonPanel.Cancel += new EventHandler(buttonPanel_Cancel);
         buttonPanel.Finish += new EventHandler(buttonPanel_Finish);

         WizardData.Instance.CanCancel = false;
         WizardData.Instance.CanFinish = false;
         WizardData.Instance.CanGoBack = false;
         WizardData.Instance.CanGoNext = true;

         try
         {
            cboUILanguages.SelectedItem = CultureResources.SupportedCultures.First(c =>
                c.Culture != null && c.Culture.Name.Equals(StaticAccessor.Configuration.CultureInfo, StringComparison.InvariantCultureIgnoreCase));
         }
         catch 
         {
            cboUILanguages.SelectedIndex = 0;
         }

         cboUILanguages.SelectionChanged += new SelectionChangedEventHandler(cboUILanguages_SelectionChanged);

         cboFontSize.ItemsSource = new List<int>(new int[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72, 80 });
         cboTheme.ItemsSource = StaticAccessor.ThemeNames;//WPF.Themes.ThemeManager.GetThemes();

         //Dispatcher.BeginInvoke(new Action(() => 
         //{ var navWindow = Window.GetWindow(this) as NavigationWindow; if (navWindow != null) navWindow.ShowsNavigationUI = false; })); 

         cboAudioDevice.ItemsSource = StaticAccessor.Filters.AudioInputDevices;
         cboVideoDevice.ItemsSource = StaticAccessor.Filters.VideoInputDevices;
      }

      void buttonPanel_GoBack(object sender, EventArgs e)
      {
         //this.NavigationService.GoBack();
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
         string flagFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"portopenned.txt");
         if (System.IO.File.Exists(flagFile))
         {
            // Go to next wizard page
            WizardPageSelectUserType wizardPage2 = new WizardPageSelectUserType(WizardData.Instance);
            this.NavigationService.Navigate(wizardPage2);
            System.IO.File.Delete(flagFile);
         }
         else
         {
            // Go to next wizard page
            WizardPageRunSetupTool wizardPage2 = new WizardPageRunSetupTool(WizardData.Instance);
            this.NavigationService.Navigate(wizardPage2);
         }
      }

      private void cbxPreferPerformance_Checked(object sender, RoutedEventArgs e)
      {
         ZMPlayer.SettingAccessor.Setting.IsPreferPerformance = StaticAccessor.Configuration.IsPreferPerformance;
         ZMPlayer.SettingAccessor.SaveSettings();
      }

      private void btnBackgroundImage_Click(object sender, RoutedEventArgs e)
      {
         System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();
         openFileDialog.Title = Properties.Resources.N_BackgroundImage;
         openFileDialog.Multiselect = false;
         openFileDialog.DefaultExt = "jpg";
         openFileDialog.Filter = "jpg file (*.jpg)|*.jpg|All files (*.*)|*.*";
         openFileDialog.ShowDialog();
         if (!string.IsNullOrEmpty(openFileDialog.FileName))
            StaticAccessor.Configuration.BackgroundImage = openFileDialog.FileName;
      }

      private void cboUILanguages_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         try
         {
            CultureInfo selectedCulture = (cboUILanguages.SelectedItem as CultureInfoMap).Culture;
            if (selectedCulture == null)
            {
               if (MessageBox.Show(Properties.Resources.N_HowToAddMoreLanguage, Properties.Resources.N_MoreLanguage, MessageBoxButton.YesNo, MessageBoxImage.Information)
                   == MessageBoxResult.Yes)
               {
                  OkeOke.Net.Utilities.AppStartHelper.OpenWebpage("http://okeoke.net/morelanguage.html");
               }
               return;
            }
                        
            if (StaticAccessor.KTVRoom != null)
            {
               //string selectedTheme = StaticAccessor.Configuration.UITheme;
               int i = cboTheme.SelectedIndex;
               StaticAccessor.KTVRoom.SetUILanguage(selectedCulture);

               //update theme name
               //StaticAccessor.Configuration.UITheme = selectedTheme;
               cboTheme.SelectedIndex = i;
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
   }
}