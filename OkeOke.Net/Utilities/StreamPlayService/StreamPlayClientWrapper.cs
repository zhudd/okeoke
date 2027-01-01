using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using Ionic.Zip;
using System.IO;
using OkeOke.Common;
using OkeOke.Net.Utilities;
using System.Windows;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   class StreamPlayClientWrapper
   {
      static StreamPlayServiceAccessor _serviceAccessor;

      static public bool IsInitialized
      {
         get { return _serviceAccessor != null; }
      }

      static public bool Initialize(out string errorMessage)
      {
         errorMessage = null;
         try
         {
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.StreamPlayHost))
            {
               errorMessage = Properties.Resources.N_StreamPlayHostNotSet;
               return false;
            }

            _serviceAccessor = new StreamPlayServiceAccessor();

            if (_serviceAccessor != null &&
            _serviceAccessor.GetService() != null)
            {
               return true;
            }
            else
            {
               errorMessage = "Client not ready...";
               return false;
            }
         }
         catch (Exception ex)
         {
            errorMessage = ex.Message;
            return false;
         }
      }

      #region public methods
      static public void PlayAsync(
          Guid id,
          string hostName,
          int port,
          string playerArgs,
          MediaInfo mediaInfo,
          double position,
          int? selectedChannel,
          int? selectedTrack,
          AudioFilters filters,
         bool removeVocal)
      {
         Action<object[]> action = Play;
         action.BeginInvoke(new object[] 
         {
            id,
            hostName,
            port,
            playerArgs,
            mediaInfo,
            position,
            selectedChannel,
            selectedTrack,
            filters,
            removeVocal
         }, null, null);
 
      }

      static private void Play(object[] args)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            Guid id = (Guid)(args[0]);
            string hostName = (string)(args[1]);
            int port = (int)(args[2]);
            string playerArgs = (string)(args[3]);
            MediaInfo mediaInfo = (MediaInfo)(args[4]);
            double position = (double)(args[5]);
            int? selectedChannel = (int?)(args[6]);
            int? selectedTrack = (int?)(args[7]);
            AudioFilters filters = (AudioFilters)(args[8]);
            bool removeVocal = (bool)(args[9]);

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Play(id, hostName, port, playerArgs, mediaInfo, position, selectedChannel, selectedTrack, filters, removeVocal);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void PausePlayAsync(bool paused)
      {
          Action<bool> action = PausePlay;
         action.BeginInvoke(paused, null, null);
      }

      static private void PausePlay(bool paused)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.PausePlay(paused);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void MuteAsync(bool muteOn)
      {
         Action<bool> action = Mute;
         action.BeginInvoke(muteOn, null, null);
      }

      static private void Mute(bool muteOn)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Mute(muteOn);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void SetVolumeAsync(double volume)
      {
         Action<double> action = SetVolume;
         action.BeginInvoke(volume, null, null);
      }

      static private void SetVolume(double volume)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.SetVolume(volume);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void SeekAsync(double position)
      {
         Action<double> action = Seek;
         action.BeginInvoke(position, null, null);
      }

      static private void Seek(double position)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Seek(position);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void ReplayAsync(AudioFilters audioFilters, double? position)
      {
         Action<object[]> action = Replay;
         action.BeginInvoke(new object[]
            {
               audioFilters,
               position,
            }, null, null);
      }

      static private void Replay(object[] args)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            AudioFilters audioFilters = (AudioFilters)(args[0]);
            double? position = (double?)(args[1]);

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Stop();
            service.Replay(audioFilters, position);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      //static public void GetPositionAsync()
      //{
      //   Action action = GetPosition;
      //   action.BeginInvoke(null, null);
      //}

      static private double GetPosition()
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            return service.GetPosition();
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return 0;
         }
      }

      static public void ShutdownAsync()
      {
         Action action = Shutdown;
         action.BeginInvoke(null, null);
      }

      static private void Shutdown()
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Shutdown();
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }


      static public PlayerCondition GetPlayerCondition()
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            return service.GetPlayerCondition();
         }
         catch (Exception ex)
         {
#if DEBUG
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
#endif
         }

         return null;
      }

      static public void StopAsync()
      {
         Action action = Stop;
         action.BeginInvoke(null, null);
      }

      static private void Stop()
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.Stop();
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      static public void TestConnection(string httpHost, int httpPort, out int code, out string errorMessage)
      {
         code = 0;
         errorMessage = null;
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            IStreamPlayService service = _serviceAccessor.GetService();
            service.TestConnection(httpHost, httpPort, out code, out errorMessage);
         }
         catch (Exception ex)
         {
            code = 2;
            errorMessage = ex.Message; 
         }
      }

      static public void ShowMessageAsync(string message, bool autoHide, bool isShort)
      {
         Action<object[]> action = ShowMessage;
         action.BeginInvoke(new object[]
            {
               message,
               autoHide,
               isShort
            }, null, null);
      }

      static private void ShowMessage(object[] args)
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
            {
               throw new Exception(Properties.Resources.N_StreamPlayClientNotReady);
            }

            string message = (string)(args[0]);
            bool autoHide = (bool)(args[1]);
            bool isShort = (bool)(args[2]);
            IStreamPlayService service = _serviceAccessor.GetService();
            service.ShowMessage(message, autoHide, isShort);
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.P_ActionFailedWithError, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }
      #endregion
   }
}
