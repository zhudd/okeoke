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
using System.Windows.Navigation;
using System.Windows.Shapes;
using OkeOke.Common;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for MixerSettingUserControl.xaml
   /// </summary>
   public partial class MixerSettingUserControl : UserControl
   {
      private MixerSetting _setting { get { return this.DataContext as MixerSetting; } }

      public MixerSettingUserControl()
      {
         InitializeComponent();

         this.Loaded += new RoutedEventHandler(MixerSettingUserControl_Loaded);

         this.DataContextChanged += new DependencyPropertyChangedEventHandler(MixerSettingUserControl_DataContextChanged);
      }

      void MixerSettingUserControl_Loaded(object sender, RoutedEventArgs e)
      {
         //btnApplyDefaultChorusSetting.ContextMenu.Width = btnApplyDefaultChorusSetting.ActualWidth; // context menu should be the same width as button
         btnApplyDefaultChorusSetting.ContextMenuOpening += new ContextMenuEventHandler(btnApplyDefaultChorusSetting_ContextMenuOpening);
         btnApplyDefaultChorusSetting.PreviewMouseLeftButtonUp += new MouseButtonEventHandler(btnApplyDefaultChorusSetting_PreviewMouseLeftButtonUp);

         //btnApplyDefaultEchoSetting.ContextMenu.Width = btnApplyDefaultEchoSetting.ActualWidth; // context menu should be the same width as button
         btnApplyDefaultEchoSetting.ContextMenuOpening += new ContextMenuEventHandler(btnApplyDefaultEchoSetting_ContextMenuOpening);
         btnApplyDefaultEchoSetting.PreviewMouseLeftButtonUp += new MouseButtonEventHandler(btnApplyDefaultEchoSetting_PreviewMouseLeftButtonUp);
      }

      void btnApplyDefaultEchoSetting_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         btnApplyDefaultEchoSetting.ContextMenu.PlacementTarget = btnApplyDefaultEchoSetting;
         btnApplyDefaultEchoSetting.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
         ContextMenuService.SetPlacement(btnApplyDefaultEchoSetting, System.Windows.Controls.Primitives.PlacementMode.Bottom);
         btnApplyDefaultEchoSetting.ContextMenu.IsOpen = true;
      }

      void btnApplyDefaultEchoSetting_ContextMenuOpening(object sender, ContextMenuEventArgs e)
      {
         btnApplyDefaultEchoSetting.ContextMenu.IsOpen = false;
      }

      void btnApplyDefaultChorusSetting_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         btnApplyDefaultChorusSetting.ContextMenu.PlacementTarget = btnApplyDefaultChorusSetting;
         btnApplyDefaultChorusSetting.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
         ContextMenuService.SetPlacement(btnApplyDefaultChorusSetting, System.Windows.Controls.Primitives.PlacementMode.Bottom);
         btnApplyDefaultChorusSetting.ContextMenu.IsOpen = true;
      }

      void btnApplyDefaultChorusSetting_ContextMenuOpening(object sender, ContextMenuEventArgs e)
      {
         btnApplyDefaultChorusSetting.ContextMenu.IsOpen = false;
      }

      void MixerSettingUserControl_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         if (_setting != null)
         {
            RefreshChorusSettingBinding();
            RefreshEchoSettingBinding();
         }
      }

      private void RefreshChorusSettingBinding()
      {
         if (_setting.ChorusSetting.UseDefaultOption ||
            _setting.ChorusSetting.Options == null ||
            _setting.ChorusSetting.Options.Count == 0)
         {
            chkChorusOption1.IsChecked = false;

            chkChorusOption2.IsChecked = false;

            chkChorusOption3.IsChecked = false;
         }
         else
         {
            chkChorusOption1.IsChecked = true;
            chorusOption1.DataContext = _setting.ChorusSetting.Options[0];

            if (_setting.ChorusSetting.Options.Count > 1)
            {
               chkChorusOption2.IsChecked = true;
               chorusOption2.DataContext = _setting.ChorusSetting.Options[1];
            }

            if (_setting.ChorusSetting.Options.Count > 2)
            {
               chkChorusOption3.IsChecked = true;
               chorusOption3.DataContext = _setting.ChorusSetting.Options[2];
            }
         }
      }

      private void RefreshEchoSettingBinding()
      {
         if (_setting.EchoSetting.UseDefaultOption ||
            _setting.EchoSetting.Options == null ||
            _setting.EchoSetting.Options.Count == 0)
         {
            chkEchoOption2.IsChecked = false;
            chkEchoOption3.IsChecked = false;
         }
         else
         {
            if (_setting.EchoSetting.Options.Count > 1)
            {
               chkEchoOption2.IsChecked = true;
               echoOption2.DataContext = _setting.EchoSetting.Options[1];
            }

            if (_setting.EchoSetting.Options.Count > 2)
            {
               chkEchoOption3.IsChecked = true;
               echoOption3.DataContext = _setting.EchoSetting.Options[2];
            }
         }
         echoOption1.DataContext = _setting.EchoSetting.Options[0];
      }

      private void chkEchoOption_Checked(object sender, RoutedEventArgs e)
      {
         MixerSetting setting = this.DataContext as MixerSetting;
         if(setting == null)
            return;

         bool isChecked = ((sender as CheckBox).IsChecked != null &&
            (sender as CheckBox).IsChecked.Value);
         
         EchoOptionUserControl control = null;
         int index = 0;
         if (sender == chkEchoOption2)
         {
            control = echoOption2;
            index = 1;

            if (!isChecked)
            {
               chkEchoOption3.IsChecked = false;
            }
         }
         else
         {
            control = echoOption3;
            index = 2;

            if (isChecked)
            {
               chkEchoOption2.IsChecked = true;
            }
         }

         if ((sender as CheckBox).IsChecked != null &&
            (sender as CheckBox).IsChecked.Value)
         {
            control.IsEnabled = true;
            
            if (setting.EchoSetting.Options == null)
               setting.EchoSetting.Options = new List<EchoOption>();

            if (setting.EchoSetting.Options.Count < index + 1)
               setting.EchoSetting.Options.Add(new EchoOption());
            control.DataContext = setting.EchoSetting.Options[index];
         }
         else
         {
            control.IsEnabled = false;
            control.DataContext = null;
            setting.EchoSetting.Options.RemoveRange(index, setting.EchoSetting.Options.Count - index);
         }
      }

      private void chkChorusOption_Checked(object sender, RoutedEventArgs e)
      {
         MixerSetting setting = this.DataContext as MixerSetting;
         if (setting == null)
            return;

         bool isChecked = ((sender as CheckBox).IsChecked != null &&
            (sender as CheckBox).IsChecked.Value);

         ChorusOptionUserControl control = null;
         int index = 0;
         if (sender == chkChorusOption1)
         {
            control = chorusOption1;
            index = 0;
            if (!isChecked)
            {
               setting.ChorusSetting.UseDefaultOption = true;
               chkChorusOption2.IsChecked = false;
               chkChorusOption3.IsChecked = false;
            }
         }
         else if (sender == chkChorusOption2)
         {
            control = chorusOption2;
            index = 1;

            if (!isChecked)
            {
               chkChorusOption3.IsChecked = false;
            }
            else
            {
               chkChorusOption1.IsChecked = true;
            }
         }
         else
         {
            control = chorusOption3;
            index = 2;

            if (isChecked)
            {
               chkChorusOption1.IsChecked = true;
               chkChorusOption2.IsChecked = true;
            }
         }

         if ((sender as CheckBox).IsChecked != null &&
            (sender as CheckBox).IsChecked.Value)
         {
            control.IsEnabled = true;

            if (setting.ChorusSetting.Options == null)
               setting.ChorusSetting.Options = new List<ChorusOption>();
            
            if (setting.ChorusSetting.Options.Count < index + 1)
               setting.ChorusSetting.Options.Add(new ChorusOption(index + 1, index + 1));
            control.DataContext = setting.ChorusSetting.Options[index];
         }
         else
         {
            control.IsEnabled = false;
            control.DataContext = null;
            setting.ChorusSetting.Options.RemoveRange(index, setting.ChorusSetting.Options.Count - index);
         }
      }

      #region sample echo setting
      private void mniShortDelayEcho_Click(object sender, RoutedEventArgs e)
      {
         EchoSetting echoSetting = new EchoSetting(1);
         _setting.EchoSetting.GainIn = echoSetting.GainIn;
         _setting.EchoSetting.GainOut = echoSetting.GainOut;
         _setting.EchoSetting.Options.Clear();
         _setting.EchoSetting.Options.Add(echoSetting.Options[0]);
         _setting.OnPropertyChanged("EchoSetting");

         RefreshEchoSettingBinding();
      }

      private void mniLongerDelayEcho_Click(object sender, RoutedEventArgs e)
      {
         EchoSetting echoSetting = new EchoSetting(2);
         _setting.EchoSetting.GainIn = echoSetting.GainIn;
         _setting.EchoSetting.GainOut = echoSetting.GainOut;
         _setting.EchoSetting.Options.Clear();
         _setting.EchoSetting.Options.Add(echoSetting.Options[0]);
         _setting.OnPropertyChanged("EchoSetting");

         RefreshEchoSettingBinding();
      }

      private void mniMountainDelayEcho_Click(object sender, RoutedEventArgs e)
      {
         EchoSetting echoSetting = new EchoSetting(3);
         _setting.EchoSetting.GainIn = echoSetting.GainIn;
         _setting.EchoSetting.GainOut = echoSetting.GainOut;
         _setting.EchoSetting.Options.Clear();
         _setting.EchoSetting.Options.Add(echoSetting.Options[0]);
         _setting.OnPropertyChanged("EchoSetting");

         RefreshEchoSettingBinding();
      } 
      #endregion

      #region sample chorus setting
      private void mniOneDelayChorus_Click(object sender, RoutedEventArgs e)
      {
         ChorusSetting chorusSetting = new ChorusSetting(1);
         _setting.ChorusSetting.GainIn = chorusSetting.GainIn;
         _setting.ChorusSetting.GainOut = chorusSetting.GainOut;
         _setting.ChorusSetting.Options.Clear();
         _setting.ChorusSetting.Options.AddRange(chorusSetting.Options);
         _setting.OnPropertyChanged("ChorusSetting");

         RefreshChorusSettingBinding();
      }

      private void mniTwoDelaysChorus_Click(object sender, RoutedEventArgs e)
      {
         ChorusSetting chorusSetting = new ChorusSetting(2);
         _setting.ChorusSetting.GainIn = chorusSetting.GainIn;
         _setting.ChorusSetting.GainOut = chorusSetting.GainOut;
         _setting.ChorusSetting.Options.Clear();
         _setting.ChorusSetting.Options.AddRange(chorusSetting.Options);
         _setting.OnPropertyChanged("ChorusSetting");

         RefreshChorusSettingBinding();
      }

      private void mniThreeDelaysChorus_Click(object sender, RoutedEventArgs e)
      {
         ChorusSetting chorusSetting = new ChorusSetting(3);
         _setting.ChorusSetting.GainIn = chorusSetting.GainIn;
         _setting.ChorusSetting.GainOut = chorusSetting.GainOut;
         _setting.ChorusSetting.Options.Clear();
         _setting.ChorusSetting.Options.AddRange(chorusSetting.Options);
         _setting.OnPropertyChanged("ChorusSetting");

         RefreshChorusSettingBinding();
      }
      #endregion

      private void btnDefaultAllPassFilter_Click(object sender, RoutedEventArgs e)
      {
         _setting.AllPassFilterStartFreq = 0;
         _setting.OnPropertyChanged("AllPassFilterStartFreq");

         _setting.AllPassFilterEndFreq = 22;
         _setting.OnPropertyChanged("AllPassFilterEndFreq");
      }

      private void btnDefaultContrast_Click(object sender, RoutedEventArgs e)
      {
         _setting.ContrastEnhancementAmount = 75;
         _setting.OnPropertyChanged("ContrastEnhancementAmount");         
      }
   }
}
