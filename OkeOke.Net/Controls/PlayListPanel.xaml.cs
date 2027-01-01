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
using OkeOke.SDK;
using OkeOke.ZMPlayer;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Diagnostics;
using Microsoft.Windows.Controls.Ribbon;
using System.IO;
using System.Media;
using System.ComponentModel;
using System.Threading;
using OkeOke.Net.Utilities;
using System.Windows.Media.Animation;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for PlayListPanel.xaml
   /// </summary>
   public partial class PlayListPanel : UserControl
   {
      public event EventHandler PlayListVisibilityChanged;

      public PlayListManager PlayListManager
      {
         get { return _playListManager; }
         set
         {
            _playListManager = value;

            BindPlayList();

            //binding = new Binding();
            //binding.Converter = OkeOke.Net.Converters.ConvertersHolder.PlayItemIndexConverter;
            //binding.ConverterParameter = PlayListManager;
            //gvcIndex.DisplayMemberBinding = binding;

            if (!_playListChangedSignedUp)
            {
               _playListManager.PlayListChanged += new EventHandler<PlayListChangedEventArgs>(_playListManager_PlayListChanged);
               _playListChangedSignedUp = true;
            }
         }
      }private PlayListManager _playListManager;

      private bool _playListChangedSignedUp = false;

      private DropHelper _dropHelper;

      public WinFormMPlayer Player
      {
         get { return _player; }
         set
         {
            _player = value;
            _player.OnPlayerStarted += new EventHandler(_player_OnPlayerStarted);
            _player.OnPlayerStopped += new EventHandler(_player_OnPlayerStopped);
            if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null)
            {
               _player.AudioFilters.Enable51Audio = StaticAccessor.Configuration.SelectedAudioFilterSetting.Enable51Audio;
               _player.AudioFilters.Equalizer = StaticAccessor.Configuration.SelectedAudioFilterSetting.GetEqualizerSetting();
               _player.AudioFilters.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;
            }
         }
      }private WinFormMPlayer _player;

      private DragHelper _listviewDragHelper;

      public PlayListPanel()
      {
         InitializeComponent();

         this.AllowDrop = true;
         _dropHelper = new DropHelper(lvPlayList);

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         CreateContextMenu();

         //force to refresh button state
         lvPlayList_SelectionChanged(this, null);

         lvPlayList.AddHandler(MouseWheelEvent, new RoutedEventHandler(MyMouseWheelH), true);

         this.KeyDown += new KeyEventHandler(PlayListPanel_KeyDown);

         ListViewDragDropDataProvider callback = new ListViewDragDropDataProvider(lvPlayList);
         _listviewDragHelper = new DragHelper(lvPlayList, callback, gridList);

         lvPlayList.PreviewMouseDown += new MouseButtonEventHandler(listView_PreviewMouseDown);
         lvPlayList.PreviewMouseUp += new MouseButtonEventHandler(listView_PreviewMouseUp);
      }

      void PlayListPanel_KeyDown(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Delete)
         {
            OnDeletePlayItem(this, null);
            e.Handled = true;
         }
      }

      public void BindPlayList()
      {
         Dispatcher.BeginInvoke(new Action(() =>
         {
            //TODO: find a better solution
            lvPlayList.ItemsSource = null;

            Binding binding = new Binding();
            binding.Source = PlayListManager.Page;
            binding.Path = new PropertyPath("Items");
            binding.Mode = BindingMode.OneWay;
            lvPlayList.SetBinding(ListView.ItemsSourceProperty, binding);

            pnlBrowser.DataContext = PlayListManager.Page;
         }));
      }

      //void AdjustVolume_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      //{
      //   volumeControl.Value = Player.Volume;
      //   volumeControlSoundEffect.Value = StaticAccessor.Configuration.SoundEffectVolume;
      //   AdjustVolume.ContextMenu.PlacementTarget = AdjustVolume;
      //   AdjustVolume.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
      //   ContextMenuService.SetPlacement(AdjustVolume, System.Windows.Controls.Primitives.PlacementMode.Bottom);
      //   AdjustVolume.ContextMenu.IsOpen = true;
      //}

      //void AdjustVolume_ContextMenuOpening(object sender, ContextMenuEventArgs e)
      //{
      //   AdjustVolume.ContextMenu.IsOpen = false;           
      //}

      #region List Control
      public void OnSkip(object sender, ExecutedRoutedEventArgs e)
      {
         //no longer skip recording
         //StaticAccessor.Recorder.Cancel();

         //PlayListManager.PlayNext();
         _playListManager.IncrementSkipCount();

         //no longer needed, indix col was removed
         ////force to refresh index
         //PlayListManager = _playListManager;
      }

      public void OnPlay(object sender, ExecutedRoutedEventArgs e)
      {
         StaticAccessor.PausePlayPlayer(false);
      }

      public void OnPause(object sender, ExecutedRoutedEventArgs e)
      {
         StaticAccessor.PausePlayPlayer(true);
      }

      public void OnSwitchAudio(object sender, ExecutedRoutedEventArgs e)
      {
         if (_playListManager.CurrentItem == null)
         {
            LocalLog.WriteMessage("Error, CurrentItem should not be null! SwitchAudio failed.");
            return;
         }

         if (_playListManager.CurrentItem.KTV != null && _playListManager.CurrentItem.MyPerformance == null)
         {
            if (_playListManager.CurrentItem.KTV.AidAcc != null &&
                _playListManager.CurrentItem.KTV.AidOrg != null)
            {
               bool switchToOrg = false;
               if (_playListManager.CurrentItem.KTV.AidAcc.Value >= 0)
               {
                  if (_playListManager.CurrentItem.SelectedAudioTrack != _playListManager.CurrentItem.KTV.AidAcc.Value &&
                     _playListManager.CurrentItem.SelectedAudioTrack != _playListManager.CurrentItem.KTV.AidOrg.Value &&
                     _playListManager.CurrentItem.KTV.AudioTracks != null)
                  {
                     //acc org: 0 and 1, while tracks are 128 129
                     //parse track ids
                     string[] idstrings = _playListManager.CurrentItem.KTV.AudioTracks.Split(',');
                     List<int> ids = new List<int>();
                     foreach (string s in idstrings)
                     {
                        int id;
                        if (int.TryParse(s, out id))
                        {
                           ids.Add(id);
                        }
                     }
                     ids = (from i in ids
                            orderby i
                            select i).ToList();

                     if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                         ((_playListManager.CurrentItem.KTV.AidAcc.Value < _playListManager.CurrentItem.KTV.AidOrg.Value) ==
                         (ids.Contains(_playListManager.CurrentItem.SelectedAudioTrack.Value) &&
                        ids.IndexOf(_playListManager.CurrentItem.SelectedAudioTrack.Value) == 0)))
                     {
                        switchToOrg = true;
                        _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidOrg.Value;
                     }
                     else
                     {
                        switchToOrg = false;
                        _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidAcc.Value;
                     }
                  }
                  else
                  {
                     if (_playListManager.CurrentItem.SelectedAudioTrack != null &&
                         _playListManager.CurrentItem.KTV.AidAcc.Value == _playListManager.CurrentItem.SelectedAudioTrack)
                     {
                        switchToOrg = true;
                        _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidOrg.Value;
                     }
                     else
                     {
                        switchToOrg = false;
                        _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidAcc.Value;
                     }
                  }
                  _playListManager.CurrentItem.SelectedAudioChannel = null;
               }
               else
               {
                  if (_playListManager.CurrentItem.KTV.AidAcc == -3)
                  {
                     if (_playListManager.CurrentItem.VoiceRemoval &&
                        _playListManager.CurrentItem.SelectedAudioChannel == null)
                     {
                        switchToOrg = true;
                        _playListManager.CurrentItem.SelectedAudioChannel = null;
                        _playListManager.CurrentItem.VoiceRemoval = false;
                        if (_playListManager.CurrentItem.KTV.AidOrg >= 0)
                           _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidOrg;
                        else
                           _playListManager.CurrentItem.SelectedAudioTrack = 0;
                     }
                     else
                     {
                        switchToOrg = false;
                        _playListManager.CurrentItem.SelectedAudioChannel = null;
                        _playListManager.CurrentItem.VoiceRemoval = true;
                        if (_playListManager.CurrentItem.KTV.AidOrg >= 0)
                           _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.KTV.AidOrg;
                        else
                           _playListManager.CurrentItem.SelectedAudioTrack = 0;
                     }
                  }
                  else
                  {
                     if (_playListManager.CurrentItem.SelectedAudioChannel != null &&
                         _playListManager.CurrentItem.KTV.AidAcc.Value == (int)_playListManager.CurrentItem.SelectedAudioChannel.Value)
                     {
                        switchToOrg = true;
                        _playListManager.CurrentItem.SelectedAudioChannel = (OkeOke.ZMPlayer.AudioChannel)_playListManager.CurrentItem.KTV.AidOrg.Value;
                     }
                     else
                     {
                        switchToOrg = false;
                        _playListManager.CurrentItem.SelectedAudioChannel = (OkeOke.ZMPlayer.AudioChannel)_playListManager.CurrentItem.KTV.AidAcc.Value;
                     }
                     _playListManager.CurrentItem.SelectedAudioTrack = null;
                  }
               }

               if (!StaticAccessor.Configuration.IsAirRemoteClient)
               {
                  StaticAccessor.AudioSelection.IsPlayingOriginal = switchToOrg;
                  if (StaticAccessor.Configuration.UseStreamPlayServer)
                  {
                     StaticAccessor.PlayListManager.PlayCurrent(StaticAccessor.RemotePlayerPosition, false);
                  }
                  else
                  {
                     Player.SwitchAudio(_playListManager.CurrentItem.SelectedAudioChannel, _playListManager.CurrentItem.SelectedAudioTrack, _playListManager.CurrentItem.VoiceRemoval);
                  }

                  if (switchToOrg)
                     StaticAccessor.ShowMessageInPlayer(Properties.Resources.N_OriginalAudio);
                  else
                  {
                     string msg = Properties.Resources.N_AccompanimentAudio;
                     if (StaticAccessor.Configuration.OriginalAudioVolume >= 1 &&
                        StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke &&
                        !StaticAccessor.Configuration.UseStreamPlayServer)
                     {
                        msg += string.Format("({0:##}%{1})",
                           StaticAccessor.Configuration.OriginalAudioVolume,
                           Properties.Resources.N_OriginalAudio);
                     }
                     StaticAccessor.ShowMessageInPlayer(msg);
                  }
               }
            }
            else
            {
               MessageBox.Show(Properties.Resources.N_AccOrgNotConfigured, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
         }
         else if (_playListManager.CurrentItem.MediaClip != null)
         {
            if (_playListManager.CurrentItem.AudioTracks != null && _playListManager.CurrentItem.AudioTracks.Count > 1)
            {
               _playListManager.CurrentItem.SelectedAudioChannel = null;
               if (_playListManager.CurrentItem.SelectedAudioTrack == null)
               {
                  _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.AudioTracks[1];
               }
               else
               {
                  int current = _playListManager.CurrentItem.AudioTracks.IndexOf(_playListManager.CurrentItem.SelectedAudioTrack.Value);
                  if (current < 0 || current == _playListManager.CurrentItem.AudioTracks.Count - 1)
                  {
                     _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.AudioTracks[0];
                  }
                  else
                  {
                     _playListManager.CurrentItem.SelectedAudioTrack = _playListManager.CurrentItem.AudioTracks[current + 1];
                  }
               }
            }
            else
            {
               _playListManager.CurrentItem.SelectedAudioTrack = null;
               if (_playListManager.CurrentItem.SelectedAudioChannel != null && _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left)
               {
                  _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Right;
               }
               else
               {
                  _playListManager.CurrentItem.SelectedAudioChannel = OkeOke.ZMPlayer.AudioChannel.Left;
               }
            }

            if (!StaticAccessor.Configuration.IsAirRemoteClient)
            {
               if (StaticAccessor.Configuration.UseStreamPlayServer)
               {
                  StaticAccessor.PlayListManager.PlayCurrent(StaticAccessor.RemotePlayerPosition, false);
               }
               else
               {
                  Player.SwitchAudio(_playListManager.CurrentItem.SelectedAudioChannel, _playListManager.CurrentItem.SelectedAudioTrack, _playListManager.CurrentItem.VoiceRemoval);
               }

               string msg = string.Empty;
               if (_playListManager.CurrentItem.SelectedAudioTrack != null)
                  msg += string.Format("{0}{1}", Properties.Resources.N_AudioTrack, _playListManager.CurrentItem.SelectedAudioTrack.Value);

               if (_playListManager.CurrentItem.SelectedAudioChannel != null)
                  msg += string.Format(" {0}", _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left ?
                     Properties.Resources.N_LeftAudioChannel : Properties.Resources.N_RightAudioChannel);

               if (_playListManager.CurrentItem.VoiceRemoval)
                  msg += Properties.Resources.N_VoiceRemoval;

               StaticAccessor.ShowMessageInPlayer(msg);
            }
         }
         else if (_playListManager.CurrentItem.MyPerformance != null)
         {
            if (!StaticAccessor.Configuration.IsAirRemoteClient)
            {
               string msg = null;

               if (StaticAccessor.Configuration.UseStreamPlayServer)
               {
                  StaticAccessor.Player.IsPlayingOriginal = !StaticAccessor.Player.IsPlayingOriginal;
                  StaticAccessor.PlayListManager.PlayCurrent(StaticAccessor.RemotePlayerPosition, false);
               }
               else
               {
                  StaticAccessor.Player.SwitchAudio();
               }

               if (StaticAccessor.Player.IsPlayingOriginal)
               {
                  msg = Properties.Resources.N_OriginalAudio;
               }
               else
               {
                  msg = Properties.Resources.N_MyPerformance;
               }

               StaticAccessor.ShowMessageInPlayer(msg);
            }
         }
      }

      public void IncreaseVolume()
      {
         if (Player.Volume <= 90)
         {
            Player.SetVolume(Player.Volume + 10);
         }
         else
         {
            Player.SetVolume(100);
         }
      }

      public void DecreaseVolume()
      {
         if (Player.Volume >= 10)
         {
            Player.SetVolume(Player.Volume - 10);
         }
         else
         {
            Player.SetVolume(0);
         }
      }

      object unlockImageSource = (new ImageSourceConverter()).ConvertFromString(
                 "pack://application:,,,/OkeOke.net;component/themes/images/unlock.png");
      object lockImageSource = (new ImageSourceConverter()).ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/lock.png");
      public void UpdateLockUnlockButton()
      {
         ImageSourceConverter imgs = new ImageSourceConverter();
         if (_playListManager.IsPlayListLocked)
         {
            (btnLockUnlock.Content as Image).SetValue(Image.SourceProperty, unlockImageSource);
            btnLockUnlock.ToolTip = Properties.Resources.N_UnlockPlayList;
         }
         else
         {
            (btnLockUnlock.Content as Image).SetValue(Image.SourceProperty, lockImageSource);
            btnLockUnlock.ToolTip = Properties.Resources.N_LockPlayList;
         }
      }

      public void OnLockPlayList(object sender, ExecutedRoutedEventArgs e)
      {
         //LockUnlockControl.Command = AppCommands.UnlockPlayList; ;

         _playListManager.IsPlayListLocked = true;

         UpdateLockUnlockButton();

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.LockPlayList, null);
         }

         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
         {
            StaticAccessor.Configuration.DefaultLockPlayListInKaraokeMode = true;
            StaticAccessor.Configuration.Save();
         }
      }

      public void OnUnlockPlayList(object sender, ExecutedRoutedEventArgs e)
      {
         //LockUnlockControl.Command = AppCommands.LockPlayList;           

         _playListManager.IsPlayListLocked = false;

         UpdateLockUnlockButton();

         //btnLockUnlock.c

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.UnlockPlayList, null);
         }

         if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
         {
            StaticAccessor.Configuration.DefaultLockPlayListInKaraokeMode = false;
            StaticAccessor.Configuration.Save();
         }
      }

      public void OnMoveToTop(object sender, ExecutedRoutedEventArgs e)
      {
         PlayItem item;
         if (sender is PlayItem)
            item = sender as PlayItem;
         else
            item = lvPlayList.SelectedItem as PlayItem;

         int index = _playListManager.PlayList.IndexOf(item);
         if (index >= 0)
         {
            int newPosition = _playListManager.MoveToTop(index);
            lvPlayList.SelectedIndex = _playListManager.Page.Items.IndexOf(item);
            //if (newPosition != index)
            //{
            //   lvPlayList.SelectedIndex = newPosition;
            //}
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.PlayItem_MoveToTop, item);
         }
      }

      public void OnMoveUp(object sender, ExecutedRoutedEventArgs e)
      {
         PlayItem item;
         if (sender is PlayItem)
            item = sender as PlayItem;
         else
            item = lvPlayList.SelectedItem as PlayItem;

         int index = _playListManager.PlayList.IndexOf(item);
         if (index >= 0)
         {
            _playListManager.MoveUp(index);
            lvPlayList.SelectedIndex = _playListManager.Page.Items.IndexOf(item);
            //lvPlayList.SelectedIndex = index - 1;
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.PlayItem_MoveUp, item);
         }
      }

      public void OnMoveDown(object sender, ExecutedRoutedEventArgs e)
      {
         PlayItem item;
         if (sender is PlayItem)
            item = sender as PlayItem;
         else
            item = lvPlayList.SelectedItem as PlayItem;

         int index = _playListManager.PlayList.IndexOf(item);
         if (index >= 0 && index < _playListManager.PlayList.Count - 1)
         {
            _playListManager.MoveDown(index);
            lvPlayList.SelectedIndex = _playListManager.Page.Items.IndexOf(item);
            //lvPlayList.SelectedIndex = index + 1;
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.PlayItem_MoveDown, item);
         }
      }

      public void OnDeletePlayItem(object sender, ExecutedRoutedEventArgs e)
      {
         List<PlayItem> selectedItems = new List<PlayItem>();
         if (sender is PlayItem)
            selectedItems.Add(sender as PlayItem);
         else
         {
            foreach (PlayItem item in lvPlayList.SelectedItems)
               selectedItems.Add(item);
         }
         foreach (PlayItem item in selectedItems)
         {
            int index = _playListManager.PlayList.IndexOf(item);
            if (index >= 0)
            {
               if (_playListManager.Current == index)
               {
                  if (_playListManager.IsPlayListLocked)
                  {
                     if (_playListManager.PlayList.Count > 1)
                     {
                        _playListManager.PlayNext();
                     }
                     else
                        _playListManager.Current = -1;
                     _playListManager.RemoveAt(index);
                  }
                  OnSkip(this, null);
               }
               else
               {
                  _playListManager.RemoveAt(index);
               }
            }
         }

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            foreach (PlayItem item in selectedItems)
            {
               AirRemoteClientWrapper.PlayListActionAsync(Utilities.ShortcutAction.PlayItem_Remove, item);
            }
         }
      }

      void _player_OnPlayerStopped(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
           {
              StaticAccessor.SaveMyPerformance();

              Debug.WriteLine("_playListManager.PlayNext()");

              if (_playListManager != null)
                 _playListManager.PlayNext();

              //if (StaticAccessor.Configuration.UseAsioDriver)
              //{
              //   AsioHelper.ResetEvent.Set();
              //}
           });
      }

      void _player_OnPlayerStarted(object sender, EventArgs e)
      {
         Execute.OnUIThreadAsync(() =>
            {
               if (StaticAccessor.IsRecorderEnabled &&
                  StaticAccessor.Configuration != null &&
                  PlayListManager != null &&
                  PlayListManager.CurrentItem != null &&
                  PlayListManager.CurrentItem.KTV != null &&
                  PlayListManager.CurrentItem.MyPerformance == null &&
                  PlayListManager.CurrentItem.MediaClip == null)
               {
                  StaticAccessor.RecordingPlayItem = PlayListManager.CurrentItem;

                  string extention = StaticAccessor.Configuration.RecordVideo ? "avi" : "mp3";
                  string validatedSongName = StaticAccessor.RecordingPlayItem.KTV.SongName ?? "recording";
                  if (validatedSongName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                  {
                     foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                        if (validatedSongName.IndexOf(c) >= 0)
                           validatedSongName = validatedSongName.Replace(c, ' ');
                  }

                  string fileName = System.IO.Path.Combine(StaticAccessor.Configuration.RecordedKTVFolderFullPath,
                      string.Format("{0}.{1}", validatedSongName, extention));
                  int i = 0;
                  while (System.IO.File.Exists(fileName) || Directory.Exists(fileName))
                  {
                     i++;
                     fileName = System.IO.Path.Combine(StaticAccessor.Configuration.RecordedKTVFolderFullPath,
                         string.Format("{0} {1}.{2}", validatedSongName, i, extention));
                  }

                  StaticAccessor.RecordingPlayItem = PlayListManager.CurrentItem;

                  try
                  {
                     if (StaticAccessor.Configuration.RecordVideo)
                     {
                        if (!StaticAccessor.VideoRecorder.IsRunning)
                           StaticAccessor.VideoRecorder.StartRecording(fileName);
                     }
                     else
                     {
                        if (!StaticAccessor.Recorder.IsRunning)
                           StaticAccessor.Recorder.Start(fileName);
                     }
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex.Message + ex.StackTrace);
                     string error = ex.Message;
                     if (ex.Message == "2")
                     {
                        error = Properties.Resources.E_NoRecordingDeviceFound;
                     }
                     MessageBox.Show(string.Format(Properties.Resources.P_FailedtoRecord, error), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  }

               }

               //try
               //{
               //   if (StaticAccessor.Configuration.UseAsioDriver)
               //   {

               //      try
               //      {
               //         System.Reflection.Assembly.LoadFile(@"D:\Dev\OkeOke\bin\BlueWave.Interop.Asio.dll");
               //      }
               //      catch { }

               //      Thread thread = new Thread(() =>
               //      {
               //         OkeOke.Net.Utilities.AsioHelper.Initialize();
               //         OkeOke.Net.Utilities.AsioHelper.Start();
               //      });
               //      //thread.SetApartmentState(ApartmentState.STA);
               //      //thread.Priority = ThreadPriority.Highest;
               //      thread.Start();
               //   }
               //}
               //catch (Exception ex)
               //{
               //   ExceptionHandler.HandleException(ex);
               //}
            });
      }

      #endregion

      void _playListManager_PlayListChanged(object sender, PlayListChangedEventArgs e)
      {
         try
         {
            if (!StaticAccessor.Configuration.IsAirRemoteClient &&
               _player != null)
            {
               if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null)
               {
                  _player.AudioFilters.Enable51Audio = StaticAccessor.Configuration.SelectedAudioFilterSetting.Enable51Audio;
                  _player.AudioFilters.Equalizer = StaticAccessor.Configuration.SelectedAudioFilterSetting.GetEqualizerSetting();
                  _player.AudioFilters.PitchOffset = StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset;
               }

               if (e == null)// || e.PlayItem == null)
               {
                  if (_playListManager.CurrentItem == null && !_player.HasExited)
                  {
                     _player.Kill();
                  }
                  return;
               }
            }

            //Dispatcher.BeginInvoke(new Action(() =>
            //{
            //   //resize column
            //   foreach (GridViewColumn column in (lvPlayList.View as GridView).Columns)
            //   {
            //      column.Width = column.ActualWidth;
            //      column.Width = double.NaN;
            //   }
            //}));
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void lvPlayList_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if (lvPlayList.SelectedItems.Count == 0)
         {
            btnMoveDown.IsEnabled = false;
            btnMoveUp.IsEnabled = false;
            btnMoveToTop.IsEnabled = false;
            btnDeleteItem.IsEnabled = false;
         }
         else if (lvPlayList.SelectedItems.Count == 1)
         {
            PlayItem item = lvPlayList.SelectedItems[0] as PlayItem;
            int selectedIndex = _playListManager.PlayList.IndexOf(item);
            btnMoveDown.IsEnabled = _playListManager.Current != selectedIndex && selectedIndex != _playListManager.PlayList.Count - 1;

            btnMoveUp.IsEnabled = _playListManager.Current != selectedIndex &&
                (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke ?
                (_playListManager.IsPlayListLocked ? selectedIndex != 0 : selectedIndex != 1) : true) &&
                selectedIndex != 0;
            btnMoveToTop.IsEnabled = _playListManager.Current != selectedIndex &&
                 selectedIndex != _playListManager.Current + 1;

            btnDeleteItem.IsEnabled = true;//_playListManager.Current != selectedIndex;
         }
         else //multiple
         {
            btnMoveDown.IsEnabled = false;
            btnMoveUp.IsEnabled = false;
            btnMoveToTop.IsEnabled = false;
            btnDeleteItem.IsEnabled = true;
         }

         UpdateContextMenu();
      }

      void UpdateContextMenu()
      {
         if (AdminSetting.Instance.IsCommercialMode)
         {
            lvPlayList.ContextMenu = null;
            return;
         }

         PlayItem selectedItem = lvPlayList.SelectedItem as PlayItem;
         if (selectedItem == null)
         {
            _mniDetail.IsEnabled = false;
            _mniRemove.IsEnabled = false;
            _mniShowSong4Singer.IsEnabled = false;

            _mniDeleteRecord.Visibility = System.Windows.Visibility.Collapsed;
            _mniDeleteRecordAndFile.Visibility = System.Windows.Visibility.Collapsed;
         }
         else
         {
            _mniDetail.IsEnabled = true;
            _mniRemove.IsEnabled = true;

            if (selectedItem.MyPerformance == null && selectedItem.KTV != null)
               _mniShowSong4Singer.IsEnabled = true;
            else
               _mniShowSong4Singer.IsEnabled = false;

            if (selectedItem.MyPerformance == null)
            {
               _mniDeleteRecord.Visibility = System.Windows.Visibility.Visible;
               if (StaticAccessor.Configuration.EnableDeleteMediaFile)
               {
                  _mniDeleteRecordAndFile.Visibility = System.Windows.Visibility.Visible;
               }
               else
               {
                  _mniDeleteRecordAndFile.Visibility = System.Windows.Visibility.Collapsed;
               }
            }
            else
            {
               _mniDeleteRecord.Visibility = System.Windows.Visibility.Collapsed;
               _mniDeleteRecordAndFile.Visibility = System.Windows.Visibility.Collapsed;
            }
         }
      }

      MenuItem _mniRemove;
      MenuItem _mniShowSong4Singer;
      MenuItem _mniDetail;
      MenuItem _mniDeleteRecord;
      MenuItem _mniDeleteRecordAndFile;
      void CreateContextMenu()
      {
         ContextMenu menu = new ContextMenu();
         lvPlayList.ContextMenu = menu;

         MenuItem item = new MenuItem();
         item.Header = Properties.Resources.N_Remove;
         item.Click += new RoutedEventHandler(itemRemove_Click);
         menu.Items.Add(item);
         _mniRemove = item;

         item = new MenuItem();
         item.Header = Properties.Resources.N_ClearAll;
         item.Click += new RoutedEventHandler(itemClearAll_Click);
         menu.Items.Add(item);

         item = new MenuItem();
         item.Header = Properties.Resources.N_ShowAllSongOfTheSinger;
         item.Click += new RoutedEventHandler(itemShowAllSongOfTheSinger_Click);
         menu.Items.Add(item);
         _mniShowSong4Singer = item;

         menu.Items.Add(new Separator());

         _mniDeleteRecord = new MenuItem();
         _mniDeleteRecord.Header = Properties.Resources.N_DeleteDatabaseRecord;
         _mniDeleteRecord.Click += new RoutedEventHandler(DeleteDatabaseRecordMenuItem_Click);
         menu.Items.Add(_mniDeleteRecord);
                  
         _mniDeleteRecordAndFile = new MenuItem();
         _mniDeleteRecordAndFile.Header = Properties.Resources.N_DeleteDatabaseRecordAndFile;
         _mniDeleteRecordAndFile.Click += new RoutedEventHandler(DeleteDatabaseRecordAndFileMenuItem_Click);
         menu.Items.Add(_mniDeleteRecordAndFile);
        
         menu.Items.Add(new Separator());

         item = new MenuItem();
         item.Header = Properties.Resources.N_DetailsEllipsis;
         item.Click += new RoutedEventHandler(itemDetails_Click);
         menu.Items.Add(item);
         _mniDetail = item;
      }

      void itemRemove_Click(object sender, RoutedEventArgs e)
      {
         List<PlayItem> items = new List<PlayItem>();
         bool currentStopped = false;
         foreach (PlayItem item in lvPlayList.SelectedItems)
         {
            if (StaticAccessor.PlayListManager.PlayList.IndexOf(item) == StaticAccessor.PlayListManager.Current)
            {
               currentStopped = true;
               StaticAccessor.PlayListManager.Current = -1;
            }
            items.Add(item);
         }
         items.ForEach(i => StaticAccessor.PlayListManager.PlayList.Remove(i));
         if (currentStopped)
            StaticAccessor.PlayListManager.PlayNext();
      }

      void itemClearAll_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.PlayListManager.Current = -1;
         StaticAccessor.PlayListManager.PlayList.Clear();
      }

      void itemShowAllSongOfTheSinger_Click(object sender, RoutedEventArgs e)
      {
         if (lvPlayList.SelectedItem == null || !(lvPlayList.SelectedItem is PlayItem))
            return;

         KTV ktv = (lvPlayList.SelectedItem as PlayItem).KTV;
         StaticAccessor.KTVRoom.searchOptionPanel.txtFilter.Text = string.Empty;
         Search.Instance.KTVSearchOption.SelectedSinger = ktv.Singer;
      }

      void itemDetails_Click(object sender, RoutedEventArgs e)
      {
         PlayItem item = (lvPlayList.SelectedItem as PlayItem);
         if (item.MyPerformance != null)
         {
            MyPerformanceDetailWindow w1 = new MyPerformanceDetailWindow();
            w1.MyPerformanceDetailsControl.MyPerformance = item.MyPerformance;
            w1.ShowDialog();
         }
         else if (item.KTV != null)
         {
            KTVDetailWindow w1 = new KTVDetailWindow();
            w1.KTVDetailsControl.KTV = item.KTV;
            w1.ShowDialog();
         }
         else
         {
            MediaClipDetailWindow w1 = new MediaClipDetailWindow();
            w1.MediaClipDetailsControl.MediaClip = item.MediaClip;
            w1.ShowDialog();
         }
      }

      void audioControlItem_Click(object sender, RoutedEventArgs e)
      {
         MenuItem item = sender as MenuItem;
         if (item == null)
            return;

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
                        foreach (object o in (item.Parent as MenuItem).Items)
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
                     foreach (object o in (item.Parent as MenuItem).Items)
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
                     foreach (object o in (item.Parent as MenuItem).Items)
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

         Player.SwitchAudio(_playListManager.CurrentItem.SelectedAudioChannel, _playListManager.CurrentItem.SelectedAudioTrack, _playListManager.CurrentItem.VoiceRemoval);

         string msg = string.Empty;
         if (_playListManager.CurrentItem.SelectedAudioTrack != null)
            msg += string.Format("{0}{1}", Properties.Resources.N_AudioTrack, _playListManager.CurrentItem.SelectedAudioTrack.Value);

         if (_playListManager.CurrentItem.SelectedAudioChannel != null)
            msg += string.Format(" {0}", _playListManager.CurrentItem.SelectedAudioChannel.Value == OkeOke.ZMPlayer.AudioChannel.Left ?
               Properties.Resources.N_LeftAudioChannel : Properties.Resources.N_RightAudioChannel);

         if (_playListManager.CurrentItem.VoiceRemoval)
            msg += Properties.Resources.N_VoiceRemoval;

         StaticAccessor.ShowMessageInPlayer(msg);
      }

      public void OnReplay(object sender, ExecutedRoutedEventArgs e)
      {
         if (PlayListManager == null || PlayListManager.PlayList == null || PlayListManager.PlayList.Count == 0 ||
            StaticAccessor.Player == null)
            return;

         if (StaticAccessor.Player.Visible && StaticAccessor.Player.Status == PlayerStatus.Running)
            StaticAccessor.Player.CurrentReplayPosition = 0;
         else
         {
            StaticAccessor.PlayListManager.Current = StaticAccessor.PlayListManager.Current;
         }

         switch (Player.Status)
         {
            case PlayerStatus.Paused:
               //OnPause(this, null);
               _playListManager_PlayListChanged(this,
                  new PlayListChangedEventArgs(PlayListChange.RefreshCurrent, PlayListManager.CurrentItem));
               break;
            case PlayerStatus.Closed:
               _playListManager_PlayListChanged(this,
                  new PlayListChangedEventArgs(PlayListChange.RefreshCurrent, PlayListManager.CurrentItem));
               break;
            case PlayerStatus.Stopped:
               _playListManager_PlayListChanged(this,
                  new PlayListChangedEventArgs(PlayListChange.RefreshCurrent, PlayListManager.CurrentItem));
               break;
         }
      }

      public void LoadPlayList(string fileName)
      {
         try
         {
            int current;
            PlayListManager.LoadPlayList(fileName, out current);

            if (PlayListManager.PlayList.Count > 0 &&
               current >= 0 && current < PlayListManager.PlayList.Count)
            {
               PlayListManager.Current = current;
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format(Properties.Resources.E_LoadPlayListFailed, ex.Message),
                        Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            LocalLog.WriteMessage(ex);

            PlayListManager.PlayListLoadHistory.PlayListLoaded.Remove(System.IO.Path.GetFileNameWithoutExtension(fileName));
            PlayListManager.SavePlayListLoadHistory();
         }
      }

      private void OnAdjustVolume(object sender, ExecutedRoutedEventArgs e)
      {
         ContextMenu menu = new ContextMenu();
         menu.Items.Add(new Slider());

         menu.Visibility = Visibility.Visible;
      }

      private void MyMouseWheelH(object sender, RoutedEventArgs e)
      {
         Decorator border = VisualTreeHelper.GetChild(lvPlayList, 0) as Decorator;//Border is the first child of a Listview
         ScrollViewer scroll = border.Child as ScrollViewer;

         if (scroll.ComputedVerticalScrollBarVisibility != System.Windows.Visibility.Visible)
         {
            MouseWheelEventArgs eargs = (MouseWheelEventArgs)e;
            double x = (double)eargs.Delta;
            double y = scroll.HorizontalOffset;
            scroll.ScrollToHorizontalOffset(y - x);
         }
      }

      private void btnHidePlayList_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.IsPlayListVisible = false;
         StaticAccessor.Configuration.Save();

         if (StaticAccessor.Configuration.UseIntegratedPlayerToPreview)
         {
            StaticAccessor.Configuration.UseIntegratedPlayerToPreview = false;
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.Configuration_EnablePreviewPlayerChanged(this, null);
         }

         if (PlayListVisibilityChanged != null)
            PlayListVisibilityChanged(this, null);
      }

      public void RebindCommands()
      {
         //ICommand cmd = LockUnlockControl.Command;

         //MoveToTopControl.Command = null;
         //MoveUpControl.Command = null;
         //MoveDownControl.Command = null;
         //DeleteItemControl.Command = null;
         //LockUnlockControl.Command = null;

         //MoveToTopControl.Command = AppCommands.MoveToTop;
         //MoveUpControl.Command = AppCommands.MoveUp;
         //MoveDownControl.Command = AppCommands.MoveDown;
         //DeleteItemControl.Command = AppCommands.DeletePlayItem;
         //LockUnlockControl.Command = cmd;
      }

      private void btnMoveToTop_Click(object sender, RoutedEventArgs e)
      {
         OnMoveToTop(sender, null);
      }

      private void btnMoveUp_Click(object sender, RoutedEventArgs e)
      {
         OnMoveUp(sender, null);
      }

      private void btnMoveDown_Click(object sender, RoutedEventArgs e)
      {
         OnMoveDown(sender, null);
      }

      private void btnDeleteItem_Click(object sender, RoutedEventArgs e)
      {
         OnDeletePlayItem(sender, null);
      }

      private void btnLockUnlock_Click(object sender, RoutedEventArgs e)
      {
         if (_playListManager.IsPlayListLocked)
            OnUnlockPlayList(sender, null);
         else
            OnLockPlayList(sender, null);
      }

      private void lvPlayList_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         try
         {
            if (!this.IsLoaded)
               //|| lvResultFound.Items.Count == 0)
               return;

            double rowheight = StaticAccessor.Configuration.FontSize + 15;

            if (lvPlayList.Items != null && lvPlayList.Items.Count > 0)
            {
               try
               {
                  ListViewItem lvi = lvPlayList.ItemContainerGenerator.ContainerFromItem(lvPlayList.Items[0]) as ListViewItem;
                  rowheight = lvi.ActualHeight;
               }
               catch
               {
                  if (StaticAccessor.Configuration != null)
                     rowheight = StaticAccessor.Configuration.FontSize + 15;
               }
            }

            if (rowheight <= 0)
               return;

            int rows = 10;
            try
            {
               double fontsize = 18;
               if (StaticAccessor.Configuration != null)
                  fontsize = StaticAccessor.Configuration.FontSize;
               rows = Convert.ToInt32(Math.Floor((lvPlayList.ActualHeight - (fontsize + 14) - 20) / rowheight));
            }
            catch
            { }

            if (rows > 100)
               rows = 100;

            if (rows <= 0)
               rows = 10;

            if (rows != KTVSearchResult.Instance.MaxResultInPageCount)
            {
               PlayListManager.Page.MaxItemsInPageCount = rows;
            }
         }
         catch (Exception ex)
         {
            //ExceptionHandler.HandleException(ex);
         }
      }

      private void btnPrevious_Click(object sender, RoutedEventArgs e)
      {
         int currentStart = PlayListManager.Page.ShowItemStart;
         BuildPage(false);

         PlayListManager.Page.ShowItemStart -= PlayListManager.Page.MaxItemsInPageCount;

         if (currentStart != PlayListManager.Page.ShowItemStart)
            MovePage(Direction.Right);
         else
            pnlMask.Children.Clear();
      }

      private void btnNext_Click(object sender, RoutedEventArgs e)
      {
         int currentStart = PlayListManager.Page.ShowItemStart;
         BuildPage(true);
         
         PlayListManager.Page.ShowItemStart += PlayListManager.Page.MaxItemsInPageCount;
         if (currentStart != PlayListManager.Page.ShowItemStart)
            MovePage(Direction.Left);
         else
            pnlMask.Children.Clear();
      }

      #region page animation
      private void BuildPage(bool next)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         FrameworkElement adornElement = lvPlayList;
         //VisualBrush brush = new VisualBrush(adornElement);

         Rectangle r = new Rectangle();
         r.Width = adornElement.ActualWidth;
         r.Height = adornElement.ActualHeight;

         RenderTargetBitmap rtb = OkeOke.Net.Utilities.UIHelper.RenderBitmap(adornElement);
         r.Fill = new ImageBrush(BitmapFrame.Create(rtb));

         pnlMask.Children.Clear();
         pnlMask.Children.Add(r);
         //pnlMask.BeginInit();
         Canvas.SetLeft(r, 0);
         Canvas.SetTop(r, 0);

         //Storyboard sb = new Storyboard();
         //DoubleAnimation da = new DoubleAnimation();
         //da.From = 0;
         //da.To = next ? -r.Width : r.Width;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));

         //sb.Children.Add(da);

         //da = new DoubleAnimation();
         //da.From = 1;
         //da.To = 0.23;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("Opacity"));

         //sb.Children.Add(da);

         //sb.Completed += new EventHandler(sb_Completed);

         //return sb;
      }

      void sb_Completed(object sender, EventArgs e)
      {
         try
         {
            if (StaticAccessor.Configuration.IsPreferPerformance)
               return;

            var rect = Storyboard.GetTarget((((sender as ClockGroup).Timeline as Storyboard).Children[0] as DoubleAnimation)) as Rectangle;
            pnlMask.Children.Remove(rect);
         }
         catch { }
      }

      private void MovePage(Direction direction)
      {
         if (StaticAccessor.Configuration.IsPreferPerformance)
            return;

         if (pnlMask.Children.Count == 0)
            return;

         Rectangle r = pnlMask.Children[0] as Rectangle;
         if (r == null)
            return;

         Storyboard sb = new Storyboard();
         DoubleAnimation da = new DoubleAnimation();
         da.From = 0;
         switch (direction)
         {
            case Direction.Left:
               da.To = -r.Width;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));
               break;
            case Direction.Up:
               da.To = -r.Height;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Top)"));
               break;
            case Direction.Right:
               da.To = r.Width;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Left)"));
               break;
            case Direction.Down:
               da.To = r.Height;
               Storyboard.SetTargetProperty(da, new PropertyPath("(Canvas.Top)"));
               break;

         }
         da.Duration = new Duration(TimeSpan.FromSeconds(1));

         Storyboard.SetTarget(da, r);

         sb.Children.Add(da);

         //da = new DoubleAnimation();
         //da.From = 1;
         //da.To = 0.23;
         //da.Duration = new Duration(TimeSpan.FromSeconds(1));

         //Storyboard.SetTarget(da, r);
         //Storyboard.SetTargetProperty(da, new PropertyPath("Opacity"));

         //sb.Children.Add(da);

         sb.Completed += new EventHandler(sb_Completed);

         sb.Begin();
      }
      #endregion

      #region touch related
      private bool isMouseDown = false;
      private Point mouseDownPoint;

      /// <summary>
      /// Handles Mouse.PreviewMouseDown event
      /// </summary>
      /// <param name="e"></param>
      private void listView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
      {
         isMouseDown = false;

         if (!IsMouseActualOver(e.GetPosition(lvPlayList)))
            return;

         object item = lvPlayList.GetObjectAtPoint<ListViewItem>(e.GetPosition(this));
         if (item == null)
         {
            Point pt = e.GetPosition(lvPlayList);
            if (pt.Y < 30)
               return;
         }

         // Set isMouseDown to true
         isMouseDown = true;

         mouseDownPoint = e.GetPosition(this);
      }

      /// <summary>
      /// Handles Mouse.PreviewMouseUp event
      /// </summary>
      /// <param name="e"></param>
      private void listView_PreviewMouseUp(object sender, MouseButtonEventArgs e)
      {
         if (!isMouseDown)
            return;

         // Set isMouseDown to false
         isMouseDown = false;

         if (!IsMouseActualOver(e.GetPosition(lvPlayList)))
            return;

         Vector delta = mouseDownPoint - e.GetPosition(this);

         Direction? direction = GetPageDirection(delta);

         if (direction != null)
         {
            int currentStart = PlayListManager.Page.ShowItemStart;
            BuildPage(false);
            switch (direction.Value)
            {

               case Direction.Up:
               case Direction.Left:
                  PlayListManager.Page.ShowItemStart += PlayListManager.Page.MaxItemsInPageCount;
                  break;
               case Direction.Down:
               case Direction.Right:
                  PlayListManager.Page.ShowItemStart -= PlayListManager.Page.MaxItemsInPageCount;
                  break;
            }
            if (currentStart != PlayListManager.Page.ShowItemStart)
               MovePage(direction.Value);
            else
               pnlMask.Children.Clear();
         }
      }

      private Direction? GetPageDirection(Vector delta)
      {
         if (Math.Abs(delta.X) < 30 && Math.Abs(delta.Y) < 30)
            return null;

         if (delta.X == 0)
            return delta.Y > 0 ? Direction.Left : Direction.Right;

         double tan = delta.Y / delta.X;

         if (Math.Abs(tan) > 2)
            return delta.Y > 0 ? Direction.Up : Direction.Down;

         if (Math.Abs(tan) < .5)
            return delta.X > 0 ? Direction.Left : Direction.Right;

         return 0;
      }

      /// <summary>
      /// Search for the first visual child of T found
      /// </summary>
      /// <typeparam name="T"></typeparam>
      /// <param name="element"></param>
      /// <returns></returns>
      private T GetVisualChild<T>(DependencyObject element) where T : Visual
      {
         if (element == null) return null;

         T foundElement = element as T;

         if (foundElement != null) return foundElement;

         for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
         {
            DependencyObject childElement = VisualTreeHelper.GetChild(element, i);
            foundElement = GetVisualChild<T>(childElement);
            if (foundElement != null)
               break;
         }

         return foundElement;
      }

      /// <summary>
      /// While mouse button is pressed, the default behavior is mouse capture set.
      /// Need this function to figure out whether mouse is actually over or not
      /// </summary>
      /// <param name="p"></param>
      /// <returns></returns>
      private bool IsMouseActualOver(Point p)
      {
         if (p.X >= 0 && p.X < lvPlayList.ActualWidth && p.Y >= 0 && p.Y < lvPlayList.ActualHeight)
            return true;
         else
            return false;
      }
      #endregion touch related

      private void DeleteDatabaseRecordMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
            return;
         
         try
         {
            int count = 0;
            var items = lvPlayList.SelectedItems.Cast<PlayItem>().ToList();
            foreach (PlayItem item in items)
            {
               if (item.IsPlaying)
                  StaticAccessor.PlayListManager.PlayNext();

               if (item.KTV != null && item.MyPerformance == null)
               {
                  StaticAccessor.OkeDBAccessor.DeleteSelectedKTVs(new KTV[]{item.KTV}.ToList());
                  count += 1;
               }
               else if (item.MediaClip != null && item.MyPerformance == null)
               {
                  StaticAccessor.OkeDBAccessor.DeleteMediaClip(item.MediaClip);
                  count += 1;

                  StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
               }
            }

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordFinished, count);

            MessageBox.Show(message, Properties.Resources.N_Result, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }

      private void DeleteDatabaseRecordAndFileMenuItem_Click(object sender, RoutedEventArgs e)
      {
         if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
            return;

         if (!StaticAccessor.Configuration.SuppressDeleteMediaFileWarning)
         {
            bool dontAskMeAgain;
            var result = MessageBoxEx.Show(Properties.Resources.N_DeleteMediaFileWarning, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, out dontAskMeAgain);
            if (result == MessageBoxResult.No)
               return;

            if (dontAskMeAgain)
            {
               StaticAccessor.Configuration.SuppressDeleteMediaFileWarning = true;
               StaticAccessor.Configuration.Save();
            }
         }
         
         try
         {
            int count = 0;
            int deletedFileCount = 0;
            int totalFileCount = 0;
            List<string> mediaFileTobeDeleted = new List<string>();
            var items = lvPlayList.SelectedItems.Cast<PlayItem>().ToList();
            foreach (PlayItem item in items)
            {
               if (item.IsPlaying)
                  StaticAccessor.PlayListManager.PlayNext();

               if (item.KTV != null && item.MyPerformance == null)
               {
                  StaticAccessor.OkeDBAccessor.DeleteSelectedKTVsAndFiles(new KTV[] { item.KTV }.ToList(), out deletedFileCount);
                  count++;
                  totalFileCount += deletedFileCount;
               }
               else if (item.MediaClip != null)
               {
                  StaticAccessor.OkeDBAccessor.DeleteMediaClip(item.MediaClip, false);

                  StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();

                  mediaFileTobeDeleted.Add(item.MediaClip.Path);

                  count++;
               }
            }

            foreach (string file in mediaFileTobeDeleted)
            {
               if (string.IsNullOrEmpty(file) || !File.Exists(file))
               {
                  LocalLog.Trace(string.Format("File does not exists: {0}", file));
                  continue;
               }

               try
               {
                  File.Delete(file);
                  totalFileCount++;
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }

            string message = string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFinished, count,
               count, totalFileCount);

            if (count != totalFileCount)
            {
               message += "\n" + string.Format(Properties.Resources.P_FailedToDeleteFileCount,
                  count - totalFileCount);
            }

            MessageBox.Show(message, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            MessageBox.Show(string.Format(Properties.Resources.P_DeleteDatabaseRecordAndFileFailed, ex.Message),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
      }
   }
}
