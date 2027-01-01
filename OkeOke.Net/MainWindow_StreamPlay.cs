using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using OkeOke.Common;
using System.Windows.Media;
using System.Windows.Controls;
using System.ComponentModel;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   public partial class MainWindow
   {
      BackgroundWorker _initStreamPlayWorker;
      int _streamPlayTimerLock = 0;

      private Timer _streamPlayFastTimer; 

      void InitStreamPlay()
      {
         _initStreamPlayWorker = new BackgroundWorker();
         _initStreamPlayWorker.DoWork += new DoWorkEventHandler(_initStreamPlayWorker_DoWork);
         _initStreamPlayWorker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_initStreamPlayWorker_RunWorkerCompleted);

         //busyIndicatorPanel.Visibility = System.Windows.Visibility.Visible;
         _initRemoteWorker.RunWorkerAsync();
      }

      void _initStreamPlayWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         //Dispatcher.BeginInvoke(new Action(() =>
         //{
         //   busyIndicatorPanel.Visibility = System.Windows.Visibility.Collapsed;
         //}));
      }

      void _initStreamPlayWorker_DoWork(object sender, DoWorkEventArgs e)
      {
         try
         {
            StartStreamPlayHttpServer();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _streamPlayFastTimer_Elapsed(object state)//(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _streamPlayTimerLock, 1, 0))
            {
               try
               {
                  _streamPlayFastTimer_Elapsed_DoWork();
               }
               finally
               {
                  _streamPlayTimerLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _streamPlayFastTimer_Elapsed_DoWork()
      {
         try
         {
            if (!StreamPlayClientWrapper.IsInitialized)
               return;

            PlayerCondition condition = StreamPlayClientWrapper.GetPlayerCondition();

            if (condition == null)
               return;

            this.Dispatcher.Invoke(new Action(() =>
            {
               ImageSourceConverter imgs = new ImageSourceConverter();

               if (StaticAccessor.IsPlayerMuted != condition.IsMuted)
               {
                  StaticAccessor.IsPlayerMuted = condition.IsMuted;
                  if (StaticAccessor.IsPlayerMuted)
                     (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/nosound.png"));
                  else
                     (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));
               }

               if (StaticAccessor.IsRemotePlayerPaused != condition.IsPaused)
               {
                  StaticAccessor.IsRemotePlayerPaused = condition.IsPaused;
                  if (StaticAccessor.IsRemotePlayerPaused)
                  {
                     (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
                  }
                  else
                  {
                     (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                        "pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
                  }
               }

               btnPausePlay.IsEnabled = !condition.IsStopped;
               btnSwitchAudio.IsEnabled = !condition.IsStopped;

               if (StaticAccessor.Configuration.SoundVolume != Convert.ToInt32(condition.SoundVolume))
               {
                  StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(condition.SoundVolume);
                  if (volumeControlSlider != null)
                     volumeControlSlider.Value = StaticAccessor.Configuration.SoundVolume;
               }

               if (playerProgressSlider.Maximum != condition.Duration)
                  playerProgressSlider.Maximum = condition.Duration;

               playerProgressSlider.Value = condition.CurrentPosition;
               if (condition.CurrentPosition > 0 &&
                  !playerProgressSlider.IsEnabled)
               {
                  playerProgressSlider.IsEnabled = true;
               }

               StaticAccessor.RemotePlayerPosition = condition.CurrentPosition;
               StaticAccessor.RemotePlayerDuration = condition.Duration;

               if (condition.IsStopped)
               {
                  StaticAccessor.PlayListManager.PlayNext();
               }
            }));
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#else
            LocalLog.WriteMessage(ex);
#endif
         }
      }

      void StartStreamPlayHttpServer()
      {
         StreamPlayHttpServer.CreateLitsener(StaticAccessor.Configuration.StreamPlayLocalPort);

         StreamPlayHttpServer.Dispatcher = this.Dispatcher;
         string error;
         if (!StreamPlayClientWrapper.Initialize(out error))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_InitStreamPlayClientFailed, error),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }         

         _streamPlayFastTimer = new Timer(_streamPlayFastTimer_Elapsed, null, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
      }

      void StopStreamPlayHttpServer()
      {
         StreamPlayHttpServer.StopLitsener();
         StaticAccessor.InitializedStreamPlayLocalPort = -1;

         if (_streamPlayFastTimer != null)
            _streamPlayFastTimer.Dispose();
      }
      #region event handler accessor
      
      #endregion
   }
}
