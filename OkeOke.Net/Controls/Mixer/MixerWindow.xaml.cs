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
using OkeOke.Common.Data;
using OkeOke.Net.Controls;
using System.Timers;
using System.ComponentModel;
using OkeOke.Net.Utilities;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for Window1.xaml
   /// </summary>
   public partial class MixerWindow : Window
   {      
      public MixerSetting Setting { get; set; }

      public string AccAudioFile { get; set; }
      public string MyPerfAudioFile { get; set; }
      public string OutputAudioFile { get; set; }

      public double TestStartTime { get; set; }
      public double TestDuration { get; set; }
      public bool IsTestMixWithAccAudio { get; set; }

      private MyPerformance _myPerformance;
      private KTV _ktv;

      private string _accAudioFile;
      private string _tempTestFile;

      private Timer _noisePreviewTimer = new Timer();

      BusyModel _busyModel = new BusyModel();
      BackgroundWorker _worker = new BackgroundWorker();

      public MixerWindow(MyPerformance myPerf)
      {
         TestStartTime = 0;
         TestDuration = 30;

         _myPerformance = myPerf;
         _ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID.Value == myPerf.KTVID);

         AccAudioFile = _ktv.Path;
         MyPerfAudioFile = _myPerformance.Path;
         OutputAudioFile = _myPerformance.Path;

         string fileName = System.IO.Path.GetFileNameWithoutExtension(_myPerformance.Path);
         string possibleOriginalName = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_myPerformance.Path), System.IO.Path.GetFileName(_myPerformance.Path).Replace("_m", "_o"));
         if (System.IO.Path.GetFileNameWithoutExtension(fileName).EndsWith("_m") && System.IO.File.Exists(possibleOriginalName))
         {
            MyPerfAudioFile = possibleOriginalName;
         }

         InitializeComponent();

         if (StaticAccessor.Configuration.DefaultMixerSetting == null)
         {
            StaticAccessor.Configuration.DefaultMixerSetting = new MixerSetting();
            StaticAccessor.Configuration.Save();
         }

         Setting =  StaticAccessor.Configuration.DefaultMixerSetting.Clone() as MixerSetting;

         this.DataContext = this;

         mixerSettingControl.DataContext = Setting;

         this.ContentRendered += new EventHandler(MixerWindow_ContentRendered);

         _tempTestFile = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, System.IO.Path.GetRandomFileName() + ".wav");
         IsTestMixWithAccAudio = true;

         mixerSettingControl.btnPreview.Click += new RoutedEventHandler(btnPreview_Click);
         _noisePreviewTimer.Elapsed += new ElapsedEventHandler(_noisePreviewTimer_Elapsed);
      }

      void btnPreview_Click(object sender, RoutedEventArgs e)
      {
         _noisePreviewTimer.Stop();
         mediaPreviewNoise.Stop();
         mediaPreviewNoise.Source = new Uri(_myPerformance.Path);

         mediaPreviewNoise.Position = TimeSpan.FromSeconds(Setting.NoiseStartTime);
         mediaPreviewNoise.Play();

         _noisePreviewTimer.Interval = Setting.NoiseDuration * 1000;
         _noisePreviewTimer.Start();
      }

      void _noisePreviewTimer_Elapsed(object sender, ElapsedEventArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
            {
               mediaPreviewNoise.Stop();
            }));
      }

      void MixerWindow_ContentRendered(object sender, EventArgs e)
      {
         //btnSettingActions.ContextMenu.Width = btnSettingActions.ActualWidth; // context menu should be the same width as button
         btnSettingActions.ContextMenuOpening += new ContextMenuEventHandler(btnSettingActions_ContextMenuOpening);
         btnSettingActions.PreviewMouseLeftButtonUp += new MouseButtonEventHandler(btnSettingActions_PreviewMouseLeftButtonUp);
         
         //check if temp folder has a cache
         _accAudioFile = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, string.Format("{0}_{1}.wav", FileSystemHelper.GetLegitFileName(_ktv.SongName), Math.Abs(_ktv.ID.Value.GetHashCode())));
         if (!System.IO.File.Exists(_accAudioFile))
         {
            _busyModel.IsBusy = true;
            _busyModel.BusyMessage = Properties.Resources.P_SaveAccAudioToFileFormat(_ktv.SongName, _accAudioFile);
            //_busyModel.ButtonContent = Properties.Resources.N_Cancel;
            _busyModel.CanCancel = false;
            // _busyModel.CancelCommand = new DelegateCommand(Cancel, CanCancel);

            busyIndicator.DataContext = _busyModel;

            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
               string error;
               OkeOke.ZMPlayer.AudioSaver.SaveAudio(System.IO.Path.GetFullPath(_ktv.Path), _ktv.AidOrg == null ? 0 : _ktv.AidAcc.Value, _accAudioFile,
                  StaticAccessor.Configuration.TempFolderFullPath, out error);

               if (!string.IsNullOrEmpty(error))
               {
                  _busyModel.BusyMessage = error;
               }
               else
               {
                  _busyModel.IsBusy = false;
               }
            };
            _worker.RunWorkerAsync();

            //WorkerWindow worker = new WorkerWindow(_ktv, Properties.Resources.P_SaveAccAudioToFileFormat(_ktv.SongName, _accAudioFile), _accAudioFile, false);
            //worker.ShowDialog();
         }
      }

      public bool CanCancel(object parameter)
      {
         return _busyModel.CanCancel;
      }

      public void Cancel(object parameter)
      {
         _busyModel.IsBusy = false;
         if (_worker != null &&
            _worker.IsBusy)
         {
            _worker.CancelAsync();
         }
      }

      void btnSettingActions_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         btnSettingActions.ContextMenu.PlacementTarget = btnSettingActions;
         btnSettingActions.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
         ContextMenuService.SetPlacement(btnSettingActions, System.Windows.Controls.Primitives.PlacementMode.Bottom);
         btnSettingActions.ContextMenu.IsOpen = true;
      }

      void btnSettingActions_ContextMenuOpening(object sender, ContextMenuEventArgs e)
      {
         btnSettingActions.ContextMenu.IsOpen = false;
      }

      private void btnClose_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }
      
      private void btnTest_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (System.IO.File.Exists(_tempTestFile))
            {
               mediaTest.Source = null;
               System.IO.File.Delete(_tempTestFile);
            }

            //create a new temp file, just in case the deletion is slow
            _tempTestFile = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, System.IO.Path.GetRandomFileName() + ".wav");

            string originalRecordingName = _myPerformance.Path;
             
            string fileName = System.IO.Path.GetFileNameWithoutExtension(_myPerformance.Path);
            string possibleOriginalName = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(originalRecordingName), System.IO.Path.GetFileName(originalRecordingName).Replace("_m", "_o"));
            if (System.IO.Path.GetFileNameWithoutExtension(fileName).EndsWith("_m") && System.IO.File.Exists(originalRecordingName))
            {
               originalRecordingName = possibleOriginalName;
            }

            #region busy
            _busyModel.IsBusy = true;
            _busyModel.BusyMessage = Properties.Resources.P_MixAudioFileFormat(_ktv.SongName, _tempTestFile, originalRecordingName);
            _busyModel.ButtonContent = Properties.Resources.N_Cancel;
            _busyModel.CanCancel = true;
            _busyModel.CancelCommand = new DelegateCommand(Cancel, CanCancel);

            busyIndicator.DataContext = _busyModel;

            string error = null;
            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
               AudioMixer.MixAudio(originalRecordingName, _accAudioFile, Setting, _tempTestFile, TestDuration, TestStartTime, IsTestMixWithAccAudio, out error);
            
            };

            _worker.RunWorkerCompleted += delegate(object s2, RunWorkerCompletedEventArgs e2)
            {
               if (!string.IsNullOrEmpty(error))
               {
                  _busyModel.BusyMessage = error;
                  _busyModel.ButtonContent = Properties.Resources.N_OK;
               }
               else
               {
                  Execute.OnUIThread(() =>
                     {
                        _busyModel.IsBusy = false;

                        if (System.IO.File.Exists(_tempTestFile))
                        {
                           btnTestPlay.Visibility = Visibility.Visible;

                           mediaTest.Source = new Uri(System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, _tempTestFile));
                           mediaTest.Play();

                           mediaTest.MediaEnded += new RoutedEventHandler(mediaTest_MediaEnded);

                           btnTestPlay.Content = Properties.Resources.N_Stop;
                        }
                     });
               }
            };

            _worker.RunWorkerAsync();
            #endregion

            //WorkerWindow worker = new WorkerWindow(_accAudioFile, originalRecordingName, Setting,
            //   Properties.Resources.P_MixAudioFileFormat(_ktv.SongName, _tempTestFile, originalRecordingName),
            //   _tempTestFile, TestStartTime, TestDuration, IsTestMixWithAccAudio);
            //worker.ShowDialog();

            //if (System.IO.File.Exists(_tempTestFile))
            //{             
            //   btnTestPlay.Visibility = Visibility.Visible;
                  
            //   mediaTest.Source = new Uri(System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, _tempTestFile));
            //   mediaTest.Play();

            //   mediaTest.MediaEnded += new RoutedEventHandler(mediaTest_MediaEnded);

            //   btnTestPlay.Content = Properties.Resources.N_Stop;
            //}
         }
         catch(Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
      
      void mediaTest_MediaEnded(object sender, RoutedEventArgs e)
      {
         btnTestPlay.Content = Properties.Resources.N_Play;
      }

      private void btnSave_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            string originalRecordingName = _myPerformance.Path;
            string mixedFileName = _myPerformance.Path;
            string fileName = System.IO.Path.GetFileNameWithoutExtension(_myPerformance.Path);
            string possibleOriginalName = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(originalRecordingName), System.IO.Path.GetFileName(originalRecordingName).Replace("_m", "_o"));
            if (System.IO.Path.GetFileNameWithoutExtension(fileName).EndsWith("_m") && System.IO.File.Exists(originalRecordingName))
            {
               originalRecordingName = possibleOriginalName;
               mixedFileName = _myPerformance.Path;
            }
            else
            {
               originalRecordingName = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_myPerformance.Path),
                  System.IO.Path.GetFileNameWithoutExtension(_myPerformance.Path) + "_o" + System.IO.Path.GetExtension(_myPerformance.Path));
               mixedFileName = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(_myPerformance.Path),
                  System.IO.Path.GetFileNameWithoutExtension(_myPerformance.Path) + "_m" + System.IO.Path.GetExtension(_myPerformance.Path));

               try
               {
                  System.IO.File.Move(_myPerformance.Path, originalRecordingName);
               }
               catch
               {
                  System.IO.File.Copy(_myPerformance.Path, originalRecordingName);
               }
               _myPerformance.Path = originalRecordingName;
               StaticAccessor.SubmitMyDBChanges();
           }

            if (System.IO.File.Exists(mixedFileName))
            {
               System.IO.File.Delete(mixedFileName);
            }

            #region busy
            _busyModel.IsBusy = true;
            _busyModel.BusyMessage = Properties.Resources.P_MixAudioFileFormat(_ktv.SongName, mixedFileName, originalRecordingName);
            _busyModel.ButtonContent = Properties.Resources.N_Cancel;
            _busyModel.CanCancel = true;
            _busyModel.CancelCommand = new DelegateCommand(Cancel, CanCancel);

            busyIndicator.DataContext = _busyModel;

            string error = null;
            _worker = new BackgroundWorker();
            _worker.WorkerSupportsCancellation = true;
            _worker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
               AudioMixer.MixAudio(originalRecordingName, _accAudioFile, Setting, mixedFileName, 0, 0, true, out error);
            
            };

            _worker.RunWorkerCompleted += delegate(object s2, RunWorkerCompletedEventArgs e2)
            {
               if (!string.IsNullOrEmpty(error))
               {
                  _busyModel.BusyMessage = error;
                  _busyModel.ButtonContent = Properties.Resources.N_OK;
               }
               else
               {
                  _busyModel.IsBusy = false;

                  Execute.OnUIThread(() =>
                  {
                     if (System.IO.File.Exists(mixedFileName))
                     {
                        _myPerformance.Path = mixedFileName;
                        StaticAccessor.SubmitMyDBChanges();
                        this.Close();
                     }
                  });
               }
            };

            _worker.RunWorkerAsync();
            #endregion

            //WorkerWindow worker = new WorkerWindow(_accAudioFile, originalRecordingName, Setting,
            //   Properties.Resources.P_MixAudioFileFormat(_ktv.SongName, mixedFileName, originalRecordingName), mixedFileName, 0, 0, true);
            //worker.ShowDialog();

            //if (System.IO.File.Exists(mixedFileName))
            //{
            //   _myPerformance.Path = mixedFileName;
            //   StaticAccessor.SubmitMyDBChanges();
            //   this.Close();
            //}
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private string BuildEffectArgs()
      {
         StringBuilder cmd = new StringBuilder();

         if (Setting.Pitch != 0)
         {
            cmd.AppendFormat("pitch {0:00} ", Setting.Pitch);
         }

         if (Setting.Bass != 0)
         {
            cmd.AppendFormat("bass {0:00} ", Setting.Bass);
         }

         if (Setting.Treble != 0)
         {
            cmd.AppendFormat("treble {0:00} ", Setting.Treble);
         }

         if (Setting.EnableChorus)
         {
            cmd.AppendFormat("{0} ", Setting.ChorusSetting);
         }

         if (Setting.EnableEcho)
         {
            cmd.AppendFormat("{0}  ", Setting.EchoSetting);
         }

         cmd.Append("norm ");

         return cmd.ToString().Trim();
      }

      private void btnTestPlay_Click(object sender, RoutedEventArgs e)
      {
         if (btnTestPlay.Content.ToString() == Properties.Resources.N_Play)
         {
            mediaTest.Position = TimeSpan.FromSeconds(0);
            mediaTest.Play();
            btnTestPlay.Content = Properties.Resources.N_Stop;
         }
         else
         {
            mediaTest.Stop();
            btnTestPlay.Content = Properties.Resources.N_Play;
         }
      }

      private void mniSaveSetting_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.DefaultMixerSetting = Setting;
         StaticAccessor.Configuration.Save();
      }

      private void mniLoadSavedSetting_Click(object sender, RoutedEventArgs e)
      {
         Setting = StaticAccessor.Configuration.DefaultMixerSetting.Clone() as MixerSetting;

         this.DataContext = null;
         this.DataContext = this;

         mixerSettingControl.DataContext = null;
         mixerSettingControl.DataContext = Setting;
      }

      private void mniLoadProgramDefaultSetting_Click(object sender, RoutedEventArgs e)
      {
         Setting = new MixerSetting();

         this.DataContext = null;
         this.DataContext = this;

         mixerSettingControl.DataContext = null;
         mixerSettingControl.DataContext = Setting;
      }
   }
}