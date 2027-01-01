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
using OkeOke.Common;
using OkeOke.SDK;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for AdjustEqualizerWindow.xaml
    /// </summary>
    public partial class AdjustAudioFilterWindow : Window
    {
        public AudioFilterSetting AudioFilterSetting { get; set; }
        private AudioFilterSetting _originalSetting;

        public bool SettingChanged { get; private set; }

        public AdjustAudioFilterWindow()
        {
            InitializeComponent();

            AudioFilterSetting = StaticAccessor.Configuration.SelectedAudioFilterSetting == null ? new AudioFilterSetting() : 
               StaticAccessor.Configuration.SelectedAudioFilterSetting.Clone() as AudioFilterSetting;
            _originalSetting = StaticAccessor.Configuration.SelectedAudioFilterSetting;
            this.DataContext = AudioFilterSetting;
            SettingChanged = false;

            Binding binding = new Binding();
            binding.Source = StaticAccessor.Configuration.AudioFilterSettings.Keys;
            cboSettings.SetBinding(ComboBox.ItemsSourceProperty, binding);

            cboSettings.SelectedItem = StaticAccessor.Configuration.SelectedAudioFilterSettingName;
            btnDelete.IsEnabled = !string.IsNullOrEmpty(StaticAccessor.Configuration.SelectedAudioFilterSettingName);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
           SettingChanged = StaticAccessor.Configuration.SelectedAudioFilterSetting == null ? true :
              !StaticAccessor.Configuration.SelectedAudioFilterSetting.Equals(AudioFilterSetting);
              //!AudioFilterSetting.Equals(_originalSetting);

           if (SettingChanged)
           {
              string name = cboSettings.Text;

              if (!string.IsNullOrEmpty(name) &&
                  StaticAccessor.Configuration.AudioFilterSettings.ContainsKey(name) &&
                  AudioFilterSetting.Equals(StaticAccessor.Configuration.AudioFilterSettings[name]))
              {
                 StaticAccessor.Configuration.SelectedAudioFilterSettingName = name;
                 StaticAccessor.Configuration.SelectedAudioFilterSetting = StaticAccessor.Configuration.AudioFilterSettings[name];
                 AudioFilterSetting = StaticAccessor.Configuration.SelectedAudioFilterSetting.Clone() as AudioFilterSetting;
              }
              else
              {
                 StaticAccessor.Configuration.SelectedAudioFilterSettingName = string.Empty;
                 StaticAccessor.Configuration.SelectedAudioFilterSetting = AudioFilterSetting.Clone() as AudioFilterSetting;
              }
              StaticAccessor.Configuration.Save();
           }

           this.Close();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            AudioFilterSetting.Reset();
            this.DataContext = null;
            this.DataContext = AudioFilterSetting;
        }

        private void btnIncreasePitch_Click(object sender, RoutedEventArgs e)
        {
           if (AudioFilterSetting.PitchOffset < 10)
              AudioFilterSetting.PitchOffset += 1;
        }

        private void btnDecreasePitch_Click(object sender, RoutedEventArgs e)
        {
           if (AudioFilterSetting.PitchOffset > -10)
              AudioFilterSetting.PitchOffset -= 1;
        }

        private void btnResetPitch_Click(object sender, RoutedEventArgs e)
        {
           AudioFilterSetting.PitchOffset = 0;
        }

        private void btnSaveCurrentSetting_Click(object sender, RoutedEventArgs e)
        {
           string name = cboSettings.Text;

           if(string.IsNullOrEmpty(name))
           {
              MessageBox.Show(Properties.Resources.N_SettingNameIsEmpty, Properties.Resources.N_EmptySettingName, MessageBoxButton.OK, MessageBoxImage.Warning);
              return;
           }

           if (StaticAccessor.Configuration.AudioFilterSettings.ContainsKey(name) &&
              !AudioFilterSetting.Equals(StaticAccessor.Configuration.AudioFilterSettings[name]))
           {
              MessageBoxResult result = MessageBox.Show(Properties.Resources.N_OverwriteSettingWarning, Properties.Resources.N_SettingAlreadyExists, MessageBoxButton.YesNo, MessageBoxImage.Error);
              if (result == MessageBoxResult.No)
                 return;
           }

           if (!StaticAccessor.Configuration.AudioFilterSettings.ContainsKey(name))
           {
              StaticAccessor.Configuration.AudioFilterSettings.Add(name, AudioFilterSetting);
           }
           else
           {
              StaticAccessor.Configuration.AudioFilterSettings[name] = AudioFilterSetting;
           }
           StaticAccessor.Configuration.SelectedAudioFilterSettingName = name;
           StaticAccessor.Configuration.SelectedAudioFilterSetting = AudioFilterSetting.Clone() as AudioFilterSetting;
           StaticAccessor.Configuration.Save();

           SettingChanged = !AudioFilterSetting.Equals(_originalSetting);

           this.Close();
        }

        private void cboSettings_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
           if (cboSettings.SelectedItem != null)
           {
              string name = cboSettings.SelectedItem.ToString();
              if (!string.IsNullOrEmpty(name) &&
                 StaticAccessor.Configuration.AudioFilterSettings.ContainsKey(name))
              {
                 _originalSetting = StaticAccessor.Configuration.AudioFilterSettings[name];
                 AudioFilterSetting = _originalSetting.Clone() as AudioFilterSetting;

                 this.DataContext = null;
                 this.DataContext = AudioFilterSetting;
                 SettingChanged = false;
              }
           }

           btnDelete.IsEnabled = cboSettings.SelectedItem != null && !string.IsNullOrEmpty(cboSettings.SelectedItem.ToString());
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
           string name = cboSettings.SelectedItem.ToString();
           if (!string.IsNullOrEmpty(name) &&
              StaticAccessor.Configuration.AudioFilterSettings.ContainsKey(name))
           {
              MessageBoxResult result = MessageBox.Show(string.Format(Properties.Resources.P_ConfirmDeleteSetting, name),
                 Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Question);
              if (result == MessageBoxResult.Yes)
              {
                 StaticAccessor.Configuration.AudioFilterSettings.Remove(name);
                 if (StaticAccessor.Configuration.SelectedAudioFilterSettingName == name)
                 {
                    StaticAccessor.Configuration.SelectedAudioFilterSettingName = string.Empty;
                    StaticAccessor.Configuration.SelectedAudioFilterSetting = new AudioFilterSetting();
                    
                    StaticAccessor.Configuration.Save();
                 }

                 _originalSetting = StaticAccessor.Configuration.SelectedAudioFilterSetting;
                 AudioFilterSetting = _originalSetting.Clone() as AudioFilterSetting;

                 this.DataContext = null;
                 this.DataContext = AudioFilterSetting;
                 SettingChanged = false;

                 cboSettings.ItemsSource = null;

                 Binding binding = new Binding();
                 binding.Source = StaticAccessor.Configuration.AudioFilterSettings.Keys;
                 cboSettings.SetBinding(ComboBox.ItemsSourceProperty, binding);

                 if (!string.IsNullOrEmpty(StaticAccessor.Configuration.SelectedAudioFilterSettingName))
                    cboSettings.SelectedItem = StaticAccessor.Configuration.SelectedAudioFilterSettingName;
                 else
                    cboSettings.SelectedItem = null;
                 btnDelete.IsEnabled = !string.IsNullOrEmpty(StaticAccessor.Configuration.SelectedAudioFilterSettingName);
              }
           }
        }
    }
}
