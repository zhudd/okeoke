using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Management;
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Net;
using OkeOke.Net.ValidationRules;
using OkeOke.Net.Converters;
using System.Globalization;
using System.ComponentModel;
using OkeOke.Common.Data;
using OkeOke.Net.Cultures;
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for ConfigurationWindow.xaml
    /// </summary>
    public partial class ConfigurationWindow : Window
    {
       ObservableCollection<FontFamily> _availableFonts = new ObservableCollection<FontFamily>();

       ObservableCollection<string> _deinterlaceOptions = new ObservableCollection<string>();

       BusyModel _busyModel = new BusyModel();

        public ConfigurationWindow()
        {
            InitializeComponent();

            busyIndicator.DataContext = _busyModel;
            
            this.DataContext = StaticAccessor.Configuration;

            this.ContentRendered += new EventHandler(ConfigurationWindow_ContentRendered);
            this.Closing += new System.ComponentModel.CancelEventHandler(ConfigurationWindow_Closing);

            try
            {
               FontFamily font = new FontFamily(StaticAccessor.Configuration.MPlayerFontName);
               _availableFonts.Add(font);
            }
            catch { }
            cboMessageFont.ItemsSource = _availableFonts;
            cboLRCFont.ItemsSource = _availableFonts;


//yadif  normal
//-vf-add yadif 
//Yet another deinterlacing filter
 

//yadif double framerate
//-vf-add yadif=1
//Yet another deinterlacing filter (double framerate)

//kerndeint
//-vf-add kerndeint=5 
// Donald Graft’s adaptive kernel deinterlacer. Deinterlaces parts of a video if a configurable threshold is exceeded.


//linear blend
//-vf-add pp=lb 
//Linear blend deinterlacing filter that deinterlaces the given block by filtering all lines with a (1 2 1) filter.


//lowpass5
//-vf-add pp=l5
//Vertically applied FIR lowpass deinterlacing filter that deinterlaces the given block by filtering all lines with a (-1 2 6 2 -1) filter.

            _deinterlaceOptions.Add(Properties.Resources.N_None);
            _deinterlaceOptions.Add("linear blend");
            _deinterlaceOptions.Add("lowpass5");
            _deinterlaceOptions.Add("yadif  normal");
            _deinterlaceOptions.Add("yadif double framerate");
            _deinterlaceOptions.Add("kerndeint");

            cboDeinterlaceSetting.ItemsSource = _deinterlaceOptions;

            cboAudioCompressor.ItemsSource = StaticAccessor.Filters.AudioCompressors;
            cboAudioDevice.ItemsSource = StaticAccessor.Filters.AudioInputDevices;
            cboVideoCompressor.ItemsSource = StaticAccessor.Filters.VideoCompressors;
            cboVideoDevice.ItemsSource = StaticAccessor.Filters.VideoInputDevices;

            this.Owner = StaticAccessor.KTVRoom;

            this.PreviewKeyUp += new KeyEventHandler(ConfigurationWindow_PreviewKeyUp);

            tabCommercialModeSetting.DataContext = AdminSetting.Instance;
            txtComputerID.Text = StaticAccessor.SystemID.ToString();
        }

        void ConfigurationWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
           if (e.Key == Key.Escape || e.Key == Key.Enter)
           {
              this.Close();
           }
        }
        
        void ConfigurationWindow_ContentRendered(object sender, EventArgs e)
        {

            System.Windows.Data.Binding binding;

            //#region SelectedPlayer
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("SelectedPlayer");
            //binding.Mode = BindingMode.TwoWay;
            //binding.ValidationRules.Add(new PlayerLocationRule());
            //txtMPlayerLocation.SetBinding(TextBox.TextProperty, binding); 
            //#endregion

            //#region RecordedKTVFolder
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("RecordedKTVFolder");
            //binding.Mode = BindingMode.TwoWay; 
            //binding.ValidationRules.Add(new DiskFolderRule());
            ////txtRecordFolder.SetBinding(TextBox.TextProperty, binding); 
            //#endregion

            //#region My DB
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("MyDatabaseLocation");
            //binding.Mode = BindingMode.TwoWay;
            //binding.ValidationRules.Add(new OkeDBRule());
            //txtMyDBLocation.SetBinding(TextBox.TextProperty, binding);
            //#endregion

            //#region Master DB
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("MasterDatabaseLocation");
            //binding.Mode = BindingMode.TwoWay;
            //binding.ValidationRules.Add(new OkeDBRule());
            //txtMasterDBLocation.SetBinding(TextBox.TextProperty, binding);
            //#endregion

            //#region EnableVirtualKeyboard
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("EnableVirtualKeyboard");
            //binding.Mode = BindingMode.TwoWay;
            //cbxEnableVirtualKeyboard.SetBinding(CheckBox.IsCheckedProperty, binding); 
            //#endregion

            #region play mode
            binding = new Binding();
            List<string> playModes = new List<string>();
            PlayModeConverter playModeConverter = new PlayModeConverter();
            foreach (PlayMode mode in Enum.GetValues(typeof(PlayMode)))
            {
                playModes.Add(playModeConverter.Convert(mode, typeof(string), null, null).ToString());
            }
            binding.Source = playModes;

            binding.Mode = BindingMode.OneWay;
            //binding.Converter = new PlayModeConverter(); 
            cboPlayMode.SetBinding(ComboBox.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = StaticAccessor.Configuration;
            binding.Path = new PropertyPath("PlayMode");
            binding.Mode = BindingMode.TwoWay;
            binding.Converter = new PlayModeConverter();
            cboPlayMode.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            #region default Oker
            try
            {
               if (StaticAccessor.OkeDBAccessor.Database == null)
               { cboDefaultUser.IsEnabled = false; }
               else
               {
                  binding = new Binding();
                  binding.Source = (from oker in StaticAccessor.OkeDBAccessor.Database.Oker
                                    where oker.Active
                                    select oker).ToList();

                  binding.Mode = BindingMode.OneWay;
                  cboDefaultUser.SetBinding(ComboBox.ItemsSourceProperty, binding);
                  cboDefaultUser.DisplayMemberPath = "Name";

                  binding = new Binding();
                  binding.Source = StaticAccessor.Configuration;
                  binding.Path = new PropertyPath("DefaultOkerID");
                  binding.Mode = BindingMode.TwoWay;
                  binding.Converter = OkeOke.Net.Converters.ConvertersHolder.OkerID2OkerConverter;
                  cboDefaultUser.SetBinding(ComboBox.SelectedItemProperty, binding);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
               cboDefaultUser.IsEnabled = false;
            }
            #endregion

            #region Auto Max Display
            //get list of monitors
            //ManagementObjectSearcher searcher = new ManagementObjectSearcher("select * from " + "Win32_DesktopMonitor");
            //List<string> monitors = new List<string>();
            //foreach (ManagementObject mobj in searcher.Get())
            //{
            //    Win32_DesktopMonitor 
            //    monitors.Add(mobj.Path.ToString());
            //}

            ObservableCollection<string> screens = new ObservableCollection<string>();
            screens.Add(Properties.Resources.N_NotMaximizePlayer);
            screens.Add(Properties.Resources.N_PrimaryDisplay);
            screens.Add(Properties.Resources.N_SecondaryDisplay);

            binding = new Binding();
            binding.Source = screens;
            cboAutoMaxMonitor.SetBinding(ComboBox.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = StaticAccessor.Configuration;
            binding.Path = new PropertyPath("AutoMaxPlayer");

            binding.Converter = ConvertersHolder.AutoMaxPlayerConverter;
            binding.Mode = BindingMode.TwoWay;
            cboAutoMaxMonitor.SetBinding(ComboBox.SelectedItemProperty, binding);

           //main UI
            ObservableCollection<string> screens2 = new ObservableCollection<string>();
            screens2.Add(Properties.Resources.N_NotMaximizeMainUI);
            screens2.Add(Properties.Resources.N_PrimaryDisplay4MainUI);
            screens2.Add(Properties.Resources.N_SecondaryDisplay4MainUI);

            binding = new Binding();
            binding.Source = screens2;
            cboAutoMaxMonitorMainUI.SetBinding(ComboBox.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = StaticAccessor.Configuration;
            binding.Path = new PropertyPath("AutoMaxMainUI");

            binding.Converter = AutoMaxMainUIConverter.Instance;
            binding.Mode = BindingMode.TwoWay;
            cboAutoMaxMonitorMainUI.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            #region Search option
            ObservableCollection<string> searchOptions = new ObservableCollection<string>();
            searchOptions.Add(Properties.Resources.N_MatchWholeString);
            searchOptions.Add(Properties.Resources.N_MatchFromStart);
            searchOptions.Add(Properties.Resources.N_MatchAnySubstring);

            binding = new Binding();
            binding.Source = searchOptions;
            cboSearchOption.SetBinding(ComboBox.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = StaticAccessor.Configuration;
            binding.Path = new PropertyPath("QuickSearchOption");
 
            binding.Converter = ConvertersHolder.QuickSearchOptionConverter;
            binding.Mode = BindingMode.TwoWay;
            cboSearchOption.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

            //#region N_AutoDisableMIC
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("AutoDisableMIC");
            //binding.Mode = BindingMode.TwoWay;
            ////cbxAutoDisableMIC.SetBinding(CheckBox.IsCheckedProperty, binding);
            //#endregion

            //#region N_ShowMediaClipSelection
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("ShowMediaClipSelection");
            //binding.Mode = BindingMode.TwoWay;
            //cbxShowMediaClipSelection.SetBinding(CheckBox.IsCheckedProperty, binding);
            //#endregion

            //#region ShowMyPerformanceSelection
            //binding = new Binding();
            //binding.Source = StaticAccessor.Configuration;
            //binding.Path = new PropertyPath("ShowMyPerformanceSelection");
            //binding.Mode = BindingMode.TwoWay;
            //cbxShowMyPerformanceSelection.SetBinding(CheckBox.IsCheckedProperty, binding);
            //#endregion

            cbxSaveMPlayerOutput.IsChecked = OkeOke.ZMPlayer.SettingAccessor.Setting.DebugLevel > 0;
            cbxStretchFullScreen.IsChecked = OkeOke.ZMPlayer.SettingAccessor.Setting.StretchFullScreen;

            #region BitRate
            binding = new Binding();
            binding.Source = new uint[]{128, 160, 192, 224, 256, 320};
            cboBitRate.SetBinding(ComboBox.ItemsSourceProperty, binding);

            binding = new Binding();
            binding.Source = StaticAccessor.Configuration;
            binding.Path = new PropertyPath("BitRate");
            
            binding.Mode = BindingMode.TwoWay;
            cboBitRate.SetBinding(ComboBox.SelectedItemProperty, binding);
            #endregion

           List<string> locations = new List<string>();
           locations.Add(Properties.Resources.N_UpperLeftCorner);
           locations.Add(Properties.Resources.N_LowerLeftCorner);
           cboMessageLocation.ItemsSource = locations;

           cboMessageSize.ItemsSource = new List<int>(new int[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72, 80 });
           cboLRCSize.ItemsSource = new List<int>(new int[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72, 80 });

           try
           {
              cboUILanguages.SelectedItem = CultureResources.SupportedCultures.First(c =>
                 c.Culture.Name.Equals(StaticAccessor.Configuration.CultureInfo, StringComparison.InvariantCultureIgnoreCase));
           }
           catch
           {
              cboUILanguages.SelectedIndex = 0;
           }
           cboUILanguages.SelectionChanged += new SelectionChangedEventHandler(cboUILanguages_SelectionChanged);

           cboFontSize.ItemsSource = new List<int>(new int[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72, 80 });
           cboTheme.ItemsSource = StaticAccessor.ThemeNames; //WPF.Themes.ThemeManager.GetThemes();

           cboControlButtonTextSize.ItemsSource = new List<int>(new int[] { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72, 80 });

           StaticAccessor.Configuration.PropertyChanged += new PropertyChangedEventHandler(Configuration_PropertyChanged);
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        void ConfigurationWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StaticAccessor.Configuration.Save();
            AdminSetting.Save();

            StaticAccessor.Recorder.BitRate = StaticAccessor.Configuration.BitRate;
        }

        private void btnPlayerLocation_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
            dlg.Title = Properties.Resources.N_SelectPlayer;
            dlg.DefaultExt = "exe";
            dlg.Filter = "Player (*.exe)|*.exe";
            dlg.Multiselect = false;
            if(System.IO.File.Exists(StaticAccessor.Configuration.SelectedPlayerPath))
            {
                //dlg.InitialDirectory = System.IO.Directory.GetDirectoryRoot(StaticAccessor.Configuration.SelectedPlayer);
                dlg.FileName = StaticAccessor.Configuration.SelectedPlayerPath;
            }
            dlg.ShowDialog();
            
            if(!string.IsNullOrEmpty(dlg.FileName))
            {
                txtMPlayerLocation.Text = StaticAccessor.Configuration.HideDiskName && dlg.FileName[0] == AppDomain.CurrentDomain.BaseDirectory[0] ? dlg.FileName.Substring(2) : dlg.FileName;

                BindingExpression be = BindingOperations.GetBindingExpression(txtMPlayerLocation, TextBox.TextProperty);
                be.UpdateSource();
            }
        }

        private void btnRecordFolder_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog();

            if (System.IO.Directory.Exists(StaticAccessor.Configuration.RecordedKTVFolder))
            {
                dlg.SelectedPath = StaticAccessor.Configuration.RecordedKTVFolder;
            }

            if(dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                txtRecordFolder.Text = StaticAccessor.Configuration.HideDiskName && dlg.SelectedPath[0] == AppDomain.CurrentDomain.BaseDirectory[0] ? dlg.SelectedPath.Substring(2) : dlg.SelectedPath;

                BindingExpression be = BindingOperations.GetBindingExpression(txtRecordFolder, TextBox.TextProperty);
                be.UpdateSource();
            }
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

        private void btnLRCBackgroundImage_Click(object sender, RoutedEventArgs e)
        {
           System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();
           openFileDialog.Title = Properties.Resources.N_BackgroundImage;
           openFileDialog.Multiselect = false;
           openFileDialog.DefaultExt = "jpg";
           openFileDialog.Filter = "jpg file (*.jpg)|*.jpg|All files (*.*)|*.*";
           openFileDialog.ShowDialog();
           if (!string.IsNullOrEmpty(openFileDialog.FileName))
              StaticAccessor.Configuration.LRCBackgroundImage = openFileDialog.FileName;
        }

        private void cbxShowMediaClipSelection_CheckChangeded(object sender, RoutedEventArgs e)
        {
            StaticAccessor.Configuration.OnShowMediaClipSelectionChanged();
        }

        private void cbxShowMyPerformanceSelection_CheckChangeded(object sender, RoutedEventArgs e)
        {
            StaticAccessor.Configuration.OnShowMyPerformanceSelectionChanged();
        }

        private void cbxEnableVirtualKeyboard_Checked(object sender, RoutedEventArgs e)
        {
            StaticAccessor.Configuration.OnVKeyboardVisibilityChanged();
        }

        private void btnMyDBLocation_Click(object sender, RoutedEventArgs e)
        {
            System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
            dlg.Title = Properties.Resources.N_SelectMyOkeDB;
            dlg.DefaultExt = "sdf";
            dlg.Filter = "OkeOke Database (*.sdf)|*.sdf";
            dlg.Multiselect = false;
            if (System.IO.File.Exists(StaticAccessor.Configuration.MyDatabasePath))
            {
                dlg.FileName = StaticAccessor.Configuration.MyDatabasePath;
            }
            dlg.ShowDialog();

            if (!string.IsNullOrEmpty(dlg.FileName))
            {
                txtMyDBLocation.Text = StaticAccessor.Configuration.HideDiskName && dlg.FileName[0] == AppDomain.CurrentDomain.BaseDirectory[0] ? dlg.FileName.Substring(2) : dlg.FileName;

                BindingExpression be = BindingOperations.GetBindingExpression(txtMyDBLocation, TextBox.TextProperty);
                be.UpdateSource();
            }
        }

        private void btnMasterDBLocation_Click(object sender, RoutedEventArgs e)
        {
           System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
            dlg.Title = Properties.Resources.N_SelectMasterOkeDB;
            dlg.DefaultExt = "sdf";
            dlg.Filter = "OkeOke Database (*.sdf)|*.sdf";
            dlg.Multiselect = false;
            if (System.IO.File.Exists(StaticAccessor.Configuration.MasterDatabasePath))
            {
               dlg.FileName = StaticAccessor.Configuration.MasterDatabasePath;
            }
            dlg.ShowDialog();

            if (!string.IsNullOrEmpty(dlg.FileName))
            {
                txtMasterDBLocation.Text = StaticAccessor.Configuration.HideDiskName && dlg.FileName[0] == AppDomain.CurrentDomain.BaseDirectory[0] ? dlg.FileName.Substring(2) : dlg.FileName;

                BindingExpression be = BindingOperations.GetBindingExpression(txtMasterDBLocation, TextBox.TextProperty);
                be.UpdateSource();
            }
        }

        private void txtMPlayerLocation_TextChanged(object sender, TextChangedEventArgs e)
        {
           if (OkeOke.ZMPlayer.SettingAccessor.Setting.MPlayerPath != txtMPlayerLocation.Text)
           {
              OkeOke.ZMPlayer.SettingAccessor.Setting.MPlayerPath = txtMPlayerLocation.Text;
              OkeOke.ZMPlayer.SettingAccessor.SaveSettings();
           }
        }

        private void txtRegCode_TextChanged(object sender, TextChangedEventArgs e)
        {
           bool valid = false;
           try
           {
              Guid id = new Guid((sender as TextBox).Text);
              string regSalt = Environment.GetEnvironmentVariable("OKEOKE_REG_SALT") ?? string.Empty;
              valid = !string.IsNullOrEmpty(regSalt) && id == new Guid(MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString() + regSalt));
           }
           catch { }

           if (valid)
              lblInvalidRegCode.Visibility = System.Windows.Visibility.Collapsed;
           else
              lblInvalidRegCode.Visibility = System.Windows.Visibility.Visible;

           StaticAccessor.KTVRoom.ClearRegCodeStatus();

           LocalLog.WriteMessage(string.Format("Reg code is changed to {0}", (sender as TextBox).Text));
        }

        private void btnConfigShortcut_Click(object sender, RoutedEventArgs e)
        {
           ConfigShortcutWindow window = new ConfigShortcutWindow();
           window.ShowDialog();
        }

        private void cbxSaveMPlayerOutput_CheckedChanged(object sender, RoutedEventArgs e)
        {
           OkeOke.ZMPlayer.SettingAccessor.Setting.DebugLevel = (cbxSaveMPlayerOutput.IsChecked != null && cbxSaveMPlayerOutput.IsChecked .Value ? 1 : 0);
           OkeOke.ZMPlayer.SettingAccessor.SaveSettings();
        }

        private void cbxStretchFullScreen_CheckedChanged(object sender, RoutedEventArgs e)
        {
           OkeOke.ZMPlayer.SettingAccessor.Setting.StretchFullScreen = (cbxStretchFullScreen.IsChecked != null && cbxStretchFullScreen.IsChecked.Value);
           OkeOke.ZMPlayer.SettingAccessor.SaveSettings();
        }

        private void btnSearchOptionDetail_Click(object sender, RoutedEventArgs e)
        {
           MessageBox.Show(Properties.Resources.N_AboutSearchModeDetails, Properties.Resources.N_AboutSearchMode, MessageBoxButton.OK, MessageBoxImage.None);
        }

        private void txtPort_TextChanged(object sender, TextChangedEventArgs e)
        {
           if (string.IsNullOrEmpty(txtPort.Text))
              return;

           int port;
           bool failed = false;
           if (!int.TryParse(txtPort.Text, out port))
              failed = true;
           else if (port < 0 || port > 65535)
              failed = true;

           if (failed)
           {
              MessageBox.Show(Properties.Resources.E_InvalidHttpPort, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
              txtPort.Text = StaticAccessor.Configuration.HttpPort.ToString();
           }
           else
           {
              //txtWebAddress.Text = string.Format("http://{0}:{1}", Environment.MachineName, txtPort.Text);

              try
              {
                 remoteLinkText.Text = string.Format("http://{0}:{1}", Environment.MachineName, txtPort.Text);
                 remoteLink.NavigateUri = new Uri(remoteLinkText.Text);
              }
              catch
              {
                 remoteLinkText.Text = string.Format("http://{0}:{1}", "Use_Machine_IPAddress_Here", txtPort.Text);
                 remoteLink.NavigateUri = new Uri(remoteLinkText.Text);
              }
           }
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
           OkeOke.Net.Utilities.AppStartHelper.OpenWebpage(e.Uri.AbsoluteUri);
           e.Handled = true;
        }

        private void cboMessageFont_GotFocus(object sender, RoutedEventArgs e)
        {
           if (_availableFonts.Count > 1)
              return;

           Cursor = Cursors.Wait;
           foreach (FontFamily family in System.Windows.Media.Fonts.SystemFontFamilies)
           {
              bool success = false;
              try
              {
                 string fontName = Converters.FontFamilyToNameConverter.Instance.Convert(family, typeof(FontFamily), null, null).ToString();
                 FontFamily family2 = new FontFamily(fontName);
                 if (family2 == null)
                    throw new Exception("failed");

                 FormattedText formattedText = new FormattedText(
                     fontName,
                     CultureInfo.GetCultureInfo("en-us"),
                     FlowDirection.LeftToRight,
                     new Typeface(family.ToString()),
                     16,
                     Brushes.Black
                     );

                 //test if font can render the text
                 double txtWidth = formattedText.WidthIncludingTrailingWhitespace;

                 success = txtWidth > 0;
              }
              catch
              {
              }
              finally 
              {
                 if (success && !_availableFonts.Contains(family))
                    _availableFonts.Add(family);
              }
           }
           Cursor = Cursors.Arrow;
        }

        private void cboLRCFont_GotFocus(object sender, RoutedEventArgs e)
        {
           if (_availableFonts.Count > 1)
              return;

           Cursor = Cursors.Wait;
           foreach (FontFamily family in System.Windows.Media.Fonts.SystemFontFamilies)
           {
              bool success = false;
              try
              {
                 string fontName = Converters.FontFamilyToNameConverter.Instance.Convert(family, typeof(FontFamily), null, null).ToString();
                 FontFamily family2 = new FontFamily(fontName);
                 if (family2 == null)
                    throw new Exception("failed");

                 FormattedText formattedText = new FormattedText(
                     fontName,
                     CultureInfo.GetCultureInfo("en-us"),
                     FlowDirection.LeftToRight,
                     new Typeface(family.ToString()),
                     16,
                     Brushes.Black
                     );

                 //test if font can render the text
                 double txtWidth = formattedText.WidthIncludingTrailingWhitespace;

                 success = txtWidth > 0;
              }
              catch
              {
              }
              finally
              {
                 if (success && !_availableFonts.Contains(family))
                    _availableFonts.Add(family);
              }
           }
           Cursor = Cursors.Arrow;
        }

        private void btnResetServer_Click(object sender, RoutedEventArgs e)
        {
           Cursor = Cursors.Wait;
           try
           {
              if (StaticAccessor.KTVRoom != null)
              {
                 StaticAccessor.KTVRoom.StopHttpServer();
                 StaticAccessor.KTVRoom.StartHttpServer();
              }
           }
           catch { }

           Cursor = Cursors.Arrow;
        }

        private void cbxPreferPerformance_Checked(object sender, RoutedEventArgs e)
        {
           ZMPlayer.SettingAccessor.Setting.IsPreferPerformance = StaticAccessor.Configuration.IsPreferPerformance;
           ZMPlayer.SettingAccessor.SaveSettings();
        }

        private void btnWhatIsAirRemote_Click(object sender, RoutedEventArgs e)
        {
           string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Properties.Resources.N_Error == "Error" ? "readme.html" : "使用指南.htm");
           if (System.IO.File.Exists(file))
           {
              try
              {
                 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file));
              }
              catch { }
              e.Handled = true;
           }
        }

        private void btnWhatIsSmartRemote_Click(object sender, RoutedEventArgs e)
        {
           try
           {
              System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(@"http://okeoke.net/wiki/index.php?title=Smart_Remote"));
           }
           catch { }
        }

        private void cbxEnableAirRemoteServer_Checked(object sender, RoutedEventArgs e)
        {
           StaticAccessor.Configuration.AirRemoteHost = Environment.MachineName;
        }

        BackgroundWorker _testStreamPlayWorker = new BackgroundWorker();
        private void btnTestStreamPlay_Click(object sender, RoutedEventArgs e)
        {
           _testStreamPlayWorker = new BackgroundWorker();
           _testStreamPlayWorker.WorkerSupportsCancellation = true;
           _testStreamPlayWorker.DoWork += new DoWorkEventHandler(_testStreamPlayWorker_DoWork);
           _busyModel.IsBusy = true;
           _busyModel.BusyMessage = Properties.Resources.N_PleaseWait;
           _busyModel.ButtonContent = Properties.Resources.N_Cancel;
           _busyModel.CanCancel = true;
           _busyModel.CancelCommand = new DelegateCommand(Cancel, CanCancel);

           _testStreamPlayWorker.RunWorkerAsync();
        }

        void _testStreamPlayWorker_DoWork(object sender, DoWorkEventArgs e)
        {
           if (StaticAccessor.InitializedStreamPlayLocalPort != StaticAccessor.Configuration.StreamPlayLocalPort)
           {
              StreamPlayHttpServer.StopLitsener();
              StreamPlayHttpServer.CreateLitsener(StaticAccessor.Configuration.StreamPlayLocalPort);
           }

           if (!StreamPlayClientWrapper.IsInitialized)
           {
              string error;
              if (!StreamPlayClientWrapper.Initialize(out error))
              {
                 Execute.OnUIThread(() =>
                 {
                    _busyModel.CanCancel = true;
                    _busyModel.CancelButtonVisibility = System.Windows.Visibility.Visible;
                    _busyModel.BusyMessage = string.Format(Properties.Resources.P_InitStreamPlayClientFailed, error);
                    _busyModel.ButtonContent = Properties.Resources.N_OK;
                    _busyModel.CancelCommand = new DelegateCommand(OK, CanCancel);
                 });
                 return;
              }         
           }

           int code;
           string errorMessage;
           StreamPlayClientWrapper.TestConnection(StaticAccessor.Configuration.StreamPlayLocalHost,
              StaticAccessor.Configuration.StreamPlayLocalPort, out code, out errorMessage);

           _busyModel.ButtonContent = Properties.Resources.N_OK;
           _busyModel.CancelCommand = new DelegateCommand(OK, CanCancel);

           if (code == 1)
           {
              _busyModel.BusyMessage =Properties.Resources.N_StreamPlayTestSucceeded;
              
           }
           else if (code == 2)
           {
              _busyModel.BusyMessage = string.Format(Properties.Resources.P_StreamPlayTestFailedServerNotAvailable, errorMessage);
           }
           else if (code == 3)
           {
              _busyModel.BusyMessage = string.Format(Properties.Resources.P_StreamPlayTestFailedLocalNotAvailable, errorMessage);
           }
        }

        public bool CanCancel(object parameter)
        {
           return _busyModel.CanCancel;
        }

        public void Cancel(object parameter)
        {
           _busyModel.IsBusy = false;
           if (_testStreamPlayWorker != null &&
              _testStreamPlayWorker.IsBusy)
           {
              _testStreamPlayWorker.CancelAsync();
           }               
        }

        public void OK(object parameter)
        {
           _busyModel.IsBusy = false; 
        }

        //private void txtStreamPlayLocalPort_LostFocus(object sender, RoutedEventArgs e)
        //{
        //   string text = txtStreamPlayLocalPort.Text;
        //   int port;
        //   if (int.TryParse(text, out port))
        //   {
        //      if (port != _localPortCache)
        //      {
        //         _localPortCache = port;
        //         FirewallToolExecuter.OpenPort(port);
        //      } 
        //   }
        //}

        //int _localPortCache = 8090;
        //private void txtStreamPlayLocalPort_GotFocus(object sender, RoutedEventArgs e)
        //{
        //   _localPortCache = StaticAccessor.Configuration.StreamPlayLocalPort;
       //}

       #region user related
        private void OnEditUser(object sender, ExecutedRoutedEventArgs e)
        {
           if (StaticAccessor.OkeDBAccessor.CurrentOker != null)
           {
              if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
              {
                 MessageBox.Show(Properties.Resources.N_FacebookAccountNotEditable, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Stop);
                 return;
              }

              if (!StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
              {
                 EditOkerWindow editOkerWindow = new EditOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker);
                 editOkerWindow.Owner = this;
                 editOkerWindow.Title = Properties.Resources.N_EditUserInfo;
                 editOkerWindow.ShowDialog();

                 //condition can be changed in previous step
                 if (StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
                 {
                    AddOkerWindow addOkerWindow = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, false);
                    addOkerWindow.Owner = this;
                    bool result = addOkerWindow.ShowDialog() ?? false;
                    if (!result)
                    {
                       StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline = false;
                    }
                    StaticAccessor.SubmitMyDBChanges();
                 }
              }
              else
              {
                 AddOkerWindow addOkerWindow = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, true);
                 addOkerWindow.Owner = this;
                 addOkerWindow.ShowDialog();
              }
           }
        }

        private void OnAddUser(object sender, ExecutedRoutedEventArgs e)
        {
           Oker oker = new Oker()
           {
              ID = Guid.NewGuid(),
              Active = true,
              Disabled = false,
              DateCreated = DateTime.Now,
              Deleted = false,
              IsOnline = false,
              Name = Properties.Resources.N_NewUser,
           };


           AddOkerWindow addOkerWindow = new AddOkerWindow(oker);
           addOkerWindow.Owner = this;
           bool? result = addOkerWindow.ShowDialog();
           if (result != null && result.Value == true)
           {
              if (!FacebookHelper.IsFacebookAccount(addOkerWindow.Oker))
              {
                 StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.AddOker(oker);
              }
              else
              {
                 StaticAccessor.OkeDBAccessor.CurrentOker = addOkerWindow.Oker;
              }

              //ActiveOkers.Add(StaticAccessor.OkeDBAccessor.CurrentOker);

              //Binding binding = new Binding();
              //binding.Source = (from o in StaticAccessor.OkeDBAccessor.Database.Oker
              //                  where o.Active
              //                  select o).ToList();

              //binding.Mode = BindingMode.OneWay;
              //cboDefaultUser.SetBinding(ComboBox.ItemsSourceProperty, binding);
              //cboDefaultUser.DisplayMemberPath = "Name";

              cboDefaultUser.SelectedItem = StaticAccessor.OkeDBAccessor.CurrentOker;
              cboDefaultUser.ItemsSource = (from o in StaticAccessor.OkeDBAccessor.Database.Oker
                                            where o.Active
                                            select o).ToList();
           }
        }
       #endregion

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
                 int i = cboTheme.SelectedIndex;
                 StaticAccessor.KTVRoom.SetUILanguage(selectedCulture);
                 cboTheme.SelectedIndex = i;
              }
           }
           catch (Exception ex)
           {
              ExceptionHandler.HandleException(ex);
           }
        } 

        private void MPlayerUseSelectedAudioDeviceCheckBox_Checked(object sender, RoutedEventArgs e)
        {
           if (StaticAccessor.Configuration.MPlayerAudioDevices == null ||
              StaticAccessor.Configuration.MPlayerAudioDevices.Count == 0)
           {
              Dictionary<int, string> devices;
              string testFile = System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SoundEffects"), "drum.mp3");
              if (OkeOke.ZMPlayer.MediaFileHelper.GetAudioDevicesUsingMPlayer(testFile, out devices))
              {
                 StaticAccessor.Configuration.MPlayerAudioDevices = devices;
                 StaticAccessor.Configuration.MPlayerSelectedAudioDevice = devices.Keys.First();
              }
           }
        }

        private void ScanAudioDevicesButton_Click(object sender, RoutedEventArgs e)
        {
           Dictionary<int, string> devices;
           string testFile = System.IO.Path.Combine(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SoundEffects"), "drum.mp3");
           if (OkeOke.ZMPlayer.MediaFileHelper.GetAudioDevicesUsingMPlayer(testFile, out devices))
           {
              StaticAccessor.Configuration.MPlayerAudioDevices = devices;
              if (!StaticAccessor.Configuration.MPlayerAudioDevices.ContainsKey(StaticAccessor.Configuration.MPlayerSelectedAudioDevice))
                 StaticAccessor.Configuration.MPlayerSelectedAudioDevice = devices.Keys.First();

              MessageBox.Show(string.Format(Properties.Resources.P_FoundAudioDevices, devices.Count), Properties.Resources.N_Success, MessageBoxButton.OK, MessageBoxImage.Information);
           }
           else
           {
              MessageBox.Show(Properties.Resources.N_FailedToFindAudioDevices, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Information);
           }
        }

        void Configuration_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
           if (e.PropertyName == "EnableAdminPassword")
           {
              Execute.OnUIThread(() =>
              {
                 if (StaticAccessor.Configuration.EnableAdminPassword)
                 {
                    //enter new password
                    ChangePasswordWindow window = new ChangePasswordWindow();
                    window.IsFirstPassword = true;
                    window.Owner = this;
                    window.ShowDialog();

                    string salt;
                    Guid saltedPassword;
                    AdminAuthHelper.GetSaltedPassword(window.Password, out saltedPassword, out salt);
                    StaticAccessor.Configuration.AdminPasswordSalt = salt;
                    StaticAccessor.Configuration.AdminPasswordSalted = saltedPassword;
                    StaticAccessor.Configuration.Save();
                 }
              });
           }
        }

        private void btnChangeAdminPassword_Click(object sender, RoutedEventArgs e)
        {
           //change password
           ChangePasswordWindow window = new ChangePasswordWindow();
           window.Owner = this;
           window.ShowDialog();
           if (window.Result == MessageBoxResult.OK)
           {
              string salt;
              Guid saltedPassword;
              AdminAuthHelper.GetSaltedPassword(window.Password, out saltedPassword, out salt);
              StaticAccessor.Configuration.AdminPasswordSalt = salt;
              StaticAccessor.Configuration.AdminPasswordSalted = saltedPassword;
              StaticAccessor.Configuration.Save();
           }
        }

        private void btnAddUser_Click(object sender, RoutedEventArgs e)
        {
           OnAddUser(sender, null);
        }

        private void btnEditUser_Click(object sender, RoutedEventArgs e)
        {
           OnEditUser(sender, null);
        }        
    }
}
