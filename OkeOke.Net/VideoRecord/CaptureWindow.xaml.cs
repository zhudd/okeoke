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
using DirectX.Capture;
using System.Diagnostics;
using System.Windows.Interop;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for CaptureWindow.xaml
   /// </summary>
   public partial class CaptureWindow : Window
   {
      public bool IsRunning 
      { 
         get 
         { 
            return _capture != null && !_capture.Stopped; 
         } 
      }

      public bool IsApplicationShutdown = false;
      public string FileName { get; set; }

      private Capture _capture = null;

      private IntPtr _handle;

      private System.Windows.Forms.Panel _videoPanel;

      public bool DeviceLoaded { get { return _deviceLoaded; } }
      bool _deviceLoaded = false;
      
      public CaptureWindow()
      {
         InitializeComponent();

         _videoPanel = new System.Windows.Forms.Panel();
         winformHost.Child = _videoPanel;

         FileName = System.IO.Path.GetRandomFileName() + ".avi";

         this.Loaded += new RoutedEventHandler(CaptureWindow_Loaded);
         this.Closing += new System.ComponentModel.CancelEventHandler(CaptureWindow_Closing);

      }

      void CaptureWindow_Loaded(object sender, RoutedEventArgs e)
      {
         var helper = new System.Windows.Interop.WindowInteropHelper(this);
         _handle = helper.Handle;
         _videoPanel.MouseMove += new System.Windows.Forms.MouseEventHandler(_videoPanel_MouseMove);
         this.MouseMove += new MouseEventHandler(CaptureWindow_MouseMove);

         //LoadDevice();
         //UnloadDevice();
      }

      void CaptureWindow_MouseMove(object sender, MouseEventArgs e)
      {
         if (e.LeftButton == MouseButtonState.Pressed)
         {
            DragMove();
         }
      }

      void _videoPanel_MouseMove(object sender, System.Windows.Forms.MouseEventArgs e)
      {
         if (e.Button == System.Windows.Forms.MouseButtons.Left)
         {
            // it is necessary to release mouse capture, so that         // WPF window will be able to capture mouse input   
            ((System.Windows.Forms.Control)sender).Capture = false;

            DragMove(_handle);
         }
      }

      [System.Runtime.InteropServices.DllImport("user32.dll")]
      private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr lp, IntPtr wp);
      public static void DragMove(IntPtr hwnd)
      {
         const int WM_SYSCOMMAND = 0x112;
         const int WM_LBUTTONUP = 0x202;
         SendMessage(hwnd, WM_SYSCOMMAND, (IntPtr)0xf012, IntPtr.Zero);
         SendMessage(hwnd, WM_LBUTTONUP, IntPtr.Zero, IntPtr.Zero);
      }


      public void ReloadDevice()
      {
         UnloadDevice();
         LoadDevice();
      }

      public void UnloadDevice()
      {
         try
         {
            _deviceLoaded = false;
            if (_capture != null)
            {
               if (!_capture.Stopped)
                  _capture.Stop();
               _capture.Dispose();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      public void LoadDevice()
      {
         try
         {
            if (_deviceLoaded)
               return;

            if (string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice) &&
               string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice))
            {
               StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice = StaticAccessor.Filters.VideoInputDevices[0].Name;
               StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice = StaticAccessor.Filters.AudioInputDevices[0].Name;
               StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor = "Microsoft Video 1";
               StaticAccessor.Configuration.Save();
            }

            //if (!string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice))
            //   ChangeVideoDevices(StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice);

            //if (!string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice))
            //   ChangeAudioDevices(StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice);

            //if (!string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor))
            //   ChangeVideoCompressors(StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor);

            //if (!string.IsNullOrEmpty(StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor))
            //   ChangeAudioCompressors(StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor);

            Filter videoDevice = null;
            Filter audioDevice = null;
            Filter videoCompressor = null;
            Filter audioCompressor = null;
            if (_capture != null)
            {
               videoDevice = _capture.VideoDevice;
               audioDevice = _capture.AudioDevice;
               _capture.Dispose();
               _capture = null;
            }

            if (StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice == "<None>")
               videoDevice = null;
            else
            {
               // Get new video device
               foreach (Filter filter in StaticAccessor.Filters.VideoInputDevices)
               {
                  if (filter.Name == StaticAccessor.Configuration.CaptureSettings.SelectedVideoDevice)
                  {
                     videoDevice = filter;
                     break;
                  }
               }
            }

            if (StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice == "<None>")
               audioDevice = null;
            else
            {
               // Get new audio device
               foreach (Filter filter in StaticAccessor.Filters.AudioInputDevices)
               {
                  if (filter.Name == StaticAccessor.Configuration.CaptureSettings.SelectedAudioDevice)
                  {
                     audioDevice = filter;
                     break;
                  }
               }
            }

            if (StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor == "<None>")
            {
               videoCompressor = null;
            }
            else
            {
               // Change the video compressor
               foreach (Filter filter in StaticAccessor.Filters.VideoCompressors)
               {
                  if (filter.Name == StaticAccessor.Configuration.CaptureSettings.SelectedVideoCompressor)
                  {
                     videoCompressor = filter;
                     break;
                  }
               }
            }

            if (StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor == "<None>")
            {
               audioCompressor = null;
            }
            else
            {
               // Change the audio compressor
               foreach (Filter filter in StaticAccessor.Filters.AudioCompressors)
               {
                  if (filter.Name == StaticAccessor.Configuration.CaptureSettings.SelectedAudioCompressor)
                  {
                     audioCompressor = filter;
                     break;
                  }
               }
            }

            // Create capture object
            if ((videoDevice != null) || (audioDevice != null))
            {
               _capture = new Capture(videoDevice, audioDevice);
               _capture.VideoCompressor = videoCompressor;
               _capture.AudioCompressor = audioCompressor;
               _capture.PreviewWindow = _videoPanel;
               _capture.CaptureComplete += new EventHandler(OnCaptureComplete);
               if (StaticAccessor.Configuration.CaptureSettings.IsFrameWidth320)
               {
                  _capture.FrameSize = new System.Drawing.Size(320, 240);
               }
            }

            _deviceLoaded = true;
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_VideoAudioFailedToStart, ex.Message + "\n\n" + ex.ToString()),
              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      void CaptureWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         //StopRecording();
         UnloadDevice();

         if (!IsApplicationShutdown)
         {
            e.Cancel = true;
            this.Visibility = System.Windows.Visibility.Hidden;
         }
      }

      private void OnCaptureComplete(object sender, EventArgs e)
      {
         // Demonstrate the Capture.CaptureComplete event.
         Debug.WriteLine("Capture complete.");
      }

      public void StartRecording(string fileName)
      {
         try
         {
            if (this.Visibility != System.Windows.Visibility.Visible)
               this.Visibility = System.Windows.Visibility.Visible;

            FileName = fileName;
            if (_capture == null)
               throw new ApplicationException(Properties.Resources.N_CaptureFailed);
            if (!_capture.Cued && _capture.Stopped)
            {
               _capture.Filename = FileName;
               _capture.Start();
            }
            else
            {
               MessageBox.Show("Recording device is busy, and can't be started.", Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
         }
         catch (Exception ex)
         {
            if (ex is System.Runtime.InteropServices.COMException &&
               (ex as System.Runtime.InteropServices.COMException).ErrorCode == -2147023446)
            {
               MessageBox.Show(Properties.Resources.N_RecordingDeviceInUse, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
               MessageBox.Show(ex.Message + "\n\n" + ex.ToString());
               LocalLog.WriteMessage(ex);
            }
         }
      }

      public void StopRecording()
      {
         try
         {
            if (_capture == null)
               throw new ApplicationException(Properties.Resources.N_CaptureFailed);
            _capture.Stop();
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message + "\n\n" + ex.ToString());
            LocalLog.WriteMessage(ex);
         }
      }

      public void ChangeVideoCompressors(string compressorName)
      {
         try
         {
            StopRecording();

            if (compressorName == "<None>")
            {
               _capture.VideoCompressor = null;
            }
            else
            {
               // Change the video compressor
               foreach (Filter filter in StaticAccessor.Filters.VideoCompressors)
               {
                  if (filter.Name == compressorName)
                  {
                     _capture.VideoCompressor = filter;
                     break;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_VideoCompressorNotSupported, ex.Message + "\n\n" + ex.ToString()), 
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      public void ChangeAudioCompressors(string compressorName)
      {
         try
         {
            StopRecording();

            if (compressorName == "<None>")
            {
               _capture.AudioCompressor = null;
            }
            else
            {
               // Change the video compressor
               foreach (Filter filter in StaticAccessor.Filters.AudioCompressors)
               {
                  if (filter.Name == compressorName)
                  {
                     _capture.AudioCompressor = filter;
                     break;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_AudioCompressorNotSupported, ex.Message + "\n\n" + ex.ToString()),
              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      public void ChangeVideoDevices(string deviceName)
      {

         try
         {
            // Get current devices and dispose of capture object
            // because the video and audio device can only be changed
            // by creating a new Capture object.
            Filter videoDevice = null;
            Filter audioDevice = null;
            if (_capture != null)
            {
               videoDevice = _capture.VideoDevice;
               audioDevice = _capture.AudioDevice;
               _capture.Dispose();
               _capture = null;
            }

            if (deviceName == "<None>")
               videoDevice = null;
            else
            {
               // Get new video device
               foreach (Filter filter in StaticAccessor.Filters.VideoInputDevices)
               {
                  if (filter.Name == deviceName)
                  {
                     videoDevice = filter;
                     break;
                  }
               }
            }

            // Create capture object
            if ((videoDevice != null) || (audioDevice != null))
            {
               _capture = new Capture(videoDevice, audioDevice);
               _capture.PreviewWindow = _videoPanel;
               _capture.CaptureComplete += new EventHandler(OnCaptureComplete);
               if (StaticAccessor.Configuration.CaptureSettings.IsFrameWidth320)
               {
                  _capture.FrameSize = new System.Drawing.Size(320, 240);
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_VideoDeviceNotSupported, ex.Message + "\n\n" + ex.ToString()),
              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      public void ChangeAudioDevices(string deviceName)
      {
         try
         {
            // Get current devices and dispose of capture object
            // because the video and audio device can only be changed
            // by creating a new Capture object.
            Filter videoDevice = null;
            Filter audioDevice = null;
            if (_capture != null)
            {
               videoDevice = _capture.VideoDevice;
               audioDevice = _capture.AudioDevice;
               _capture.Dispose();
               _capture = null;
            }

            if (deviceName == "<None>")
               audioDevice = null;
            else
            {
               // Get new video device
               foreach (Filter filter in StaticAccessor.Filters.AudioInputDevices)
               {
                  if (filter.Name == deviceName)
                  {
                     audioDevice = filter;
                     break;
                  }
               }
            }

            // Create capture object
            if ((videoDevice != null) || (audioDevice != null))
            {
               _capture = new Capture(videoDevice, audioDevice);
               _capture.PreviewWindow = _videoPanel;
               _capture.CaptureComplete += new EventHandler(OnCaptureComplete);
               if (StaticAccessor.Configuration.CaptureSettings.IsFrameWidth320)
               {
                  _capture.FrameSize = new System.Drawing.Size(320, 240);
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_AudioDeviceNotSupported, ex.Message + "\n\n" + ex.ToString()),
              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }
   }
}
