using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.SDK;
using OkeOke.ZMPlayer;
using System.IO;
using System.Management;
using OkeOke.Net.Controls;
using System.Diagnostics;
using System.Windows;
using OkeOke.Net.Utilities;
using System.ComponentModel;
using System.Collections.ObjectModel;
using DirectX.Capture;
using System.Data.Linq;

namespace OkeOke.Net
{
   public class StaticAccessor
   {
      public static readonly Guid AdminPasswordHashCode = new Guid("13E1D563-290A-42AC-8F87-518672EDEF82");

      public static Configuration Configuration { get; set; }

      public static OkeDBAccessor OkeDBAccessor { get; set; }

      public static WinFormMPlayer Player { get; set; }

      public static WinFormMPlayer PreviewPlayer { get; set; }

      public static KTVRoom KTVRoom { get; set; }

      public static Dictionary<Guid, KTV> MyPerformKTVMappingCache = new Dictionary<Guid, KTV>();

      public static MP3Recorder Recorder { get; set; }

      public static CaptureWindow VideoRecorder { get; set; }

      public static PlayItem RecordingPlayItem { get; set; }

      public static bool IsRecorderEnabled { get; set; }

      public static bool IsPlayerMuted { get; set; }

      /// <summary>
      /// this should only be used for remote
      /// </summary>
      public static bool IsRemotePlayerPaused { get; set; }

      public static int InitializedStreamPlayLocalPort { get; set; }

      public static Guid SystemID
      {
         get
         {
            if (_systemID == Guid.Empty)
            {
               try
               {
                  string cpuID = string.Empty;
                  string mbID = string.Empty;
                  string mac = string.Empty;

                  ManagementObjectSearcher searcher = new ManagementObjectSearcher("select ProcessorId from Win32_Processor");
                  foreach (ManagementObject queryObj in searcher.Get())
                  {
                     cpuID = string.Format("{0}", queryObj["ProcessorId"]);
                     break;
                  }

                  searcher = new ManagementObjectSearcher("select PNPDeviceID from Win32_MotherboardDevice");
                  foreach (ManagementObject queryObj in searcher.Get())
                  {
                     mbID = string.Format("{0}", queryObj["PNPDeviceID"]);
                     break;
                  }

                  searcher = new ManagementObjectSearcher("select MACAddress from Win32_NetworkAdapter");
                  foreach (ManagementObject queryObj in searcher.Get())
                  {
                     mac = string.Format("{0}", queryObj["MACAddress"]);
                     if (!string.IsNullOrEmpty(mac))
                        break;
                  }

                  _systemID = new Guid(MediaFileIdentifier.GetMd5Sum(string.Format("{0}{1}{2}", cpuID, mbID, mac).ToLowerInvariant()));

                  LocalLog.WriteMessage(string.Format("System ID: {0}", _systemID));
               }
               catch
               {
                  _systemID = new Guid(MediaFileIdentifier.GetMd5Sum(string.Format("{0}{1}{2}", Environment.MachineName, Environment.UserName, Environment.OSVersion.VersionString)));
                  LocalLog.WriteMessage(string.Format("System ID (from machine name): {0}", _systemID));
               }
            }

            return _systemID;
         }
      } private static Guid _systemID = Guid.Empty;

      public static Guid SystemToken
      {
         get
         {
            if (_systemToken == Guid.Empty)
            {
               _systemToken = new Guid(OkeOke.Common.MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString()));
            }

            return _systemToken;
         }
      }
      private static Guid _systemToken = Guid.Empty;

      public static PlayListManager PlayListManager { get; set; }

      public static bool InternetAccess { get; set; }

      public static string AirRemoteEndPoint
      {
         get
         {
            return string.Format("net.tcp://{0}:{1}/AirRemoteService",
               StaticAccessor.Configuration.AirRemoteHost.Trim(),
               StaticAccessor.Configuration.AirRemotePort);
         }
      }

      public static string StreamPlayEndPoint
      {
         get
         {
            return string.Format("net.tcp://{0}:{1}/StreamPlayService",
               string.Format("{0}", StaticAccessor.Configuration.StreamPlayHost).Trim(),
               StaticAccessor.Configuration.StreamPlayHostPort);
         }
      }

      public static string SmartRemoteEndPoint
      {
         get
         {
            return string.Format("http://{0}:{1}/AirRemoteService",
               StaticAccessor.Configuration.SmartRemoteHost.Trim(),
               StaticAccessor.Configuration.SmartRemotePort);
         }
      }

      public static AudioSelection AudioSelection { get; set; }

      public static Filters Filters { get; set; }

      public static bool RememberAdminPassword { get; set; }

      static StaticAccessor()
      {
         AudioSelection = new AudioSelection() { IsPlayingOriginal = false };

         Filters = new Filters();

         RememberAdminPassword = false;
      }

      public static void SyncMPlayerSetting()
      {
         try
         {
            bool mplayerSettingDiff = false;
            bool mplayerMessageSettingDiff = false;
            if (ZMPlayer.SettingAccessor.Setting.EnableMultiThread != StaticAccessor.Configuration.EnableMultiThread)
            {
               ZMPlayer.SettingAccessor.Setting.EnableMultiThread = StaticAccessor.Configuration.EnableMultiThread;
               mplayerSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.FontBold != StaticAccessor.Configuration.MPlayerFontBold)
            {
               ZMPlayer.SettingAccessor.Setting.FontBold = StaticAccessor.Configuration.MPlayerFontBold;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.FontSize != StaticAccessor.Configuration.MPlayerFontSize)
            {
               ZMPlayer.SettingAccessor.Setting.FontSize = StaticAccessor.Configuration.MPlayerFontSize;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.FontName != StaticAccessor.Configuration.MPlayerFontName)
            {
               ZMPlayer.SettingAccessor.Setting.FontName = StaticAccessor.Configuration.MPlayerFontName;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.FontColor != StaticAccessor.Configuration.MPlayerFontColor)
            {
               ZMPlayer.SettingAccessor.Setting.FontColor = StaticAccessor.Configuration.MPlayerFontColor;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }

            #region LRC
            if (ZMPlayer.SettingAccessor.Setting.LRCBackgroundImage != StaticAccessor.Configuration.LRCBackgroundImage)
            {
               ZMPlayer.SettingAccessor.Setting.LRCBackgroundImage = StaticAccessor.Configuration.LRCBackgroundImage;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.LRCBackgroundOpacity != StaticAccessor.Configuration.LRCBackgroundOpacity)
            {
               ZMPlayer.SettingAccessor.Setting.LRCBackgroundOpacity = StaticAccessor.Configuration.LRCBackgroundOpacity;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.LRCFontSize != StaticAccessor.Configuration.LRCFontSize)
            {
               ZMPlayer.SettingAccessor.Setting.LRCFontSize = StaticAccessor.Configuration.LRCFontSize;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.LRCFontName != StaticAccessor.Configuration.LRCFontName)
            {
               ZMPlayer.SettingAccessor.Setting.LRCFontName = StaticAccessor.Configuration.LRCFontName;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.LRCFontColor != StaticAccessor.Configuration.LRCFontColor)
            {
               ZMPlayer.SettingAccessor.Setting.LRCFontColor = StaticAccessor.Configuration.LRCFontColor;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            #endregion

            if (ZMPlayer.SettingAccessor.Setting.MessageLocation != StaticAccessor.Configuration.MPlayerMessageLocation)
            {
               ZMPlayer.SettingAccessor.Setting.MessageLocation = StaticAccessor.Configuration.MPlayerMessageLocation;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.UseDirectX != StaticAccessor.Configuration.MPlayerUseDirectX)
            {
               ZMPlayer.SettingAccessor.Setting.UseDirectX = StaticAccessor.Configuration.MPlayerUseDirectX;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.DisableAcceleration != StaticAccessor.Configuration.MPlayerDisableAcceleration)
            {
               ZMPlayer.SettingAccessor.Setting.DisableAcceleration = StaticAccessor.Configuration.MPlayerDisableAcceleration;
               mplayerSettingDiff = true;
               mplayerMessageSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.MessageDuration != StaticAccessor.Configuration.MPlayerMessageDuration)
            {
               ZMPlayer.SettingAccessor.Setting.MessageDuration = StaticAccessor.Configuration.MPlayerMessageDuration;
               mplayerSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.ShortMessageDuration != StaticAccessor.Configuration.MPlayerShortMessageDuration)
            {
               ZMPlayer.SettingAccessor.Setting.ShortMessageDuration = StaticAccessor.Configuration.MPlayerShortMessageDuration;
               mplayerSettingDiff = true;
            }
            if (ZMPlayer.SettingAccessor.Setting.PassLongFileNameToMPlayer != StaticAccessor.Configuration.MPlayerPassLongFileNameToMPlayer)
            {
               ZMPlayer.SettingAccessor.Setting.PassLongFileNameToMPlayer = StaticAccessor.Configuration.MPlayerPassLongFileNameToMPlayer;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.DisableLoopFilter != StaticAccessor.Configuration.MPlayerDisableLoopFilter)
            {
               ZMPlayer.SettingAccessor.Setting.DisableLoopFilter = StaticAccessor.Configuration.MPlayerDisableLoopFilter;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.UseCoreAVC4HDVideo != StaticAccessor.Configuration.MPlayerUseCoreAVC4HDVideo)
            {
               ZMPlayer.SettingAccessor.Setting.UseCoreAVC4HDVideo = StaticAccessor.Configuration.MPlayerUseCoreAVC4HDVideo;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.IntegratePlayerInMainUI != StaticAccessor.Configuration.IntegratePlayerInMainUI)
            {
               ZMPlayer.SettingAccessor.Setting.IntegratePlayerInMainUI = StaticAccessor.Configuration.IntegratePlayerInMainUI;
               mplayerSettingDiff = true;
            }

            if (!ZMPlayer.SettingAccessor.Setting.VistaMPlayerArgs.Contains("styles.ass"))
            {
               ZMPlayer.SettingAccessor.Setting.VistaMPlayerArgs += ZMPlayer.SettingAccessor.SubtitleSetting;
               mplayerSettingDiff = true;
            }

            if (!ZMPlayer.SettingAccessor.Setting.WinXPMPlayerArgs.Contains("styles.ass"))
            {
               ZMPlayer.SettingAccessor.Setting.WinXPMPlayerArgs += ZMPlayer.SettingAccessor.SubtitleSetting;
               mplayerSettingDiff = true;
            }

            if (!ZMPlayer.SettingAccessor.Setting.MPlayerArgs.Contains("styles.ass"))
            {
               ZMPlayer.SettingAccessor.Setting.MPlayerArgs += ZMPlayer.SettingAccessor.SubtitleSetting;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.IsPreferPerformance != StaticAccessor.Configuration.IsPreferPerformance)
            {
               ZMPlayer.SettingAccessor.Setting.IsPreferPerformance = StaticAccessor.Configuration.IsPreferPerformance;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.DeinterlaceSetting != StaticAccessor.Configuration.MPlayerDeinterlaceSetting)
            {
               ZMPlayer.SettingAccessor.Setting.DeinterlaceSetting = StaticAccessor.Configuration.MPlayerDeinterlaceSetting;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.UseEmbeddedFonts != StaticAccessor.Configuration.MPlayerUseEmbeddedFonts)
            {
               ZMPlayer.SettingAccessor.Setting.UseEmbeddedFonts = StaticAccessor.Configuration.MPlayerUseEmbeddedFonts;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.EnableSubtitle != StaticAccessor.Configuration.MPlayerEnableSubtitle)
            {
               ZMPlayer.SettingAccessor.Setting.EnableSubtitle = StaticAccessor.Configuration.MPlayerEnableSubtitle;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.DisableOSD != StaticAccessor.Configuration.MPlayerDisableOSD)
            {
               ZMPlayer.SettingAccessor.Setting.DisableOSD = StaticAccessor.Configuration.MPlayerDisableOSD;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.EnableFrameDrop != StaticAccessor.Configuration.MPlayerEnableFrameDrop)
            {
               ZMPlayer.SettingAccessor.Setting.EnableFrameDrop = StaticAccessor.Configuration.MPlayerEnableFrameDrop;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.Volume != StaticAccessor.Configuration.SoundVolume)
            {
               ZMPlayer.SettingAccessor.Setting.Volume = StaticAccessor.Configuration.SoundVolume;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.UseSelectedAudioDevice != StaticAccessor.Configuration.MPlayerUseSelectedAudioDevice)
            {
               ZMPlayer.SettingAccessor.Setting.UseSelectedAudioDevice = StaticAccessor.Configuration.MPlayerUseSelectedAudioDevice;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.SelectedAudioDevice != StaticAccessor.Configuration.MPlayerSelectedAudioDevice)
            {
               ZMPlayer.SettingAccessor.Setting.SelectedAudioDevice = StaticAccessor.Configuration.MPlayerSelectedAudioDevice;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.UseSoftVolume != StaticAccessor.Configuration.MPlayerUseSoftVolume)
            {
               ZMPlayer.SettingAccessor.Setting.UseSoftVolume = StaticAccessor.Configuration.MPlayerUseSoftVolume;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.SoftVolumeMax != StaticAccessor.Configuration.MPlayerSoftVolumeMax)
            {
               ZMPlayer.SettingAccessor.Setting.SoftVolumeMax = StaticAccessor.Configuration.MPlayerSoftVolumeMax;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.AutoNormVolume != StaticAccessor.Configuration.MPlayerAutoNormVolume)
            {
               ZMPlayer.SettingAccessor.Setting.AutoNormVolume = StaticAccessor.Configuration.MPlayerAutoNormVolume;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.AutoHideMouse != StaticAccessor.Configuration.MPlayerAutoHideMouse)
            {
               ZMPlayer.SettingAccessor.Setting.AutoHideMouse = StaticAccessor.Configuration.MPlayerAutoHideMouse;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.AutoAdjustVideoAdapter != StaticAccessor.Configuration.MPlayerAutoAdjustVideoAdapter)
            {
               ZMPlayer.SettingAccessor.Setting.AutoAdjustVideoAdapter = StaticAccessor.Configuration.MPlayerAutoAdjustVideoAdapter;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.UseMPlayer2 != StaticAccessor.Configuration.UseMPlayer2)
            {
               ZMPlayer.SettingAccessor.Setting.UseMPlayer2 = StaticAccessor.Configuration.UseMPlayer2;
               mplayerSettingDiff = true;
            }

            if (ZMPlayer.SettingAccessor.Setting.DisableVolumeFadeIn != StaticAccessor.Configuration.MPlayerDisableVolumeFadeIn)
            {
               ZMPlayer.SettingAccessor.Setting.DisableVolumeFadeIn = StaticAccessor.Configuration.MPlayerDisableVolumeFadeIn;
               mplayerSettingDiff = true;
            }

            if (mplayerSettingDiff)
               ZMPlayer.SettingAccessor.SaveSettings();

            if (mplayerMessageSettingDiff && Player != null)
            {
               Player.UpdateMessageControl();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      public static AdjustAudioFilterControl AdjustAudioFilterControl { get; set; }

      public static void SaveMyPerformance()
      {
         if (StaticAccessor.IsRecorderEnabled && StaticAccessor.RecordingPlayItem != null)
         {
            try
            {
               Debug.WriteLine("MyPerformance.InsertOnSubmit 1");
               if (StaticAccessor.Configuration.RecordVideo)
                  StaticAccessor.VideoRecorder.StopRecording();
               else
                  StaticAccessor.Recorder.Stop();
               Debug.WriteLine("MyPerformance.InsertOnSubmit 2");
               //create my perf
               MyPerformance myPerform = new MyPerformance()
               {
                  ID = Guid.NewGuid(),
                  DateRecorded = DateTime.Now,
                  KTVID = StaticAccessor.RecordingPlayItem.KTV.ID.Value,
                  //TODO: Length 
                  OkerID = StaticAccessor.RecordingPlayItem.Oker.ID,
                  //Path = StaticAccessor.Recorder.FileName,
               };
               if (StaticAccessor.Configuration.RecordVideo && !string.IsNullOrEmpty(StaticAccessor.VideoRecorder.FileName))
               {
                  myPerform.Path = StaticAccessor.VideoRecorder.FileName;
                  myPerform.VideoPath = StaticAccessor.VideoRecorder.FileName;
               }
               else if (!string.IsNullOrEmpty(StaticAccessor.VideoRecorder.FileName))
               {
                  myPerform.Path = StaticAccessor.Recorder.FileName;

                  MP3FileReader.SetFileTags(myPerform.Path,
                     StaticAccessor.RecordingPlayItem.KTV.SongName,
                     StaticAccessor.RecordingPlayItem.Oker.Name);
               }
               else
               {
                  throw new Exception("Recording failed, no file name was specified for recording!");
               }


               Debug.WriteLine("MyPerformance.InsertOnSubmit 3");
               StaticAccessor.OkeDBAccessor.Database.MyPerformance.InsertOnSubmit(myPerform);
               StaticAccessor.SubmitMyDBChanges();
               StaticAccessor.OkeDBAccessor.TriggerMyPerformanceAddedRemovedEvent();
               Debug.WriteLine("MyPerformance.InsertOnSubmit 4");

               if (!StaticAccessor.Configuration.DisableAirRemote &&
                   !StaticAccessor.Configuration.IsAirRemoteClient)
                  StaticAccessor.OkeDBAccessor.AddDBUpdate(null, null, myPerform, null);
            }
            catch (Exception ex)
            {
               string message = string.Format("{0}:\n{1}", Properties.Resources.N_RecordFailed, ex.Message);
               Debug.WriteLine(message + ex.StackTrace);
               MessageBox.Show(message, Properties.Resources.N_RecordFailed, MessageBoxButton.OK, MessageBoxImage.Error);
               LocalLog.WriteMessage(ex);
            }
            finally
            {
               StaticAccessor.RecordingPlayItem = null;
            }
         }
      }

      #region player control, wrapper for air remote, stream play and local
      public static void SetPlayerVolume(double volume)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.SetVolumeAsync(volume);
         }
         else
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.SetVolumeAsync(volume);
            }
            else
            {
               if (Player != null)
                  Player.SetVolume(volume);
            }
         }
      }

      static public double RemotePlayerDuration { get; set; }
      static public double RemotePlayerPosition { get; set; }

      public static void SeekPlayer(double position)
      {
         SeekPlayer(position, false);
      }

      public static void SeekPlayer(double position, bool isRelative)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            if (isRelative)
            {
               position = RemotePlayerPosition + position;
               if (position < 0)
                  position = 0;
               if (position > RemotePlayerDuration)
                  position = RemotePlayerDuration;
            }
            AirRemoteClientWrapper.SetReplayPositionAsync(position);
         }
         else
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               if (isRelative)
               {
                  position = RemotePlayerPosition + position;
                  if (position < 0)
                     position = 0;
                  if (position > RemotePlayerDuration)
                     position = RemotePlayerDuration;
               }

               if (position > RemotePlayerPosition &&
                  position - RemotePlayerPosition < 9)
                  StreamPlayClientWrapper.SeekAsync(position);
               else
                  StreamPlayClientWrapper.ReplayAsync(null, position);
            }
            else
            {
               if (Player != null)
               {
                  if (isRelative)
                  {
                     position = Player.CachedCurrentReplayPosition + position;
                     if (position < 0)
                        position = 0;
                     if (position > Player.Duration)
                        position = Player.Duration;
                  }

                  Player.Seek(position);
               }
            }
         }
      }

      public static void MutePlayer(bool muteOn)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.MuteOnOff, null);
         }
         else
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.MuteAsync(muteOn);
            }
            else
            {
               if (Player != null)
                  Player.Mute(muteOn);
            }
         }
      }

      public static void PausePlayPlayer(bool paused)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.PlayListActionAsync(ShortcutAction.PausePlayCurrent, null);
         }
         else
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.PausePlayAsync(paused);
            }
            else
            {
               if (Player != null)
                  Player.Pause(paused);
            }
         }
      }

      public static void ShowMessageInPlayer(string message, bool autoHide=true, bool isShort=true)
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            //do nothing, no need to call here
         }
         else
         {
            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.ShowMessageAsync(message, autoHide, isShort);
            }
            else
            {
               if (Player != null)
                  Player.ShowMessage(message, autoHide, isShort);
            }
         }
 
      }
      #endregion

      public static bool HandwritingSupported
      {
         get
         {
            if (_handwritingSupported == null)
            {
               try
               {
                  HandwritingRecognizer recognizer = new HandwritingRecognizer();
                  _handwritingSupported = true;
               }
               catch
               {
                  _handwritingSupported = false;
               }

               //OnPropertyChanged("HandwritingSupported");
            }

            return _handwritingSupported.Value;
         }
      }
      private static bool? _handwritingSupported = null;

      public static ObservableCollection<string> ThemeNames = new ObservableCollection<string>();

      //#region INotifyPropertyChanged Members

      //public static event PropertyChangedEventHandler PropertyChanged;

      //protected static void OnPropertyChanged(string name)
      //{
      //   PropertyChangedEventHandler handler = PropertyChanged;

      //   if (handler != null)
      //   {
      //      handler(null, new PropertyChangedEventArgs(name));
      //   }
      //}

      //#endregion

      public static List<string> VolumeAdjustOptions
      {
         get
         {
            if (_volumeAdjustOptions == null)
            {
               _volumeAdjustOptions = new List<string>();
               for (int i = 100; i >= -100; i--)
               {
                  decimal dec = System.Convert.ToDecimal((double)((Convert.ToSingle(i)) / 10));
                  _volumeAdjustOptions.Add(string.Format("{0:0.0}", Math.Round(dec, 1)));
               }
            }

            return _volumeAdjustOptions;
         }
      }private static List<string> _volumeAdjustOptions;

      public static float GetClosestVolumeAdjust(float value)
      {
         if (value > 10)
            return Convert.ToSingle(VolumeAdjustOptions[0]);

         if (value < -10)
            return Convert.ToSingle(VolumeAdjustOptions[200]);

         int index = Convert.ToInt32(Math.Floor(100 - 10 * value));

         if (index < 0)
            index = 0;
         if (index > 200)
            index = 200;
         return Convert.ToSingle(VolumeAdjustOptions[index]);
      }

      public static void SubmitMyDBChanges()
      {
         try 
         {
            StaticAccessor.OkeDBAccessor.Database.SubmitChanges(System.Data.Linq.ConflictMode.ContinueOnConflict);
         }
         catch (Exception ex)
         {
            Exception ex2 = ex;

            try
            {
               ex2 = new Exception(Environment.StackTrace, ex);
            }
            catch 
            {
               ExceptionHandler.HandleException(ex);
               return;
            }

            if (ex.Message.Contains("The data was truncated while converting from one") ||
               ex.Message.Contains("An overflow occurred while converting"))
            {
               try
               {
                  object changed = null;
                  ChangeSet set = StaticAccessor.OkeDBAccessor.Database.GetChangeSet();
                  string changeSetDetails = string.Format("Inserts: {0} Deletes: {1} Updates: {2}", set.Inserts.Count, set.Deletes.Count, set.Updates.Count);
                  if (set.Inserts.Count > 0)
                     changed = set.Inserts[0];
                  else if (set.Updates.Count > 0)
                     changed = set.Updates[0];
                  string objectDetails = null;
                  if (changed != null)
                     objectDetails = GetObjectDetails(changed);

                  ex2 = new Exception(string.Format("{0}\n{1}\n{2}", changeSetDetails, objectDetails, Environment.StackTrace), ex);
               }
               catch (Exception ex3)
               {
                  LocalLog.WriteMessage(ex3);
               }
            }
            else if (ex.Message.Contains("Cannot add an entity with a key that is already in use") ||
               ex.Message.Contains("不能添加其键已在使用中的实体") ||
               ex.Message.Contains("An attempt has been made to Attach or Add an entity that is not new") ||
               ex.Message.Contains("updates failed") ||
               ex.Message.Contains("更新失败"))
            {
               try
               {
                  object changed = null;
                  ChangeSet set = StaticAccessor.OkeDBAccessor.Database.GetChangeSet();
                  string changeSetDetails = string.Format("Inserts: {0} Deletes: {1} Updates: {2}", set.Inserts.Count, set.Deletes.Count, set.Updates.Count);
                  if (set.Inserts.Count > 0)
                     changed = set.Inserts[0];
                  else if (set.Updates.Count > 0)
                     changed = set.Updates[0];
                  string objectDetails = null;
                  if (changed != null)
                     objectDetails = GetObjectDetails(changed);

                  string objectDetails2 = null;
                  if (set.Inserts.Count > 1)
                  {
                     changed = set.Inserts[1];
                     objectDetails2 = GetObjectDetails(changed);
                  }

                  bool existInDB = false;
                  if (set.Inserts.Count > 0 && set.Inserts[0] is Singer)
                  {
                     Singer singer = set.Inserts[0] as Singer;
                     existInDB = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == singer.ID) != null;
                  }

                  string updateObj1 = null;
                  if (set.Updates.Count > 0)
                  {
                     updateObj1 = GetObjectDetails(set.Updates[0]);
                  }

                  ex2 = new Exception(string.Format("{0}\n{1}\n{2}\n{3}\n Singer in DB: {4} \n\n{5}", changeSetDetails, objectDetails, objectDetails2, updateObj1, existInDB, Environment.StackTrace), ex);
               }
               catch (Exception ex3)
               {
                  LocalLog.WriteMessage(ex3);
               }
            }

            StaticAccessor.OkeDBAccessor.ReloadMyDB();
                       
            ExceptionHandler.HandleException(ex2);
         }
      }

      public static string GetObjectDetails(object obj)
      {
         StringBuilder details = new StringBuilder();

         try
         {
            Type type = obj.GetType();
            details.AppendLine(type.ToString());
            foreach (var propInfo in type.GetProperties())
            {
               details.AppendFormat("{0}: {1}\n", propInfo.Name, propInfo.GetValue(obj, null));
            }
         }
         catch (Exception ex)
         {
            details.AppendLine(ex.Message);
         }

         return details.ToString();
      }
   }
}
