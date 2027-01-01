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
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.Net.Cultures;
using OkeOke.Net.Properties;
using OkeOke.Net.Controls;
using OkeOke.Net.Converters;
using OkeOke.Net.Utilities;
using System.IO;
using OkeOke.ZMPlayer;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.ComponentModel;
using System.Windows.Interop;
using Microsoft.Windows.Controls.Ribbon;
using System.Windows.Media.Animation;
using System.Reflection;

namespace OkeOke.Net
{
   public partial class KTVRoom : Window
   {
      #region sound effect volume

      //private void volumeControlSoundEffects_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      //{
      //   Slider volumeControlSoundEffect = sender as Slider;
      //   if (Math.Abs(volumeControlSoundEffect.Value - StaticAccessor.Configuration.SoundEffectVolume) > 1e-3)
      //   {
      //      StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(volumeControlSoundEffect.Value);
      //      StaticAccessor.Configuration.Save();
      //   }
      //}

      private void volumeControlSoundEffects_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(volumeControlSoundEffectsSlider.Value);
         StaticAccessor.Configuration.Save();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetSoundEffectVolumeAsync(StaticAccessor.Configuration.SoundEffectVolume);
         }

         volumeControlSoundEffectsSlider.Tag = false;
      }

      private void volumeControlSoundEffects_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         volumeControlSoundEffectsSlider.Tag = true;
      }

      private void volumeControlSoundEffects_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (volumeControlSoundEffectsSlider.IsEnabled && volumeControlSoundEffectsSlider.Maximum > 0)
         {
            Point point = e.GetPosition(volumeControlSoundEffectsSlider);
            if (point.X > 0 && point.X < volumeControlSoundEffectsSlider.ActualWidth)
            {
               double position = volumeControlSoundEffectsSlider.Maximum * point.X / volumeControlSoundEffectsSlider.ActualWidth;

               StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(position);
               StaticAccessor.Configuration.Save();

               if (StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  AirRemoteClientWrapper.SetSoundEffectVolumeAsync(StaticAccessor.Configuration.SoundEffectVolume);
               }
            }
            //e.Handled = true;
         }
      }

      #endregion

      #region volumeControl slider
      private void volumeControl_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         Slider volumeControl = sender as Slider;
         StaticAccessor.SetPlayerVolume(volumeControl.Value);
         //if (Math.Abs(volumeControl.Value - _mPlayer.Volume) > 1e-3)
         //{
         //   _mPlayer.SetVolume(volumeControl.Value);
         //}
      }

      private void volumeControlSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(volumeControlSlider.Value);

         StaticAccessor.SetPlayerVolume((sender as Slider).Value);

         if (sender != volumeControlSlider)
         {
            volumeControlSlider.Value = (sender as Slider).Value;
         }

         volumeControlSlider.Tag = false;
      }

      private void volumeControlSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         volumeControlSlider.Tag = true;
      }

      Point _volumeControlSliderMouseLocation;
      private void volumeControlSlider_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         _volumeControlSliderMouseLocation = e.GetPosition(this);
      }

      private void volumeControlSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         Point pt = e.GetPosition(this);
         if (Math.Abs(pt.X - _volumeControlSliderMouseLocation.X) > 5)
            return;

         if (volumeControlSlider.IsEnabled && volumeControlSlider.Maximum > 0)
         {
            Point point = e.GetPosition(volumeControlSlider);
            if (point.X > 0 && point.X < volumeControlSlider.ActualWidth)
            {
               double position = volumeControlSlider.Maximum * point.X / volumeControlSlider.ActualWidth;

               if (StaticAccessor.IsPlayerMuted)
               {
                  ImageSourceConverter imgs = new ImageSourceConverter();

                  StaticAccessor.MutePlayer(false);

                  StaticAccessor.IsPlayerMuted = false;

                  UpdateVolumeImage();
               }

               volumeControlSlider.Value = position;
               StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(volumeControlSlider.Value);
               StaticAccessor.SetPlayerVolume(volumeControlSlider.Value);               
            }
         }
      }

      Point _playerVolumeSliderMouseLocation;
      private void playerVolumeSlider_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         _playerVolumeSliderMouseLocation = e.GetPosition(this);
      }

      private void playerVolumeSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         Point pt = e.GetPosition(this);
         if (Math.Abs(pt.X - _playerVolumeSliderMouseLocation.X) > 5)
            return;

         if (playerVolumeSlider.IsEnabled && playerVolumeSlider.Maximum > 0)
         {
            Point point = e.GetPosition(playerVolumeSlider);
            if (point.X > 0 && point.X < playerVolumeSlider.ActualWidth)
            {
               double position = playerVolumeSlider.Maximum * point.X / (playerVolumeSlider.ActualWidth - playerVolumeSlider.Margin.Left - playerVolumeSlider.Margin.Right);

               if (StaticAccessor.IsPlayerMuted)
               {
                  ImageSourceConverter imgs = new ImageSourceConverter();

                  StaticAccessor.MutePlayer(false);

                  StaticAccessor.IsPlayerMuted = false;

                  UpdateVolumeImage();
               }

               playerVolumeSlider.Value = position;
               StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(playerVolumeSlider.Value);
               StaticAccessor.SetPlayerVolume(playerVolumeSlider.Value);
            }
         }
      }
      #endregion

      #region orgVolumeControl slider
      private void orgVolumeControl_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         Slider orgVolumeControl = sender as Slider;

         StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControl.Value;

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControl.Value);
         }
         else if (!StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            {
               if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControl.Value) > 1e-3)
               {
                  _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
                  StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControl.Value;
                  StaticAccessor.Configuration.Save();
               }
            }
            else
            {
               if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControl.Value) > 1e-3)
               {
                  _mPlayer.OriginalAudioVolume = 100 - orgVolumeControl.Value;
               }
            }
         }
      }

      private void orgVolumeControlSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControlSlider.Value);
         }
         else if (!StaticAccessor.Configuration.UseStreamPlayServer && _mPlayer != null)
         {
            if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            {
               _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
            }
            else
            {
               _mPlayer.OriginalAudioVolume = 100 - orgVolumeControlSlider.Value;
            }
         }

         StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
         StaticAccessor.Configuration.Save();

         orgVolumeControlSlider.Tag = false;
      }

      private void orgVolumeControlSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         orgVolumeControlSlider.Tag = true;
      }

      private void orgVolumeControlSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         if (orgVolumeControlSlider.IsEnabled && orgVolumeControlSlider.Maximum > 0)
         {
            Point point = e.GetPosition(orgVolumeControlSlider);
            if (point.X > 0 && point.X < orgVolumeControlSlider.ActualWidth)
            {
               double position = orgVolumeControlSlider.Maximum * point.X / orgVolumeControlSlider.ActualWidth;

               if (StaticAccessor.IsPlayerMuted)
               {
                  ImageSourceConverter imgs = new ImageSourceConverter();

                  StaticAccessor.MutePlayer(false);

                  StaticAccessor.IsPlayerMuted = false;

                  UpdateVolumeImage();
               }

               StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
               if (StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  AirRemoteClientWrapper.SetOriginalAudioVolumeAsync(orgVolumeControlSlider.Value);
               }
               else if (!StaticAccessor.Configuration.UseStreamPlayServer)
               {
                  if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
                  {
                     if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControlSlider.Value) > 1e-3)
                     {
                        _mPlayer.OriginalAudioVolume = orgVolumeControlSlider.Value;
                        StaticAccessor.Configuration.OriginalAudioVolume = orgVolumeControlSlider.Value;
                        StaticAccessor.Configuration.Save();
                     }
                  }
                  else
                  {
                     if (Math.Abs(StaticAccessor.Configuration.OriginalAudioVolume - orgVolumeControlSlider.Value) > 1e-3)
                     {
                        _mPlayer.OriginalAudioVolume = 100 - orgVolumeControlSlider.Value;
                     }
                  }
               }
            }
         }
      }
      #endregion

      #region play list
      private void mniPlayListSaveAs_Click(object sender, RoutedEventArgs e)
      {
         string fileName = null;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(
            StaticAccessor.Configuration.IsAirRemoteClient ? "AirRemote" : "Data", "PlayList"));

         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         if (!(sender is string))
         {
            System.Windows.Forms.SaveFileDialog dlg = new System.Windows.Forms.SaveFileDialog();
            dlg.Title = Properties.Resources.N_SavePlayList;
            dlg.DefaultExt = "pl";
            dlg.Filter = "Play List (*.pl)|*.pl";
            dlg.OverwritePrompt = false;

            dlg.InitialDirectory = initPath;

            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
               if (!string.IsNullOrEmpty(dlg.FileName))
               {
                  fileName = dlg.FileName;
                  if (File.Exists(dlg.FileName))
                  {
                     MessageBoxResult result = MessageBox.Show(string.Format(Properties.Resources.P_FileExistWarning, dlg.FileName),
                        Properties.Resources.N_ConfirmSaveAs, MessageBoxButton.YesNo, MessageBoxImage.Question);

                     if (result == MessageBoxResult.No)
                        return;
                  }
               }
            }
         }
         else
         {
            fileName = System.IO.Path.Combine(initPath, System.IO.Path.GetFileName(sender.ToString()));
         }

         if (string.IsNullOrEmpty(fileName))
            return;

         try
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               AirRemoteClientWrapper.SaveCurrentPlayListAsync(System.IO.Path.GetFileName(fileName));
            }

            _playListManager.SaveCurrentListTo(fileName);

            LoadRecentPlayLists();
         }
         catch (Exception ex)
         {
            if (!(sender is string))
               MessageBox.Show(string.Format(Properties.Resources.E_SavePlayListFailed, ex.Message),
                           Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);
         }
      }

      private void OnLoadPlayList(object sender, ExecutedRoutedEventArgs e)
      {
         System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
         dlg.Title = Properties.Resources.N_LoadPlayList;
         dlg.DefaultExt = "pl";
         dlg.Filter = "Play List (*.pl)|*.pl";
         dlg.Multiselect = false;
         dlg.CheckFileExists = false;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         dlg.InitialDirectory = initPath;

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            LoadPlayList(dlg.FileName);
         }
      }

      public void LoadPlayList(string fileName)
      {
         try
         {
            int current;
            _playListManager.LoadPlayList(fileName, out current);

            if (_playListManager.PlayList.Count > 0 &&
               current >= 0 && current < _playListManager.PlayList.Count)
            {
               _playListManager.Current = current;
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.E_LoadPlayListFailed, ex.Message),
                        Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);

            _playListManager.PlayListLoadHistory.PlayListLoaded.Remove(System.IO.Path.GetFileNameWithoutExtension(fileName));
            _playListManager.SavePlayListLoadHistory();
         }
      }

      public void LoadRecentPlayLists()
      {
         StackPanel recentPlayListPanel = (btnPlayList.PopupContent as StackPanel).Children[0] as StackPanel;
         recentPlayListPanel.Children.Clear();
         foreach (KeyValuePair<string, DateTime> playlistLoaded in _playListManager.PlayListLoadHistory.PlayListLoaded.OrderByDescending(pair => pair.Value).Take(5))
         {
            if (string.Equals(playlistLoaded.Key, "LastPlayList", StringComparison.InvariantCultureIgnoreCase))
               continue;

            MenuItem item = new MenuItem();
            item.Header = playlistLoaded.Key;
            recentPlayListPanel.Children.Add(item);
            item.Click += new RoutedEventHandler(mniLoadPlayList_Click);
         }
      }

      private void btnPlayList_Click(object sender, RoutedEventArgs e)
      {
         System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
         dlg.Title = Properties.Resources.N_LoadPlayList;
         dlg.DefaultExt = "pl";
         dlg.Filter = "Play List (*.pl)|*.pl";
         dlg.Multiselect = false;
         string initPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         if (!Directory.Exists(initPath))
            Directory.CreateDirectory(initPath);
         dlg.InitialDirectory = initPath;

         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            LoadPlayList(dlg.FileName);
         }
      }

      public void OnPlayItemsMoved(PlayItemsMovedEventArgs args)
      {
         Execute.OnUIThread(new Action(() =>
         {
            _playListManager.MovePlayItems(args.PlayItems, args.InsertIndex);            
         }));
      }

      public void OnPlayItemsAdded(PlayItemsAddedEventArgs args)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            _playListManager.AddPendingPlayItems(args.PlayItems);

            //no need to warn
            //if (StaticAccessor.Configuration.RandomPlayEnabled &&
            //   !StaticAccessor.Configuration.IsAirRemoteClient)
            //{
            //   if (!_noWarningRandomPlay)
            //   {
            //      bool dontAskMeAgain = false;
            //      if (MessageBoxEx.Show(Properties.Resources.N_StopRandomPlayQ, Properties.Resources.N_AreYouSure,
            //          out dontAskMeAgain) == MessageBoxResult.Yes)
            //      {
            //         _randomPlayStopped = true;
            //         StaticAccessor.PlayListManager.RandomPlayStopped = true;
            //      }
            //      else
            //      {
            //         if (dontAskMeAgain)
            //            _noWarningRandomPlay = dontAskMeAgain;
            //      }
            //   }
            //}

            ShowHidePlayList();
         }));
      }

      void PlayListManager_PlayListChanged(object sender, PlayListChangedEventArgs e)
      {
         if (_playListManager.PlayList.Count == 0 &&
            StaticAccessor.Configuration.RandomPlayEnabled &&
            !StaticAccessor.Configuration.IsAirRemoteClient)
         {
            _mPlayer_OnPlayerStopped(this, null);
         }

         Dispatcher.BeginInvoke(new Action(() =>
         {
            ShowNotification(this.ActualWidth);

            if (_playListManager.PlayList.Count == 0)
            {
               btnSkip.IsPressed = false;
               btnSkip.IsEnabled = false;

               btnReplay.IsPressed = false;
               btnReplay.IsEnabled = false;

               btnSwitchAudio.IsEnabled = false;
               btnPausePlay.IsEnabled = false;

               playerProgressSlider.IsEnabled = false;
               playerProgressSlider.Maximum = 0;
               playerProgressSlider.Value = 0;
            }
            else
            {
               btnSkip.IsEnabled = true;
               btnReplay.IsEnabled = true;
            }

            //removed, handled in _mPlayer_OnPlayerStarted
            //refresh toolbar button
            //if (e != null && e.PlayListChange == PlayListChange.RefreshCurrent)
            //   _UpdatePlayerControl();

            //refresh check icon in search results
            //MethodInfo ktvIDChangeMethod = typeof(KTV).GetMethod("SendPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            //foreach (KTV ktv in ktvSearchControl.lvResultFound.Items)
            //{
            //   ktvIDChangeMethod.Invoke(ktv, new object[]{"ID"});
            //}

            //MethodInfo mediaClipIDChangeMethod = typeof(MediaClip).GetMethod("SendPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            //foreach (MediaClip mc in mediaClipSearchControl.lbxResultFound.Items)
            //{
            //   mediaClipIDChangeMethod.Invoke(mc, new object[] { "ID" });
            //}

            //MethodInfo myPerfIDChangeMethod = typeof(MyPerformance).GetMethod("SendPropertyChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            //foreach (MyPerformance myperf in myperfSearchControl.lvResultFound.Items)
            //{
            //   myPerfIDChangeMethod.Invoke(myperf, new object[] { "ID" });
            //}

            foreach (KTV ktv in ktvSearchControl.lvResultFound.Items )
            {
               ListViewItem item = ktvSearchControl.lvResultFound.ItemContainerGenerator.ContainerFromItem(ktv) as ListViewItem;
               Image img = GetImage(item, "InPlayList") as Image;
               if (img != null)
                  img.Visibility = (System.Windows.Visibility)SongIDInPlayList2CheckConverter.Instance.Convert(ktv.ID.Value, null, null, null);
            }

            foreach (KTV ktv in ktvNameSearchControl.lvResultFound.Items)
            {
               ListViewItem item = ktvNameSearchControl.lvResultFound.ItemContainerGenerator.ContainerFromItem(ktv) as ListViewItem;
               Image img = GetImage(item, "InPlayList") as Image;
               if (img != null)
                  img.Visibility = (System.Windows.Visibility)SongIDInPlayList2CheckConverter.Instance.Convert(ktv.ID.Value, null, null, null);
            }

            foreach (MyPerformance myperf in myperfSearchControl.lvResultFound.Items)
            {
               ListViewItem item = myperfSearchControl.lvResultFound.ItemContainerGenerator.ContainerFromItem(myperf) as ListViewItem;
               Image img = GetImage(item, "InPlayList") as Image;
               if (img != null)
                  img.Visibility = (System.Windows.Visibility)SongIDInPlayList2CheckConverter.Instance.Convert(myperf.ID, null, null, null);
            }

            foreach (MediaClip mc in mediaClipSearchControl.lbxResultFound.Items)
            {
               ListViewItem item = mediaClipSearchControl.lbxResultFound.ItemContainerGenerator.ContainerFromItem(mc) as ListViewItem;
               Image img = GetImage(item, "InPlayList") as Image;
               if (img != null)
                  img.Visibility = (System.Windows.Visibility)SongIDInPlayList2CheckConverter.Instance.Convert(mc.ID, null, null, null);
            }

         }));
      }

      DependencyObject GetImage(DependencyObject parent, string tag)
      {
         try
         {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
               DependencyObject child = VisualTreeHelper.GetChild(parent, i);
               if (child is Image && (child as Image).Tag != null && (child as Image).Tag.ToString() == tag)
                  return child;
               else
               {
                  child = GetImage(child, tag);
                  if (child != null)
                     return child;
               }
            }
         }
         catch { }
         return null;
      }

      //void _playListManager_PlayListLoadHistoryChanged(object sender, EventArgs e)
      //{
      //   playListPanel.mniLoadRecentPlayList.Items.Clear();
      //   foreach (KeyValuePair<string, DateTime> playlistLoaded in _playListManager.PlayListLoadHistory.PlayListLoaded.OrderByDescending(pair => pair.Value).Take(5))
      //   {
      //      MenuItem item = new MenuItem();
      //      item.Header = playlistLoaded.Key;
      //      playListPanel.mniLoadRecentPlayList.Items.Add(item);
      //      item.Click += new RoutedEventHandler(mniLoadPlayList_Click);
      //   }
      //}

      void PlayListManager_CurrentPlayingChanged(object sender, EventArgs e)
      {
         //removed, handled in _mPlayer_OnPlayerStarted
         //Dispatcher.BeginInvoke(new Action(() =>
         //{
         //   _UpdatePlayerControl();
         //}));
      }

      void mniLoadPlayList_Click(object sender, RoutedEventArgs e)
      {
         string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(
            StaticAccessor.Configuration.IsAirRemoteClient ? "AirRemtoe" : "Data", "PlayList"));
         string file;
         if (sender is string)
         {
            file = System.IO.Path.Combine(path, System.IO.Path.GetFileName(sender.ToString()));
         }
         else
         {
            file = System.IO.Path.Combine(path, string.Format("{0}.pl", (sender is MenuItem) ? (sender as MenuItem).Header : sender.ToString()));
            playListPanel.LoadPlayList(file);
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.LoadSavedPlayList(System.IO.Path.GetFileName(file));
         }
      }
      
      #endregion

      #region initialize volume
      private void volumeControlSlider_Loaded(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            (sender as Slider).Value = StaticAccessor.Configuration.SoundVolume;
         }
         else
         {
            if (_mPlayer != null)
               (sender as Slider).Value = _mPlayer.Volume;
         }

         volumeControlSlider = sender as Slider;
      }

      private void orgVolumeControlSlider_Loaded(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
            (sender as Slider).Value = StaticAccessor.Configuration.OriginalAudioVolume;

         orgVolumeControlSlider = sender as Slider;
      }

      private void volumeControlSoundEffectSlider_Loaded(object sender, RoutedEventArgs e)
      {
         (sender as Slider).Value = StaticAccessor.Configuration.SoundEffectVolume;
         volumeControlSoundEffectsSlider = sender as Slider;
      }
      #endregion

      #region player progress
      private void playerProgressSlider_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         StaticAccessor.SeekPlayer(playerProgressSlider.Value);
         playerProgressSlider.Tag = false;
      }

      private void playerProgressSlider_DragStarted(object sender, System.Windows.Controls.Primitives.DragStartedEventArgs e)
      {
         playerProgressSlider.Tag = true;
      }

      Point _progressSliderMouseLocation;
      private void playerProgressSlider_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         _progressSliderMouseLocation = e.GetPosition(this);
      }

      private void playerProgressSlider_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         Point pt = e.GetPosition(this);
         if (Math.Abs(pt.X - _progressSliderMouseLocation.X) > 5)
            return;

         if (playerProgressSlider.IsEnabled && playerProgressSlider.Maximum > 0)
         {
            Point point = e.GetPosition(playerProgressSlider);
            if (point.X > 0 && point.X < playerProgressSlider.ActualWidth)
            {
               //double position = playerProgressSlider.Maximum * point.X / playerProgressSlider.ActualWidth;
               System.Windows.Controls.Primitives.Track track = playerProgressSlider.Template.FindName("PART_Track", playerProgressSlider) as System.Windows.Controls.Primitives.Track;

               Point position = e.MouseDevice.GetPosition(track);

               double value = track.ValueFromPoint(position);

               StaticAccessor.SeekPlayer(value);
            }
            //e.Handled = true;
         }
      }
      #endregion

      private void playListSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
         //if (grid1.ActualWidth > this.ActualWidth)
         //{
         //   // e.can.Canceled = true;
         //   //mediaSelectionColumn.Width = new GridLength(this.ActualWidth - 65);
         //}
         //else
         //{
         //   StaticAccessor.Configuration.WindowLayout.MediaSelectionPanelWidth = mediaSelectionColumn.ActualWidth;
         //   StaticAccessor.Configuration.Save();
         //}
      }

      private void playerSplitter_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
      {
      }

      private void AdjustAudioFilterControl_AudioSettingChanged(object sender, RoutedEventArgs e)
      {
         if (cwAdjustAudioFilter.IsVisible)
            cwAdjustAudioFilter.Close();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            return;
         }
         else if (sender == null ||
            !(sender is AdjustAudioFilterControl) ||
            (sender as AdjustAudioFilterControl).SettingChanged)
         {
            _playListManager.ItemWithEqualizerSetting = _playListManager.CurrentItem;

            if (_mPlayer != null)
            {
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null)
               {
                  _mPlayer.AudioFilters.Enable51Audio = StaticAccessor.Configuration.SelectedAudioFilterSetting.Enable51Audio;
                  _mPlayer.AudioFilters.Equalizer = StaticAccessor.Configuration.SelectedAudioFilterSetting.GetEqualizerSetting();
                  _mPlayer.AudioFilters.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;
               }

               if (StaticAccessor.Configuration.UseStreamPlayServer)
               {
                  StreamPlayClientWrapper.ReplayAsync(_mPlayer.AudioFilters, null);
               }
               else
               {
                  if (_mPlayer.Status == PlayerStatus.Paused || _mPlayer.Status == PlayerStatus.Running)
                     _mPlayer.Replay(true);
                  else
                     _mPlayer.RebuildPlayerArguments();
               }
            }
         }
      }

      #region preview
      public void Configuration_EnablePreviewPlayerChanged(object sender, EventArgs e)
      {
         Execute.OnUIThread(new Action(() =>
         {
            if (StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               StaticAccessor.Configuration.IsPlayListVisible = true;
               StaticAccessor.Configuration.Save();
            }

            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;
               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;

               return;
            }

            if (StaticAccessor.PreviewPlayer != null && StaticAccessor.PreviewPlayer.Visible)
               StaticAccessor.PreviewPlayer.CloseAsync();

            if (StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               StaticAccessor.Configuration.IsPlayListVisible = true;
               StaticAccessor.Configuration.Save();

               gridPlayList.MinWidth = 150;

               playerSplitter.IsEnabled = true;
               playerSplitter.Visibility = System.Windows.Visibility.Visible;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Visible;

               //BuildWinFormMPlayer(true);
               BuildWinFormMPlayerInternal(true);

               MPlayerOverlayWF player = new MPlayerOverlayWF(StaticAccessor.PreviewPlayer, _mplayerPlacementTarget);

               if (StaticAccessor.Configuration.WindowLayout == null)
                  StaticAccessor.Configuration.WindowLayout = new WindowLayout();
               if (StaticAccessor.Configuration.WindowLayout.PlayerHeight == 0)
               {
                  StaticAccessor.Configuration.WindowLayout.PlayerHeight = mediaSelectionColumn.ActualWidth * 0.4;
               }
               playerRow.MinHeight = 120;
               playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);
            }
            else if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;
               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;
            }

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               if (grid1.ActualHeight - playListRow.MinHeight > 40)
               {
                  //mediaSelectionColumn.MaxWidth = this.ActualWidth - 30 - 145;
                  playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;
               }

               if (grid1.ActualHeight - playerRow.MinHeight - 8 > 40)
               {
                  playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
               }
            }
         }));
      }

      void Configuration_IntegratedPlayerVisibilityChanged(object sender, EventArgs e)
      {
         Execute.OnUIThread(new Action(() =>
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               gridPlayList.MinWidth = 80;

               playerSplitter.IsEnabled = false;
               playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;

               playerRow.MinHeight = 0;
               playerRow.Height = new GridLength(0);

               playListRow.MaxHeight = double.PositiveInfinity;

               return;
            }

            if (_mPlayer != null && _mPlayer.Visible)
               _mPlayer.CloseAsync();

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               gridPlayList.MinWidth = 150;

               playerSplitter.IsEnabled = true;
               playerSplitter.Visibility = System.Windows.Visibility.Visible;
               _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Visible;

               //integrated has to be in the same thread
               //BuildWinFormMPlayer(false);
               BuildWinFormMPlayerInternal(false);

               //_mPlayer.Visible = true;
               //_mPlayer.Width = Convert.ToInt32(playerHost.ActualWidth);
               //_mPlayer.Height = Convert.ToInt32(playerHost.ActualHeight);
               //playerHost.Child = _mPlayer;

               //MPlayerOverlay wbo = new MPlayerOverlay(_mPlayer, _mplayerPlacementTarget);
               MPlayerOverlayWF player = new MPlayerOverlayWF(_mPlayer, _mplayerPlacementTarget);

               if (StaticAccessor.Configuration.WindowLayout == null)
                  StaticAccessor.Configuration.WindowLayout = new WindowLayout();
               if (StaticAccessor.Configuration.WindowLayout.PlayerHeight == 0)
               {
                  //StaticAccessor.Configuration.WindowLayout.PlayerHeight = mediaSelectionColumn.ActualWidth * 0.4;
               }
               playerRow.MinHeight = 120;
               playerRow.Height = new GridLength(StaticAccessor.Configuration.WindowLayout.PlayerHeight);
            }
            else
            {
               if (!StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
               {
                  gridPlayList.MinWidth = 80;

                  playerSplitter.IsEnabled = false;
                  playerSplitter.Visibility = System.Windows.Visibility.Collapsed;
                  _mplayerPlacementTarget.Visibility = System.Windows.Visibility.Collapsed;

                  playerRow.MinHeight = 0;
                  playerRow.Height = new GridLength(0);

                  playListRow.MaxHeight = double.PositiveInfinity;
               }

               BuildWinFormMPlayerInternal(false);
               //BuildWinFormMPlayerInNewThread(false);

               if (_mPlayer != null)
               {
                  _mPlayer.ShowHideUI(false);
                  _mPlayer.TopLevel = true;
               }
            }

            if (StaticAccessor.Configuration.IntegratePlayerInMainUI ||
               StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
            {
               //mediaSelectionColumn.MaxWidth = this.ActualWidth - 30 - 145;
               if (grid1.ActualHeight - playListRow.MinHeight > 40)
                  playerRow.MaxHeight = grid1.ActualHeight - playListRow.MinHeight;

               if (grid1.ActualHeight - playerRow.MinHeight - 8 > 40)
                  playListRow.MaxHeight = grid1.ActualHeight - playerRow.MinHeight - 8;
            }

            if (StaticAccessor.PlayListManager.CurrentItem != null)
            {
               if (_mPlayer != null)
               {
                  _mPlayer.ShowHideUI(true);
               }
               StaticAccessor.PlayListManager.Current = StaticAccessor.PlayListManager.Current;
            }
         }));
      }

      void PreviewPlayer_OnClosePreview(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            StaticAccessor.Configuration.UseIntegratedPlayerToPreview = false;
            StaticAccessor.Configuration.Save();
            Configuration_EnablePreviewPlayerChanged(this, null);
         });
      }
      #endregion

      #region player events
      int _posChangedLock = 0;
      void _mPlayer_OnCurrentReplayPositionChanged(object sender, PositionEventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _posChangedLock, 1, 0))
            {
               try
               {
                  Execute.OnUIThreadAsync(new Action(() =>
                  {
                     try
                     {
                        if (AdminSetting.Instance.IsCommercialMode && e.Position > 60 && !CheckAppStatus())
                        {
                           MessageBox.Show("This copy of application is not registered. Player will stop after playing 1 min.\nPlease contact support@okeoke.net on how to register the application.");
                           StaticAccessor.PlayListManager.PlayNext();
                        }

                        if (!(bool)playerProgressSlider.Tag)
                           playerProgressSlider.Value = e.Position;
                     }
                     catch { }
                  }));
               }
               finally
               {
                  _posChangedLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _mPlayer_OnLocaleWarning(object sender, EventArgs e)
      {
         if (StaticAccessor.Configuration != null)
         {
            if (StaticAccessor.Configuration.LocaleWarningShown)
               return;

            StaticAccessor.Configuration.LocaleWarningShown = true;
            try { StaticAccessor.Configuration.Save(); } catch { }
         }

         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            string changeLocale = string.Empty;
            if (Environment.OSVersion.Version.Major < 6)
               changeLocale = Properties.Resources.N_ChangeLocaleXP;
            else
               changeLocale = Properties.Resources.N_ChangeLocaleVista;

            MessageBox.Show(Properties.Resources.N_LocaleWarning + "\n\n" + changeLocale,
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
         }));
      }

      void _mPlayer_OnDirect3dFailureWarning(object sender, EventArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            MessageBox.Show(string.Format(Properties.Resources.P_Direct3dFailureWarning, Properties.Resources.N_UseDirectX),
               Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
         }));
      }         
 
      void _mPlayer_OnKeyUp(object sender, System.Windows.Forms.KeyEventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            ShortcutAction action;

            Key key = System.Windows.Input.KeyInterop.KeyFromVirtualKey(e.KeyValue);
            if (!Shortcuts.Actions.TryGetValue(key, out action))
               return;
            else
               HandleShortcut(action);
         });
      }

      public void _mPlayer_OnPlayerStopped(object sender, EventArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
            {
               _currentPositionTimer.Stop();

               _UpdatePlayerControl();

               if (StaticAccessor.Configuration.RandomPlayEnabled &&
                  !StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  try
                  {
                     KTV ktv = StaticAccessor.OkeDBAccessor.GetRandomKTV();
                     if (ktv != null)
                     {
                        List<PlayItem> items = new List<PlayItem>();
                        PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv);
                        item.IsRandomSelected = true;
                        items.Add(item);
                        StaticAccessor.PlayListManager.AddPendingPlayItems(items);
                     }
                     else
                     {
                        StaticAccessor.Configuration.RandomPlayEnabled = false;
                        MessageBox.Show(Properties.Resources.N_RandomPlayStoppedNoSongFound, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
                     }
                  }
                  catch (Exception ex)
                  {
                     ExceptionHandler.HandleException(ex);
                  }
               }
            }));
      }

      void _mPlayer_OnNextPlayItemAlert(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            if ((StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke ||
               StaticAccessor.Configuration.PlayMode == PlayMode.OrderedReplay) &&
               _playListManager.PlayList.Count > 1)
            {
               string msg = string.Empty;
               int index = 0;
               if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke &&
                  !_playListManager.IsPlayListLocked)
                  index = 1;
               else
               {
                  if (_playListManager.Current == _playListManager.PlayList.Count - 1)
                  {
                     index = 0;
                  }
                  else
                  {
                     index = _playListManager.Current + 1;
                  }
               }
               try
               {
                  PlayItem item = _playListManager.PlayList[index];

                  if (item.KTV != null)
                     msg = string.Format("{0}: {1} - {2}", Properties.Resources.N_NextKTV,
                        item.KTV.Singer == null ? "" : item.KTV.Singer.Name,
                        item.KTV.SongName);
                  else
                     msg = string.Format("{0}: {1}", Properties.Resources.N_NextItem, item.Name);

                  StaticAccessor.ShowMessageInPlayer(msg);
               }
               catch { }
            }
         });
      }

      void _mPlayer_OnMuteOnChanged(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            if (_mPlayer.MuteOn)
            {
               StaticAccessor.IsPlayerMuted = true;

               UpdateVolumeImage(true);
            }
            else
            {
               StaticAccessor.IsPlayerMuted = false;

               UpdateVolumeImage();
            }
         });
      }

      void _mPlayer_OnPlayerStarted(object sender, EventArgs e)
      {
         Dispatcher.BeginInvoke(new Action(() =>
         {
            _UpdatePlayerControl();

            playerProgressSlider.IsEnabled = true;
            playerProgressSlider.Maximum = _mPlayer.MaxReplayPosition;
            playerProgressSlider.Value = _mPlayer.CachedCurrentReplayPosition;
            _currentPositionTimer.Start();
            if (StaticAccessor.PlayListManager.CurrentItem != null &&
               StaticAccessor.PlayListManager.CurrentItem.KTV != null)
            {
               KTVPickHistory.Instance.Add(StaticAccessor.PlayListManager.CurrentItem.KTV, 1);
            }
         }));
      }

      object playImageSource = (new ImageSourceConverter()).ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/play2.png");
      object pauseImageSource = (new ImageSourceConverter()).ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/pause2.png");

      void _mPlayer_OnPlayerPausedChanged(object sender, EventArgs e)
      {
         PlayerStatus status = _mPlayer.Status;
         Execute.OnUIThreadAsync(new Action(() =>
         {
            ImageSourceConverter imgs = new ImageSourceConverter();
            if (status == PlayerStatus.Paused)
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, playImageSource);
                  //imgs.ConvertFromString("pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
               btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePlay;
               _currentPositionTimer.Stop();
            }
            else
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, pauseImageSource);
                  //imgs.ConvertFromString("pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
               btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePause;
               _currentPositionTimer.Start();
            }
         }));
      }

      void _currentPositionTimer_Tick(object sender, EventArgs e)
      {
         try
         {
            if (!(bool)playerProgressSlider.Tag)
               playerProgressSlider.Value += _currentPositionTimer.Interval.TotalSeconds;
         }
         catch { }
      }

      void player_OnMouseInUpperScreen(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            try
            {
               if (_mPlayer.PlayerViewState == ViewState.FullScreen)
               {
                  System.Windows.Forms.Screen playerScreen = _mPlayer.GetPlayerScreen();

                  if (playerScreen == null)
                     return;

                  System.Windows.Forms.Screen mainScreen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);

                  if (playerScreen.WorkingArea == mainScreen.WorkingArea)
                  {
                     _mPlayer.SetTopMost(false);

                     this.Top = 0;
                     this.Left = mainScreen.WorkingArea.Left + mainScreen.WorkingArea.Width - this.ActualWidth;

                     this.Activate();
                  }
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         });
      }

      void player_OnVolumeChanged(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            if (StaticAccessor.Player != null)
            {
               playerVolumeSlider.Value = StaticAccessor.Player.Volume;
               volumeControlSlider.Value = StaticAccessor.Player.Volume;
               StaticAccessor.Configuration.SoundVolume = Convert.ToInt32(StaticAccessor.Player.Volume);
            }
         });
      }

      void _mPlayer_OnAudioTrackMismatchWarning(object sender, AudioTrackEventArg e)
      {
         Execute.OnUIThreadAsync(() =>
         {
            try
            {
               //adjust current play item, replay

               if (e.AudioTracksFromMPlayerOutput == null ||
                  e.AudioTracksFromMPlayerOutput.Count < 2)
                  return;

               //get KTV object
               if (StaticAccessor.PlayListManager.CurrentItem == null ||
                  StaticAccessor.PlayListManager.CurrentItem.KTV == null ||
                  StaticAccessor.PlayListManager.CurrentItem.MyPerformance != null)
                  return;

               Execute.OnUIThread(new Action(() =>
               {
                  KTV ktv = StaticAccessor.PlayListManager.CurrentItem.KTV;

                  //make sure the file is the one currently playing
                  if (!string.Equals(System.IO.Path.GetFullPath(StaticAccessor.Player.MediaFile),
                     System.IO.Path.GetFullPath(ktv.Path), StringComparison.InvariantCultureIgnoreCase))
                     return;

                  StaticAccessor.Player.Stop();

                  List<int> audioTracks = e.AudioTracksFromMPlayerOutput;

                  StringBuilder tracks = new StringBuilder();
                  audioTracks.ForEach(t => tracks.Append(string.Format("{0},", t)));
                  ktv.AudioTracks = tracks.ToString().TrimEnd(',');

                  if (audioTracks.Count > 1 &&
                              ktv.AidAcc.HasValue &&
                              ktv.AidOrg.HasValue &&
                              ktv.AidAcc.Value >= 0 &&
                              ktv.AidOrg.Value >= 0)
                  {
                     if (!audioTracks.Contains(ktv.AidAcc.Value))
                     {
                        if (ktv.AidAcc.Value > ktv.AidOrg.Value)
                           ktv.AidAcc = audioTracks[1];
                        else
                           ktv.AidAcc = audioTracks[0];
                     }

                     if (!audioTracks.Contains(ktv.AidOrg.Value))
                     {
                        if (ktv.AidAcc.Value > ktv.AidOrg.Value)
                           ktv.AidOrg = audioTracks[0];
                        else
                           ktv.AidOrg = audioTracks[1];
                     }
                  }

                  ktv.Version = ktv.Version.HasValue ? -Math.Abs(ktv.Version.Value) - 1 : -1;

                  StaticAccessor.SubmitMyDBChanges();

                  StaticAccessor.PlayListManager.PlayCurrent();
               }));
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }
         });
      }

      #endregion

      #region bottom Toolbar
      private void btnSearchSinger_Click(object sender, RoutedEventArgs e)
      {
         Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.Singer);
         Search.Instance.SelectedNameLetterCount = null;
         Search.Instance.SingerSearchOption.ClearOptions();
         BindingExpression be = BindingOperations.GetBindingExpression(searchOptionPanel.searchType, UIElement.VisibilityProperty);
         be.UpdateTarget();
      }

      private void btnSearchKTV_Click(object sender, RoutedEventArgs e)
      {
         Search.Instance.SelectedSearchType = Search.Instance.SearchTypes.FirstOrDefault(p => p.Key == SearchType.KTVQuickSearch);
         Search.Instance.SelectedNameLetterCount = null;
         Search.Instance.KTVSearchOption.ClearOptions();
      }

      private void PlayModeMenuItem_Click(object sender, RoutedEventArgs e)
      {
         //hide popup
         if (StaticAccessor.Configuration.ClickOpenPopupMenu)
         {
            modeSelection.popup1.IsOpen = false;
         }
         else
         {
            modeSelection.IsMouseOverMe = false;
         }

         if (sender is MenuItem)
         {
            MenuItem menu = sender as MenuItem;
            
            StaticAccessor.Configuration.PlayMode = (PlayMode)PlayModeConverter.Instance.ConvertBack(menu.Header, null, null, null);
            AirRemoteClientWrapper.SetPlayMode(StaticAccessor.Configuration.PlayMode);
         }
         else
            StaticAccessor.Configuration.PlayMode = (PlayMode)sender;

         if (StaticAccessor.Player != null)
            StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;
         StaticAccessor.Configuration.Save();

         //Slider orgVolumeControl = cwVolumeControl.FindUid("orgVolumeControl") as Slider;
         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
         {
            orgVolumeControl.Visibility = System.Windows.Visibility.Visible;
            orgVolumeControl.Value = StaticAccessor.Configuration.OriginalAudioVolume;
         }
         else
         {
            orgVolumeControl.Visibility = System.Windows.Visibility.Collapsed;
            orgVolumeControl.Value = 100;
         }

         //if (StaticAccessor.Configuration.PlayMode == PlayMode.RandomReplay)
         //{
         //   playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Collapsed;
         //}
         //else 

         //if(StaticAccessor.Configuration.PlayMode == PlayMode.RandomReplay)
         //{
         //    playListPanel.LockUnlockControl.Visibility = System.Windows.Visibility.Collapsed;
         //}
         //else 

         if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
         {
            if (!StaticAccessor.Configuration.DefaultUnlockPlayListInNoneKaraokeMode)
            {
               _playListManager.IsPlayListLocked = true;
            }
            else
            {
               _playListManager.IsPlayListLocked = false;
            }
         }
         else
         {
            if (StaticAccessor.Configuration.DefaultLockPlayListInKaraokeMode)
            {
               _playListManager.IsPlayListLocked = true;
            }
            else
            {
               _playListManager.IsPlayListLocked = false;
            }
         }
         playListPanel.UpdateLockUnlockButton();
      }

      private void EnableRandomAddSongeMenuItem_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.RandomPlayEnabled = ((MenuItem)sender).IsChecked;

         if (StaticAccessor.Configuration.RandomPlayEnabled)
         {
            if (!StaticAccessor.Configuration.IsAirRemoteClient && 
               StaticAccessor.PlayListManager.PlayList.Count == 0)
            {
               _mPlayer_OnPlayerStopped(this, null);
            }
            else
            {
               AirRemoteClientWrapper.ChangeRandomPlayEnabled(StaticAccessor.Configuration.RandomPlayEnabled);
            }
         }
      }

      private void PlayAccAudio4RandomAddedSongMenuItem_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong = !((MenuItem)sender).IsChecked;
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.ChangePlayAccAudio4RandomAddedSong(StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong);
         }
      }      

      public void btnSkip_Click(object sender, RoutedEventArgs e)
      {
         //BackgroundWorker worker = new BackgroundWorker();
         //worker.DoWork += new DoWorkEventHandler(worker_DoWork);
         //worker.RunWorkerAsync();

         _playListManager.IncrementSkipCount();

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
         {
            //StaticAccessor.Recorder.Cancel();
            StaticAccessor.SaveMyPerformance();
         }
         else
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SkipCurrent, null);
         }

         btnPausePlay.IsEnabled = false;
         btnSwitchAudio.IsEnabled = false;
      }

      void worker_DoWork(object sender, DoWorkEventArgs e)
      {
         //this.Dispatcher.BeginInvoke(new Action(() =>
         //{
         playListPanel.OnSkip(this, null);
         //}));
      }

      public void btnReplay_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.ReplayCurrent, null);
         }
         else
         {
            playListPanel.OnReplay(this, null);
         }
      }

      public void btnPausePlay_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient ||
            StaticAccessor.Configuration.UseStreamPlayServer)
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
               AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.PausePlayCurrent, null);
            else
            {
               StreamPlayClientWrapper.PausePlayAsync(!StaticAccessor.IsRemotePlayerPaused);
               StaticAccessor.IsRemotePlayerPaused = !StaticAccessor.IsRemotePlayerPaused;
            }

            ImageSourceConverter imgs = new ImageSourceConverter();
            if (StaticAccessor.IsRemotePlayerPaused)
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, playImageSource);
                  //imgs.ConvertFromString("pack://application:,,,/OkeOke.net;component/themes/images/play2.png"));
               btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePlay;
            }
            else
            {
               (btnPausePlay.ButtonContent as Image).SetValue(Image.SourceProperty, pauseImageSource);
                  //imgs.ConvertFromString("pack://application:,,,/OkeOke.net;component/themes/images/pause2.png"));
               btnPausePlay.ButtonTitle = Properties.Resources.N_ButtonTitlePause;
            }
         }
         else
         {
            if (_mPlayer.Status == PlayerStatus.Paused)
               playListPanel.OnPlay(this, null);
            else
               playListPanel.OnPause(this, null);

            if (_mPlayer.UseMediaPlayer)
            {
               _mPlayer_OnPlayerPausedChanged(this, null);
            }
         }
      }

      object orgImageSource = (new ImageSourceConverter()).ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/audioorg.png");
      object accImageSource = (new ImageSourceConverter()).ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/audio2.png");
      public void btnSwitchAudio_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.PlayListManager == null || StaticAccessor.PlayListManager.CurrentItem == null)
            return;

         if (StaticAccessor.PlayListManager.CurrentItem.KTV != null && 
            StaticAccessor.PlayListManager.CurrentItem.MyPerformance == null)
         {
            KTV ktv = StaticAccessor.PlayListManager.CurrentItem.KTV;
            //hack to force to check if file property is good, e.g., two audio track and org/acc is 0/1
            bool alreadyCorrect;
            bool doCheck = TryValidateMediaFile(out alreadyCorrect);
            // this is disabled, 3click will flip the acc/org if audio track # and acc/org setting are valid
            //if (doCheck && alreadyCorrect)
            //{
            //   int trackCount = ktv.AudioTrackNum.Value;

            //   MessageBox.Show(string.Format("The KTV record's info is already correct. It has {0} audio track(s).\n{1} {2}: Original audio\n{3} {4}: Accompaniment audio",
            //      trackCount, 
            //      ktv.AidOrg.Value < 0 ? "Channel" : "Track",
            //      ktv.AidOrg.Value < 0 ? ((OkeOke.Common.AudioChannel)(ktv.AidOrg.Value)).ToString() : ktv.AidOrg.Value.ToString(),
            //      ktv.AidAcc.Value < 0 ? "Channel" : "Track",
            //      ktv.AidAcc.Value < 0 ? ((OkeOke.Common.AudioChannel)(ktv.AidAcc.Value)).ToString() : ktv.AidAcc.Value.ToString()));
            //}
            //else if (doCheck && !alreadyCorrect)
            if(doCheck)
            {
               // restart player...
               StaticAccessor.Player.Pause(true);
               StaticAccessor.PlayListManager.CurrentItem.StartPosition = playerProgressSlider.Value;
               StaticAccessor.Player.MediaInfo.AidAcc = ktv.AidAcc;
               StaticAccessor.Player.MediaInfo.AidOrg = ktv.AidOrg;
               StaticAccessor.PlayListManager.PlayCurrent(playerProgressSlider.Value);

               StaticAccessor.AudioSelection.IsPlayingOriginal = false;
                
               btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleOriginal;
               (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, orgImageSource);
               
               return;
            }
         }

         if (!StaticAccessor.Configuration.IsAirRemoteClient)
         {
            if (StaticAccessor.Player == null)
               return;

            if (StaticAccessor.Player.Paused)
            {
               btnPausePlay_Click(this, null);
            }
         }

         playListPanel.OnSwitchAudio(this, null);
         UpdatebtnSwitchAudioPopupContent();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            StaticAccessor.AudioSelection.IsPlayingOriginal = !StaticAccessor.AudioSelection.IsPlayingOriginal;
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SwitchAudio, null);
            if (!StaticAccessor.AudioSelection.IsPlayingOriginal)
            {
               btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleOriginal;
               (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, orgImageSource);
            }
            else
            {
               btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleAccompaniment;
               (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, accImageSource);
            }
         }
         else
         {
            if (StaticAccessor.AudioSelection.IsPlayingOriginal)
            {
               btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleAccompaniment;
               (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, accImageSource);
            }
            else
            {
               btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleOriginal;
               (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, orgImageSource);
            }
         }
      }

      private void UpdatebtnSwitchAudioPopupContent()
      {
         try
         {
            if (_playListManager.CurrentItem == null ||
               AdminSetting.Instance.IsCommercialMode ||
               !StaticAccessor.Configuration.ShowDetailAudioTracks)
               return;

            if (btnSwitchAudio == null ||
               btnSwitchAudio.PopupContent == null)
               return;

            //update dropdownmenu checkboxes
            StackPanel panel = btnSwitchAudio.PopupContent as StackPanel;
            foreach (object o in panel.Children)
            {
               MenuItem item = o as MenuItem;
               if (item == null)
                  continue;

               int index;
               if (!int.TryParse(item.Tag.ToString(), out index))
               {
                  item.IsChecked = _playListManager.CurrentItem.VoiceRemoval;
                  continue;//vocalremoval
               }

               if (index < 0)
               {
                  if (_playListManager.CurrentItem.SelectedAudioChannel == null)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     if ((int)_playListManager.CurrentItem.SelectedAudioChannel.Value == index)
                     {
                        item.IsChecked = true;
                     }
                     else
                     {
                        item.IsChecked = false;
                     }
                  }
               }
               else
               {
                  if (_playListManager.CurrentItem.SelectedAudioTrack == null)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     if ((int)_playListManager.CurrentItem.SelectedAudioTrack.Value == index)
                     {
                        item.IsChecked = true;
                     }
                     else
                     {
                        item.IsChecked = false;
                     }
                  }
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnRecord_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(StaticAccessor.IsRecorderEnabled ? ShortcutAction.DisableRecorder : ShortcutAction.EnableRecorder, null);
         }

         ImageSourceConverter imgs = new ImageSourceConverter();

         if (StaticAccessor.IsRecorderEnabled)
         {
            StaticAccessor.SaveMyPerformance();

            StaticAccessor.IsRecorderEnabled = false;
            btnRecord.ToolTip = Properties.Resources.N_EnableRecord;

            (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/record.png"));

            if (StaticAccessor.Configuration.RecordVideo)
            {
               StaticAccessor.VideoRecorder.Hide();
               StaticAccessor.VideoRecorder.UnloadDevice();
            }
         }
         else
         {
            if (string.IsNullOrEmpty(StaticAccessor.Configuration.RecordedKTVFolder))
            {
               MessageBox.Show(Properties.Resources.N_NoRecordedKTVFolderConfigured, Properties.Resources.N_ConfigurationError, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            StaticAccessor.IsRecorderEnabled = true;
            btnRecord.ToolTip = Properties.Resources.N_DisableRecord;

            (btnRecord.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/norecord.png"));

            if (!StaticAccessor.Configuration.IsRecordingFuncDetailWarned &&
               sender != null) //ignore msgbx if the command is from airremote
            {
               bool dontAskAgain;
               MessageBoxEx.Show(string.Format(Properties.Resources.N_RecordingFuncDetail,
                     System.IO.Path.GetFullPath(StaticAccessor.Configuration.RecordedKTVFolderFullPath)),
                  Properties.Resources.N_RecordingEnabled,
                  MessageBoxButton.OK, out dontAskAgain);
               if (dontAskAgain)
               {
                  StaticAccessor.Configuration.IsRecordingFuncDetailWarned = true;
                  StaticAccessor.Configuration.Save();
               }
            }

            if (StaticAccessor.Configuration.RecordVideo)
            {
               StaticAccessor.VideoRecorder.Show();
               StaticAccessor.VideoRecorder.LoadDevice();
            }

         }
      }

      private void _UpdatePlayerControl()
      {
         Dispatcher.BeginInvoke(new Action(() =>
         {
            btnSkip.IsEnabled = (_playListManager.CurrentItem != null);
            btnReplay.IsEnabled = (_playListManager.CurrentItem != null);
            if (_mPlayer != null)
            {
               btnPausePlay.IsEnabled = (_mPlayer.Status == PlayerStatus.Running || _mPlayer.Status == PlayerStatus.Paused);
               btnSwitchAudio.IsEnabled = (_mPlayer.Status == PlayerStatus.Running || _mPlayer.Status == PlayerStatus.Paused) && !_mPlayer.UseMediaPlayer;
               btnEq.IsEnabled = !_mPlayer.UseMediaPlayer;

               if (orgVolumeControlSlider != null)
                  orgVolumeControlSlider.IsEnabled = !_mPlayer.UseMediaPlayer;

               StaticAccessor.AudioSelection.IsPlayingOriginal = _mPlayer.IsPlayingOriginal;               
            }
            else
            {
               btnPausePlay.IsEnabled = false;
               btnSwitchAudio.IsEnabled = false;
            }

            if (btnSwitchAudio.IsEnabled)
            {
               if (StaticAccessor.AudioSelection.IsPlayingOriginal)
               {
                  btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleAccompaniment;
                  (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, accImageSource);
               }
               else
               {
                  btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleOriginal;
                  (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, orgImageSource);
               }
            }

            //mniPlayListSaveAs.IsEnabled = (_playListManager.PlayList.Count != 0);

            if (StaticAccessor.Configuration.ShowDetailAudioTracks &&
               !AdminSetting.Instance.IsCommercialMode &&
               btnSwitchAudio.PopupContent is StackPanel)
            {
               StackPanel menuPanel = btnSwitchAudio.PopupContent as StackPanel;
               menuPanel.Children.Clear();
               if (_playListManager.CurrentItem != null && _playListManager.CurrentItem.MyPerformance == null)
               {
                  MenuItem item;
                  Separator separator;

                  item = new MenuItem();
                  item.Header = Properties.Resources.N_VoiceRemoval;
                  item.Tag = "VoiceRemoval";
                  item.IsCheckable = true;
                  item.Click += new RoutedEventHandler(audioControlItem_Click);
                  item.IsChecked = _playListManager.CurrentItem.VoiceRemoval;
                  if (_mPlayer != null)
                     _mPlayer.VoiceRemoval = _playListManager.CurrentItem.VoiceRemoval;
                  menuPanel.Children.Add(item);

                  separator = new Separator();
                  menuPanel.Children.Add(separator);

                  item = new MenuItem();
                  item.Header = Properties.Resources.N_LeftAudioChannel;
                  item.Tag = (int)OkeOke.ZMPlayer.AudioChannel.Left;
                  item.IsCheckable = true;
                  item.Click += new RoutedEventHandler(audioControlItem_Click);
                  if (_playListManager.CurrentItem.SelectedAudioTrack != null ||
                      (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                      _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left))
                     item.IsChecked = true;
                  else if (_playListManager.CurrentItem.MediaClip != null)
                     item.IsChecked = true;
                  menuPanel.Children.Add(item);

                  if (!_playListManager.CurrentItem.OnlyOneChannel)
                  {
                     item = new MenuItem();
                     item.Header = Properties.Resources.N_RightAudioChannel;
                     item.Tag = (int)OkeOke.ZMPlayer.AudioChannel.Right;
                     item.IsCheckable = true;
                     item.Click += new RoutedEventHandler(audioControlItem_Click);
                     if (_playListManager.CurrentItem.SelectedAudioTrack != null ||
                         (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                         _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Right))
                        item.IsChecked = true;
                     else if (_playListManager.CurrentItem.MediaClip != null)
                        item.IsChecked = true;
                     menuPanel.Children.Add(item);
                  }

                  separator = new Separator();
                  menuPanel.Children.Add(separator);

                  if (_playListManager.CurrentItem.AudioTracks != null &&
                      _playListManager.CurrentItem.AudioTracks.Count > 1)
                  {
                     foreach (int id in _playListManager.CurrentItem.AudioTracks)
                     {
                        item = new MenuItem();
                        item.Header = string.Format("{0} {1}", Properties.Resources.N_AudioTrack, id);
                        item.Tag = id;
                        item.IsCheckable = true;
                        item.Click += new RoutedEventHandler(audioControlItem_Click);
                        menuPanel.Children.Add(item);

                        if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                            _playListManager.CurrentItem.SelectedAudioTrack.Value == id)
                           item.IsChecked = true;
                        else if (_playListManager.CurrentItem.MediaClip != null &&
                           _playListManager.CurrentItem.AudioTracks.IndexOf(id) == 0)
                           item.IsChecked = true;
                     }
                  }
               }
            }
         }));
      }

      public void btnVolume_Click(object sender, RoutedEventArgs e)
      {
         cwVolumeControl.Show();
      }

      private void UpdateVolumeImage(bool isMuted = false)
      {
         ImageSourceConverter imgs = new ImageSourceConverter();

         if (!isMuted)
         {
            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/sound.png"));

            (btnVolumeOnOff.Content as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/audio_volume_high.png"));

            btnMute.Content = Properties.Resources.N_TurnMuteOn;
         }
         else
         {
            (btnVolume.ButtonContent as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/nosound.png"));

            (btnVolumeOnOff.Content as Image).SetValue(Image.SourceProperty, imgs.ConvertFromString(
               "pack://application:,,,/OkeOke.net;component/themes/images/audio_volume_mute.png"));

            btnMute.Content = Properties.Resources.N_TurnMuteOff;
         }
      }

      private void btnMute_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }
         else
         {
            StaticAccessor.MutePlayer(true);

            StaticAccessor.IsPlayerMuted = true;

            UpdateVolumeImage(true);
         }
      }

      private void btnVolumeDown_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         int newVolume = StaticAccessor.Configuration.SoundVolume - 10;
         if (newVolume < 0)
            newVolume = 0;
         StaticAccessor.Configuration.SoundVolume = newVolume;

         StaticAccessor.SetPlayerVolume(newVolume);

         volumeControlSlider.Value = newVolume;
      }

      private void btnVolumeUp_Click(object sender, RoutedEventArgs e)
      {
         if (StaticAccessor.IsPlayerMuted)
         {
            ImageSourceConverter imgs = new ImageSourceConverter();

            StaticAccessor.MutePlayer(false);

            StaticAccessor.IsPlayerMuted = false;

            UpdateVolumeImage();
         }

         int newVolume = StaticAccessor.Configuration.SoundVolume + 10;
         if (newVolume < 0)
            newVolume = 0;
         StaticAccessor.Configuration.SoundVolume = newVolume;

         StaticAccessor.SetPlayerVolume(newVolume);

         volumeControlSlider.Value = newVolume;
      }

      void audioControlItem_Click(object sender, RoutedEventArgs e)
      {
         MenuItem item = sender as MenuItem;
         if (item == null || _playListManager.CurrentItem == null)
            return;

         if (_playListManager == null || _playListManager.CurrentItem == null)
         {
            MessageBox.Show("There is nothing playing, action is invalid. Please contract support for help.", Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         if (item.Tag is string)
         {
            if (string.Equals(item.Tag.ToString(), "VoiceRemoval", StringComparison.InvariantCultureIgnoreCase))
            {
               _playListManager.CurrentItem.VoiceRemoval = item.IsChecked;
            }
         }
         else
         {
            switch ((int)item.Tag)
            {
               case (int)OkeOke.ZMPlayer.AudioChannel.Left:
                  if (item.IsChecked)
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  else
                  {
                     if (_playListManager.CurrentItem.KTV != null &&
                         _playListManager.CurrentItem.MyPerformance == null &&
                          _playListManager.CurrentItem.KTV.AudioTrackNum == -1)
                     {
                        item.IsChecked = true;
                     }
                     else
                     {
                        _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Right;
                        foreach (object o in (item.Parent as StackPanel).Children)
                        {
                           if (!(o is MenuItem) || (o as MenuItem) == item)
                              continue;

                           int index;
                           if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                              continue;//vocalremoval

                           if ((int)((o as MenuItem).Tag) == (int)OkeOke.ZMPlayer.AudioChannel.Right)
                              (o as MenuItem).IsChecked = true;
                        }
                     }
                  }
                  break;
               case (int)OkeOke.ZMPlayer.AudioChannel.Right:
                  if (item.IsChecked)
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  else
                  {
                     _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Left;
                     foreach (object o in (item.Parent as StackPanel).Children)
                     {
                        if (!(o is MenuItem) || (o as MenuItem) == item)
                           continue;

                        int index;
                        if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                           continue;//vocalremoval

                        if ((int)((o as MenuItem).Tag) == (int)OkeOke.ZMPlayer.AudioChannel.Left)
                           (o as MenuItem).IsChecked = true;
                     }
                  }
                  break;
               default:
                  if (!item.IsChecked)
                  {
                     item.IsChecked = true;
                  }
                  else
                  {
                     foreach (object o in (item.Parent as StackPanel).Children)
                     {
                        if (!(o is MenuItem) || (o as MenuItem) == item)
                           continue;

                        int index;
                        if (!int.TryParse((o as MenuItem).Tag.ToString(), out index))
                           continue;//vocalremoval

                        if (o is MenuItem && index >= 0)
                        {
                           (o as MenuItem).IsChecked = false;
                        }
                        else if (o is MenuItem && index < 0)
                        {
                           (o as MenuItem).IsChecked = true;
                        }
                     }
                     _playListManager.CurrentItem.SelectedAudioTrack = (int)item.Tag;
                     _playListManager.CurrentItem.SelectedAudioChannel = null;
                  }
                  break;
            }
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.SwitchAudio, _playListManager.CurrentItem);
         }
         else if (StaticAccessor.Configuration.UseStreamPlayServer)
         {
            StaticAccessor.PlayListManager.PlayCurrent(StaticAccessor.RemotePlayerPosition, false);
         }
         else
         {
            SwitchToSelectedAudio();
         }
      }

      private void SwitchToSelectedAudio()
      {
         try
         {
            if (_playListManager == null || _playListManager.CurrentItem == null || _mPlayer == null)
               return;

            _mPlayer.SwitchAudio(_playListManager.CurrentItem.SelectedAudioChannel, _playListManager.CurrentItem.SelectedAudioTrack, _playListManager.CurrentItem.VoiceRemoval);

            string msg = string.Empty;
            bool audioSelectionMatch = false;

            if (_playListManager.CurrentItem.KTV != null && _playListManager.CurrentItem.MyPerformance == null)
            {
               if (_playListManager.CurrentItem.KTV.AidAcc != null &&
                   _playListManager.CurrentItem.KTV.AidOrg != null)
               {
                  bool switchToOrg = false;
                  if (_playListManager.CurrentItem.KTV.AidAcc.Value >= 0)
                  {
                     if (_playListManager.CurrentItem.SelectedAudioChannel == null)
                     {
                        audioSelectionMatch = true;
                        if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                            _playListManager.CurrentItem.KTV.AidOrg.Value == _playListManager.CurrentItem.SelectedAudioTrack)
                        {
                           switchToOrg = true;
                        }
                        else
                        {
                           switchToOrg = false;
                        }
                     }
                  }
                  else if (_playListManager.CurrentItem.SelectedAudioTrack == null)
                  {
                     if (_playListManager.CurrentItem.KTV.AidAcc == -3)
                     {
                        if (_playListManager.CurrentItem.SelectedAudioChannel == null)
                        {
                           audioSelectionMatch = true;

                           if (_playListManager.CurrentItem.VoiceRemoval)
                           {
                              switchToOrg = false;
                           }
                           else
                           {
                              switchToOrg = true;
                           }
                        }
                     }
                     else
                     {
                        if (!_playListManager.CurrentItem.VoiceRemoval)
                        {
                           audioSelectionMatch = true;
                           if (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                               _playListManager.CurrentItem.KTV.AidAcc.Value == (int)_playListManager.CurrentItem.SelectedAudioChannel.Value)
                           {
                              switchToOrg = false;
                           }
                           else
                           {
                              switchToOrg = true;
                           }
                        }
                     }
                  }

                  if (switchToOrg)
                     msg = Properties.Resources.N_OriginalAudio;
                  else if (!StaticAccessor.Configuration.DisableSmoothAudioSwitch)
                  {
                     msg = Properties.Resources.N_AccompanimentAudio;
                     if (StaticAccessor.Configuration.OriginalAudioVolume >= 1 &&
                        StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke &&
                        !StaticAccessor.Configuration.UseStreamPlayServer)
                     {
                        msg += string.Format("({0:##}%{1})",
                           StaticAccessor.Configuration.OriginalAudioVolume,
                           Properties.Resources.N_OriginalAudio);
                     }
                  }

                  if (StaticAccessor.Player != null)
                     StaticAccessor.Player.IsPlayingOriginal = switchToOrg;
                  StaticAccessor.AudioSelection.IsPlayingOriginal = switchToOrg;
               }

               if (StaticAccessor.AudioSelection.IsPlayingOriginal)
               {
                  btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleAccompaniment;
                  (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, accImageSource);
               }
               else
               {
                  btnSwitchAudio.ButtonTitle = Properties.Resources.N_ButtonTitleOriginal;
                  (btnSwitchAudio.ButtonContent as Image).SetValue(Image.SourceProperty, orgImageSource);
               }
            }

            if (!audioSelectionMatch)
            {
               msg = string.Empty;

               if (_playListManager.CurrentItem.SelectedAudioTrack != null)
                  msg += string.Format("{0}{1}", Properties.Resources.N_AudioTrack, _playListManager.CurrentItem.SelectedAudioTrack.Value);

               if (_playListManager.CurrentItem.SelectedAudioChannel != null)
                  msg += string.Format(" {0}", _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left ?
                     Properties.Resources.N_LeftAudioChannel : Properties.Resources.N_RightAudioChannel);

               if (_playListManager.CurrentItem.VoiceRemoval)
                  msg += Properties.Resources.N_VoiceRemoval;
            }

            StaticAccessor.ShowMessageInPlayer(msg);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void SoundEffectButton_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               AirRemoteClientWrapper.ApplySoundEffectAsync((sender is Button) ? (sender as Button).Tag.ToString() : sender.ToString());
            }
            else
            {
               string fileName = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                  System.IO.Path.Combine("soundeffects", string.Format(@"{0}.mp3", (sender is Button) ? (sender as Button).Tag.ToString() : sender.ToString())));

               if (File.Exists(fileName))
               {
                  Thread t = new Thread(() => _PlaySoundEffect(fileName));
                  t.Start();
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private void _PlaySoundEffect(string fileName)
      {
         MediaPlayer player = new MediaPlayer();
         player.Open(new Uri(fileName));
         player.Volume = Convert.ToDouble(StaticAccessor.Configuration.SoundEffectVolume) / 100;
         player.Play();
         try
         {
            System.Threading.Thread.Sleep(500);
            Console.WriteLine(Convert.ToInt32(player.NaturalDuration.TimeSpan.TotalMilliseconds).ToString());
            System.Threading.Thread.Sleep(Convert.ToInt32(player.NaturalDuration.TimeSpan.TotalMilliseconds));
         }
         catch { }
      }

      private void btnEq_Click(object sender, RoutedEventArgs e)
      {
         cwAdjustAudioFilter.Show();
      }
      #endregion

      #region database events
      void OkeDBAccessor_DatabaseRebuilt(object sender, EventArgs e)
      {
         Execute.OnUIThread(() =>
            {
               StaticAccessor.OkeDBAccessor.ClearAllCache();

               //reload those type lists
               Search.Instance.RefreshOptions();

               try
               {
                  StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.First((o) => o.ID == StaticAccessor.Configuration.DefaultOkerID);
               }
               catch
               {
                  try
                  {
                     StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.Database.Oker.First((o) => o.Active);
                  }
                  catch
                  {
                     //no active oker, create a guest
                     Oker guest = new Oker()
                     {
                        Name = "$Guest",
                        Active = true,
                        DateCreated = DateTime.Now
                     };
                     StaticAccessor.OkeDBAccessor.Database.Oker.InsertOnSubmit(guest);
                     StaticAccessor.SubmitMyDBChanges();

                     StaticAccessor.OkeDBAccessor.CurrentOker = guest;
                  }
                  StaticAccessor.Configuration.DefaultOkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID;
                  StaticAccessor.Configuration.Save();
               }

               //refresh all searches
               //force to load list
               UpdateKTVSearchResults();
               UpdateSingerSearchResults();
               UpdateMediaClipSearchResults();
               UpdateMyPerformanceSearchResults();

               //refresh play list items' reference
               StaticAccessor.PlayListManager.ReloadDatabaseObjects();
            });
      }
      #endregion

      #region key up, mouseleave
      void FocusSearchFilterBox()
      {
         FocusManager.SetFocusedElement(this, searchOptionPanel.txtFilter);
         bool success = searchOptionPanel.txtFilter.Focus();

         Key key = Key.Enter;                    // Key to send
         var target = Keyboard.FocusedElement;    // Target element
         RoutedEvent routedEvent = Keyboard.KeyDownEvent; // Event to send

         target.RaiseEvent(
             new KeyEventArgs(
                 Keyboard.PrimaryDevice,
                 PresentationSource.FromVisual(searchOptionPanel.txtFilter),
                 0,
                 key) { RoutedEvent = routedEvent }
         );
      }

      int _keyLock = 0;
      void KTVRoom_KeyUp(object sender, KeyEventArgs e)
      {
         if (e.Device != null && !(e.Device.Target is TextBox) && e.Key == Key.Escape)
         {
            searchOptionPanel.txtFilter.Text = string.Empty;
            FocusSearchFilterBox();
            return;
         }

         if (e.Device != null && e.Device.Target is TextBox &&
            e.Key != Key.PageDown && e.Key != Key.PageUp)
            return;

         if (e.Device != null && e.Device.Target is TextBox &&
            e.Key == Key.Tab)
         {
            switch (Search.Instance.SelectedSearchType.Key)
            {
               case SearchType.KTVQuickSearch:
                  ktvSearchControl.lvResultFound.Focus();
                  break;
               case SearchType.KTVNameSearch:
                  ktvNameSearchControl.lvResultFound.Focus();
                  break;
               case SearchType.Singer:
                  singerSearchControl.singerContainer.Focus();
                  break;
               case SearchType.MyPerformance:
                  myperfSearchControl.lvResultFound.Focus();
                  break;
               case SearchType.MediaClip:
                  mediaClipSearchControl.lbxResultFound.Focus();
                  break;
            }
            e.Handled = true;
            return;
         }

         if ((e.Key == Key.PageDown || e.Key == Key.PageUp) && e.Device != null &&
             e.Device.Target != playListPanel.lvPlayList &&
             (!(e.Device.Target is ListViewItem) || !((e.Device.Target as ListViewItem).DataContext is PlayItem)))
         {
            e.Handled = true;
            ChangePageInSearchResults(e.Key == Key.PageDown);
            return;
         }

         if (e.Key == Key.Enter && e.Device != null &&
            e.Device.Target is ListViewItem)
         {
            ListViewItem lvi = e.Device.Target as ListViewItem;
            if (lvi.DataContext is KTV)
            {
               e.Handled = true;
               if (Search.Instance.SelectedSearchType.Key == SearchType.KTVQuickSearch)
                  ktvSearchControl.TriggerAddMediaToListCommand();
               else
                  ktvNameSearchControl.TriggerAddMediaToListCommand();
               return;
            }
            else if (lvi.DataContext is MediaClip)
            {
               e.Handled = true;
               mediaClipSearchControl.TriggerAddMediaToListCommand();
               return;
            }
            else if (lvi.DataContext is MyPerformance)
            {
               e.Handled = true;
               myperfSearchControl.TriggerAddMediaToListCommand();
               return;
            }
         }

         if (e.Key == Key.Enter && e.Device != null &&
            e.Device.Target is ListBoxItem && (e.Device.Target as ListBoxItem).DataContext is ImageHolder)
         {
            Singer singer = ((e.Device.Target as ListBoxItem).DataContext as ImageHolder).DataContext as Singer;
            if (singer != null)
               singerSearchControl.SelectSinger(singer);
            e.Handled = true;
            return;
         }

         ShortcutAction action;
         if (!Shortcuts.Actions.TryGetValue(e.Key, out action))
            return;

         e.Handled = true;

         try
         {
            if (0 == Interlocked.CompareExchange(ref _keyLock, 1, 0))
            {
               try
               {
                  HandleShortcut(action);
               }
               finally
               {
                  _keyLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void KTVRoom_MouseLeave(object sender, MouseEventArgs e)
      {
         try
         {
            Point mousePosition = Mouse.GetPosition(this);
            if (mousePosition.X > 5 && mousePosition.X < this.ActualWidth - 5 &&
               mousePosition.Y > 5 && mousePosition.Y < this.ActualHeight - 5)
               return;

            if (_mPlayer != null && !_mPlayer.IsDisposed && _mPlayer.PlayerViewState == ViewState.FullScreen)
            {
               //check if main window is in the same screen
               System.Windows.Forms.Screen playerScreen = _mPlayer.GetPlayerScreen();
               System.Windows.Forms.Screen mainScreen = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle);

               if (playerScreen != null && playerScreen.WorkingArea == mainScreen.WorkingArea)
                  _mPlayer.SetTopMost(true);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void ChangePageInSearchResults(bool pageDown)
      {
         switch (Search.Instance.SelectedSearchType.Key)
         {
            case SearchType.KTVQuickSearch:
               if (pageDown)
                  KTVSearchResult.Instance.ShowRecordStart += KTVSearchResult.Instance.MaxResultInPageCount;
               else
                  KTVSearchResult.Instance.ShowRecordStart -= KTVSearchResult.Instance.MaxResultInPageCount;
               break;
            case SearchType.KTVNameSearch:
               if (pageDown)
                  KTVNameSearchResult.Instance.ShowRecordStart += KTVNameSearchResult.Instance.MaxResultInPageCount;
               else
                  KTVNameSearchResult.Instance.ShowRecordStart -= KTVNameSearchResult.Instance.MaxResultInPageCount;
               break;
            case SearchType.Singer:
               if (pageDown)
                  SingerSearchResult.Instance.ShowRecordStart += SingerSearchResult.Instance.MaxResultInPageCount;
               else
                  SingerSearchResult.Instance.ShowRecordStart -= SingerSearchResult.Instance.MaxResultInPageCount;
               break;
            case SearchType.MyPerformance:
               if (pageDown)
                  MyPerformanceSearchResult.Instance.ShowRecordStart += MyPerformanceSearchResult.Instance.MaxResultInPageCount;
               else
                  MyPerformanceSearchResult.Instance.ShowRecordStart -= MyPerformanceSearchResult.Instance.MaxResultInPageCount;
               break;
            case SearchType.MediaClip:
               if (pageDown)
                  MediaClipSearchResult.Instance.ShowRecordStart += MediaClipSearchResult.Instance.MaxResultInPageCount;
               else
                  MediaClipSearchResult.Instance.ShowRecordStart -= MediaClipSearchResult.Instance.MaxResultInPageCount;
               break;
         }
      }

      void KTVRoom_PreviewKeyDown(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.LeftAlt || e.Key == Key.RightAlt)
         {
            e.Handled = true;
            return;
         }         
      }

      void KTVRoom_PreviewMouseDown(object sender, MouseEventArgs e)
      {
         if (StaticAccessor.Configuration.EnableTouchscreenKeyboard &&
            virtualKeyBoardPanel.Visibility == System.Windows.Visibility.Visible)
         {
            Point pt = e.GetPosition(virtualKeyBoardPanel);
            Point pt2 = e.GetPosition(searchOptionPanel.txtFilter);
            if ((pt.X < 0 || pt.X > virtualKeyBoardPanel.ActualWidth || pt.Y < 0 || pt.Y > virtualKeyBoardPanel.ActualHeight) &&
               (pt2.X < 0 || pt2.X > searchOptionPanel.txtFilter.ActualWidth || pt2.Y < 0 || pt2.Y > searchOptionPanel.txtFilter.ActualHeight))
               virtualKeyBoardPanel.Visibility = System.Windows.Visibility.Hidden;
         }
      }
      #endregion 

      #region show/hide playlist
      private bool _showHideRunning = false;
      private bool _showHidePaused = false;
      void _sbShowHide_Completed(object sender, EventArgs e)
      {
         Debug.WriteLine("_showHideRunning = false");
         _showHideRunning = false;
         _showHidePaused = false;
      }

      private void labelPlayList_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         if (labelPlayList.Visibility == System.Windows.Visibility.Visible)
         {
            colPlayList.Width = GridLength.Auto;
            colPlayList.MinWidth = 0;
         }
         else
         {
            colPlayList.MinWidth = 160;
            gridPlayList.MinWidth = 160;
         }
      }

      private void gridPlayList_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         if (StaticAccessor.Configuration.IsPlayListVisible &&
            (bool)e.NewValue)
         {
            colPlayList.MinWidth = 160;
         }
      }

      private void btnShowPlayList_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.IsPlayListVisible = true;
         StaticAccessor.Configuration.Save();

         _sbShow.Begin();
      }

      private void labelPlayList_MouseEnter(object sender, MouseEventArgs e)
      {
         if (StaticAccessor.Configuration.ClickOpenPopupMenu)
            return;

         //Storyboard sb = this.Resources["Show"] as Storyboard;
         _sbShow.Begin();
      }
      
      private void labelPlayList_MouseDown(object sender, MouseButtonEventArgs e)
      {
         if (!StaticAccessor.Configuration.ClickOpenPopupMenu)
            return;

         _sbShow.Begin();
      }

      private void labelPlayList_MouseLeave(object sender, MouseEventArgs e)
      {
         if (gridPlayList.IsMouseOver)
            return;

         Point p = e.GetPosition(labelPlayList);
         if (p.X > 0 && p.X < labelPlayList.ActualWidth + 2 &&
            p.Y > 0 && p.Y < labelPlayList.ActualHeight)
            return;

         if (labelPlayList.Visibility == System.Windows.Visibility.Visible)
         {
            //Storyboard sb = this.Resources["Hide"] as Storyboard;
            _sbHide.Begin();
         }
      }

      public void ShowHidePlayList()
      {
         if (StaticAccessor.Configuration.IsPlayListHidden)
         {
            //Storyboard sb = this.Resources["ShowHide"] as Storyboard;
            _sbShowHide.Begin();
            _showHideRunning = true;
         }
      }

      public void ShowPlayList()
      {
         if (StaticAccessor.Configuration.IsPlayListHidden)
         {
            _sbShow.Begin();
         }
      }

      private void gridPlayList_MouseLeave(object sender, MouseEventArgs e)
      {
         if (StaticAccessor.Configuration.IsPlayListVisible)
            return;

         Point p = e.GetPosition(gridPlayList);
         if (p.X > -2 && p.X < gridPlayList.ActualWidth &&
            p.Y > -2 && p.Y < gridPlayList.ActualHeight)
            return;

         if (_showHidePaused)
            _sbShowHide.Stop();

         //Storyboard sb = this.Resources["Hide"] as Storyboard;
         _sbHide.Begin();
      }

      private void gridPlayList_MouseMove(object sender, MouseEventArgs e)
      {
         if (StaticAccessor.Configuration.IsPlayListVisible)
            return;

         if (_showHideRunning)
         {
            _sbShowHide.Pause();
            _showHideRunning = false;
            _showHidePaused = true;
         }
      }

      void playListPanel_PlayListVisibilityChanged(object sender, EventArgs e)
      {
         if (StaticAccessor.Configuration.IsPlayListHidden)
            _sbHide.Begin();
      }

      #endregion

      private void ApplicationButtonCommandList_MouseUp(object sender, MouseButtonEventArgs e)
      {
         applicationButton.IsMouseOverMe = false;
      }
      
      void Instance_SearchTypeChanged(object sender, SearchTypeChangedEventArgs e)
      {
         Stopwatch watch = new Stopwatch();
         watch.Start();
         UIElement previousSearchControl = null;
         UIElement currentSearchControl = null;
         try
         {
            Storyboard sbShow = this.Resources["ShowSearchControl"] as Storyboard;
            Storyboard sbHide = this.Resources["HideSearchControl"] as Storyboard;
            switch (e.CurrentSearchType)
            {
               case SearchType.KTVQuickSearch:
                  currentSearchControl = ktvSearchControl;
                  sbShow.SetValue(Storyboard.TargetProperty, ktvSearchControl);
                  break;
               case SearchType.KTVNameSearch:
                  currentSearchControl = ktvNameSearchControl;
                  sbShow.SetValue(Storyboard.TargetProperty, ktvNameSearchControl);
                  break;
               case SearchType.Singer:
                  currentSearchControl = singerSearchControl;
                  sbShow.SetValue(Storyboard.TargetProperty, singerSearchControl);
                  break;
               case SearchType.MediaClip:
                  currentSearchControl = mediaClipSearchControl;
                  sbShow.SetValue(Storyboard.TargetProperty, mediaClipSearchControl);
                  break;
               case SearchType.MyPerformance:
                  currentSearchControl = myperfSearchControl;
                  sbShow.SetValue(Storyboard.TargetProperty, myperfSearchControl);
                  break;
            }

            switch (e.PreviousSearchType)
            {
               case SearchType.KTVQuickSearch:
                  previousSearchControl = ktvSearchControl;
                  sbHide.SetValue(Storyboard.TargetProperty, ktvSearchControl);
                  break;
               case SearchType.KTVNameSearch:
                  previousSearchControl = ktvNameSearchControl;
                  sbHide.SetValue(Storyboard.TargetProperty, ktvNameSearchControl);
                  break;
               case SearchType.Singer:
                  previousSearchControl = singerSearchControl;
                  sbHide.SetValue(Storyboard.TargetProperty, singerSearchControl);
                  break;
               case SearchType.MediaClip:
                  previousSearchControl = mediaClipSearchControl;
                  sbHide.SetValue(Storyboard.TargetProperty, mediaClipSearchControl);
                  break;
               case SearchType.MyPerformance:
                  previousSearchControl = myperfSearchControl;
                  sbHide.SetValue(Storyboard.TargetProperty, myperfSearchControl);
                  break;
            }

            sbShow.Begin();
            sbHide.Begin();

            //(sbShow.GetValue(Storyboard.TargetNameProperty) as FrameworkElement).Visibility = System.Windows.Visibility.Visible;
            //(sbHide.GetValue(Storyboard.TargetNameProperty) as FrameworkElement).Visibility = System.Windows.Visibility.Hidden;

            searchOptionPanel.UpdateBinding();

            watch.Stop();
            Console.WriteLine(watch.ElapsedMilliseconds);
         }
         catch (Exception ex)
         {
            if (previousSearchControl != null)
               previousSearchControl.Visibility = System.Windows.Visibility.Collapsed;
            if (currentSearchControl != null)
               currentSearchControl.Visibility = System.Windows.Visibility.Visible;

            ExceptionHandler.HandleException(ex);
         }
      }

      void sbShow_Completed(object sender, EventArgs e)
      {
         //force to reload search results
         Search.Instance.NotifyOfPropertyChange("FilterString");
      }

      #region Post PlayerMessage

      private void btnPostPlayerMessage_Click(object sender, RoutedEventArgs e)
      {

         if (!string.IsNullOrEmpty(txtPlayerMessage.Text))
         {
            if (StaticAccessor.Configuration.IsAirRemoteClient)
            {
               AirRemoteClientWrapper.ShowMessage(txtPlayerMessage.Text);
            }
            else if (StaticAccessor.Player != null)
            {
               StaticAccessor.Player.ShowMessage(txtPlayerMessage.Text, true, false);
               txtPlayerMessage.Text = string.Empty;
            }
         }
         cwPlayerMessage.Close();
      }

      private void btnCancelPlayerMessage_Click(object sender, RoutedEventArgs e)
      {
         txtPlayerMessage.Text = string.Empty;
         cwPlayerMessage.Close();
      }

      private void btnPlayerMessage_Click(object sender, RoutedEventArgs e)
      {
         cwPlayerMessage.Show();
      }

      HandwritingRecognizer _recognizer;
      private void AddHandWritingButtonInPlayerMessageWindow()
      {
         if (StaticAccessor.HandwritingSupported)
         {
            MacLabel handwriting = new MacLabel();
            handwriting.Visibility = System.Windows.Visibility.Visible;
            handwriting.Width = 48;
            handwriting.SetValue(MacLabel.LabelBackgroundProperty, new SolidColorBrush(Color.FromArgb(0x0f, 0xff, 0xff, 0xff)));
            //handwriting.SetValue(MacLabel.LabelBackgroundProperty, new SolidColorBrush(Color.FromArgb(0xFF, 0xB0, 0xC4, 0xDE)));
            //handwriting.BackgroundLayer.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(0xFF, 0xB0, 0xC4, 0xDE)));
            Image image = new Image();
            ImageSourceConverter imgs = new ImageSourceConverter();
            image.SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/pen2.png"));
            handwriting.SetValue(MacLabel.LabelContentProperty, image);
            _recognizer = new HandwritingRecognizer();
            _recognizer.Opacity = 0.95;
            handwriting.SetValue(MacLabel.PopupContentProperty, _recognizer);
            pnlPlayerMessageButton.Children.Add(handwriting);
            handwriting.SetValue(Grid.ColumnProperty, 1);

            _recognizer = handwriting.PopupContent as HandwritingRecognizer;

            _recognizer.RaiseInkEvent += new EventHandler<HandwritingRecognizer.InkEventArgs>(recognizer_RaiseInkEvent);
            _recognizer.RaiseClearEvent += new EventHandler(_recognizer_RaiseClearEvent);
            _recognizer.RaiseDeleteEvent += new EventHandler(_recognizer_RaiseDeleteEvent);
         }
      }

      void recognizer_RaiseInkEvent(object sender, HandwritingRecognizer.InkEventArgs e)
      {
         txtPlayerMessage.Text += e.Message;
      }

      void _recognizer_RaiseDeleteEvent(object sender, EventArgs e)
      {
         if (txtPlayerMessage.Text.Length > 0)
            txtPlayerMessage.Text = txtPlayerMessage.Text.Substring(0, txtPlayerMessage.Text.Length - 1);
      }

      void _recognizer_RaiseClearEvent(object sender, EventArgs e)
      {
         if (txtPlayerMessage.Text.Length > 0)
            txtPlayerMessage.Text = string.Empty;
      }

      //private void BindVirtualKeyboard4PlayerMessage()
      //{
      //   CommandBinding bChar = new CommandBinding(VirtualKeyboardControl.CharButtonPressedCommand, OnCharButtonPressed);
      //   CommandBinding bEnter = new CommandBinding(VirtualKeyboardControl.EnterButtonPressedCommand, OnEnterButtonPressed);
      //   CommandBinding bClear = new CommandBinding(VirtualKeyboardControl.ClearButtonPressedCommand, OnClearButtonPressed);
      //   CommandBinding bDelete = new CommandBinding(VirtualKeyboardControl.DeleteButtonPressedCommand, OnDeleteButtonPressed);
      //   CommandBinding bSpace = new CommandBinding(VirtualKeyboardControl.SpaceButtonPressedCommand, OnSpaceButtonPressed);
         
      //   CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bChar);
      //   CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bEnter);
      //   CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bClear);
      //   CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bDelete);
      //   CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bSpace);
      //}

      //private void OnCharButtonPressed(object s, ExecutedRoutedEventArgs e)
      //{
      //   txtPlayerMessage.Text = string.Format("{0}{1}", txtPlayerMessage.Text, (e.Source as Button).Content.ToString());
      //}

      //private void OnEnterButtonPressed(object s, ExecutedRoutedEventArgs e)
      //{
      //   vkeyboard.IsMouseOverMe = false;
      //}

      //private void OnClearButtonPressed(object s, ExecutedRoutedEventArgs e)
      //{
      //   txtPlayerMessage.Text = string.Empty;
      //}

      //private void OnDeleteButtonPressed(object s, ExecutedRoutedEventArgs e)
      //{
      //   if (string.IsNullOrEmpty(txtPlayerMessage.Text))
      //      return;

      //   int length = txtPlayerMessage.Text.Length;
      //   txtPlayerMessage.Text = txtPlayerMessage.Text.Substring(0, length - 1);
      //}

      //private void OnSpaceButtonPressed(object s, ExecutedRoutedEventArgs e)
      //{
      //   txtPlayerMessage.Text = string.Format("{0}{1}", txtPlayerMessage.Text, " ");
      //}
      #endregion

      void Configuration_PropertyChanged(object sender, PropertyChangedEventArgs e)
      {
         Execute.OnUIThread(() =>
         {
            switch (e.PropertyName)
            {
               case "ControlButtonTextSize":
               case "ShowControlButtonText":
               case "BottomSliderHeight":
               case "ControlBarExtraHeight":
                  double textHeight = StaticAccessor.Configuration.ShowControlButtonText ? StaticAccessor.Configuration.ControlButtonTextSize + 10 : 0;
                  gridControlBarPlaceHolder.Height = StaticAccessor.Configuration.BottomSliderHeight + 8 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight + StaticAccessor.Configuration.ControlBarExtraHeight;
                  //gridControlBar.MinHeight = 2 * StaticAccessor.Configuration.BottomSliderHeight + 10 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight;
                  gridControlBar.MinHeight = StaticAccessor.Configuration.BottomSliderHeight + 10 + StaticAccessor.Configuration.ControlButtonExpandedSize + textHeight;
                  double bottomMargin = StaticAccessor.Configuration.BottomSliderHeight + 5;
                  pnlButtons.Margin = new Thickness(0, 0, 0, bottomMargin);
                  break;               
            }
         });
      }

      void mniLanguage_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            //hide popup
            if (StaticAccessor.Configuration.ClickOpenPopupMenu)
            {
               languageSelection.popup1.IsOpen = false;
            }
            else
            {
               languageSelection.IsMouseOverMe = false;
            }

            MenuItem item = sender as MenuItem;
            CultureInfoMap map = item.Tag as CultureInfoMap;

            CultureInfo selectedCulture = map.Culture;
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
               StaticAccessor.KTVRoom.SetUILanguage(selectedCulture);
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      int _switchAudioClickCount = 0;
      DateTime _switchAudioLastClick = DateTime.MinValue;
      /// <summary>
      /// 
      /// </summary>
      /// <param name="alreadyCorrect">if the config is already correct</param>
      /// <returns>if the check action is successfully</returns>
      bool TryValidateMediaFile(out bool alreadyCorrect)
      {
         alreadyCorrect = true;

         if (DateTime.Now - _switchAudioLastClick < TimeSpan.FromSeconds(2))
         {
            _switchAudioClickCount++;
         }
         else
         {
            _switchAudioClickCount = 1;
         }
         _switchAudioLastClick = DateTime.Now;

         if (_switchAudioClickCount != 3)
            return false;

         PlayItem item = StaticAccessor.PlayListManager.CurrentItem;

         if (item == null || item.KTV == null || item.MyPerformance != null)
            return false;

         KTV ktv = item.KTV;
         MediaInfo info = new MediaInfo();
         info.Path = ktv.Path;
         if (!ZMPlayer.MediaFileHelper.GetVideoInfo(ref info))
            return false;

         if (info.AudioTracks.Count <= 1)
         {
            if (!(ktv.AidAcc < 0 && ktv.AidOrg < 0))
               alreadyCorrect = false;
         }
         else
         {
            if (!(ktv.AidAcc >= 0 && ktv.AidOrg >= 0))
               alreadyCorrect = false;
         }

         if (!alreadyCorrect)
         {
            //from Hua Zhong
            //21：Ftracksnum=2 fmtvorvcd=0 
            // track1 = 原唱， track2 = 伴唱

            //12：Ftracksnum=2 fmtvorvcd=1
            // track1 = 伴唱， track2 = 原唱

            //21：Ftracksnum=1 fmtvorvcd=0
            //左=伴唱，右=原唱

            //12：Ftracksnum=1 fmtvorvcd=1
            //左=原唱，右=伴唱

            item.SelectedAudioChannel = null;
            item.SelectedAudioTrack = null;
            if (info.AudioTracks.Count <= 1)
            {
               if (ktv.AidOrg < ktv.AidAcc)
               {
                  ktv.AidOrg = (int)ZMPlayer.AudioChannel.Right;
                  ktv.AidAcc = (int)ZMPlayer.AudioChannel.Left;
               }
               else
               {
                  ktv.AidOrg = (int)ZMPlayer.AudioChannel.Left;
                  ktv.AidAcc = (int)ZMPlayer.AudioChannel.Right;
               }
               item.SelectedAudioChannel = (ZMPlayer.AudioChannel)ktv.AidAcc.Value;
            }
            else
            {
               if (ktv.AidOrg < ktv.AidAcc) //right: -2, left: -1
               {
                  ktv.AidOrg = info.AudioTracks[0];
                  ktv.AidAcc = info.AudioTracks[1];
               }
               else
               {
                  ktv.AidOrg = info.AudioTracks[1];
                  ktv.AidAcc = info.AudioTracks[0];
               }

               item.SelectedAudioTrack = ktv.AidAcc.Value;
            }

            StaticAccessor.SubmitMyDBChanges();
         }
         else
         {
            var temp = ktv.AidAcc;
            ktv.AidAcc = ktv.AidOrg;
            ktv.AidOrg = temp;

            StaticAccessor.SubmitMyDBChanges();
         }
         
         return true;
      }
   }
}
