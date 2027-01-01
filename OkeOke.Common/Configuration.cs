using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Serialization;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Runtime.Serialization;
using System.Runtime.InteropServices;
using System.Windows;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Common
{
#if !SILVERLIGHT
   [Serializable]
#endif
   [DataContract]
   public class Configuration : 
#if !SILVERLIGHT
      ICloneable,
#endif
      INotifyPropertyChanged
   {
      public event EventHandler VKeyboardVisibilityChanged;

      public event EventHandler ShowMediaClipSelectionChanged;

      public event EventHandler ShowMyPerformanceSelectionChanged;

      public event EventHandler PlayModeChanged;

      public event EventHandler IntegratedPlayerVisibilityChanged;

      public event EventHandler EnablePreviewPlayerChanged;

      #region Properties
      [XmlIgnore]
      [DataMember]
      public string Version;

      [XmlAttribute]
      [DataMember]
      public PlayMode PlayMode
      {
         get { return _playMode; }
         set
         {
            _playMode = value;
            OnPropertyChanged("PlayMode");
#if !SILVERLIGHT
            OnPlayModeChanged();
#endif
         }
      }private PlayMode _playMode;

      [XmlAttribute]
      [DataMember]
      public string CultureInfo
      {
         get { return _cultureInfo; }
         set
         {
            _cultureInfo = value;
            IsUITraditionalChinese = string.Equals(value, "zh-hant", StringComparison.InvariantCultureIgnoreCase);
            IsUINoneChinese = !value.StartsWith("zh-", StringComparison.InvariantCultureIgnoreCase);
            OnPropertyChanged("CultureInfo");
         }
      }
      public string _cultureInfo;
      public bool IsUITraditionalChinese;
      public bool IsUINoneChinese;

      [XmlAttribute]
      [DataMember]
      public string MyDatabaseLocation { get; set; }

      public string MyDatabasePath
      {
         get
         {
            string path = MyDatabaseLocation;
            if (string.IsNullOrEmpty(path))
               return path;
#if !SILVERLIGHT
            if (path.Length > 2 &&
               path[1] != ':' &&
               path[0] != '\\')
               return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            else
               return path;
#else
            return path;
#endif
         }
      }

      [XmlAttribute]
      [DataMember]
      public string MasterDatabaseLocation { get; set; }

      public string MasterDatabasePath
      {
         get
         {
            string path = MasterDatabaseLocation;
            if (string.IsNullOrEmpty(path))
               return path;
#if !SILVERLIGHT
            if (path.Length > 2 &&
               path[1] != ':' &&
               path[0] != '\\')
               return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            else
               return path;
#else
            return path;
#endif

         }
      }

      [XmlAttribute]
      [DataMember]
      public bool ShowUncopiedKTV { get; set; }

      [XmlAttribute]
      [DataMember]
      public string SelectedPlayer { get; set; }

      public string SelectedPlayerPath
      {
         get
         {
            string path = SelectedPlayer;
            if (string.IsNullOrEmpty(path))
               return path;
#if !SILVERLIGHT
            if (path.Length > 2 &&
               path[1] != ':' &&
               path[0] != '\\')
               return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            else
               return path;
#else
            return path;
#endif
         }
      }

      [XmlArrayItem]
      [DataMember]
      public List<Folder> KTVFolders;

      [XmlArrayItem]
      [DataMember]
      public List<string> MediaFileExtensions;

      [XmlAttribute]
      [DataMember]
      public string RecordedKTVFolder { get; set; }

      public string RecordedKTVFolderFullPath
      {
         get
         {
            string path = RecordedKTVFolder;
            if (string.IsNullOrEmpty(path))
               return path;
#if !SILVERLIGHT
            if (path.Length > 2 &&
               path[1] != ':' &&
               path[0] != '\\')
               return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            else
               return path;
#else
            return path;
#endif

         }
      }

      [XmlAttribute]
      [DataMember]
      public Guid DefaultOkerID { get; set; }

      [XmlAttribute]
      [DataMember]
      public bool IsFullScreen { get; set; }

      [XmlAttribute]
      [DataMember]
      public bool EnableVirtualKeyboard { get; set; }

      [XmlAttribute]
      [DataMember]
      public bool ShowMediaClipSelection { get; set; }

      [XmlAttribute]
      [DataMember]
      public bool ShowMyPerformanceSelection { get; set; }

      /// <summary>
      /// Monitor DisplayName of which to maximize the player automatically, set the value to DisplayOption.None to disable the auto-max function
      /// </summary>
      [XmlAttribute]
      [DataMember]
      public DisplayOption AutoMaxPlayer { get; set; }

      /// <summary>
      /// use path like "\abc.mpg", instead of "d:\abc.mpg". useful for portable device
      /// </summary>
      [XmlAttribute]
      [DataMember]
      public bool HideDiskName { get; set; }

      /// <summary>
      /// Automatically disable MIC if not recording
      /// </summary>
      [XmlAttribute]
      [DataMember]
      public bool AutoDisableMIC { get; set; }

      [DataMember]
      public string EmbeddedPlayerFormat { get; set; }

      [DataMember]
      public bool EnableDefaultMixer { get; set; }

      [DataMember]
      public MixerSetting DefaultMixerSetting { get; set; }

      /// <summary>
      /// used for mixer
      /// </summary>
      [DataMember]
      public string TempFolder { get; set; }

      public string TempFolderFullPath { get; set; }

      public string DBUpdateFolderFullPath { get; set; }

      [DataMember]
      public DefaultKTVSetting DefaultKTVSetting { get; set; }

      /// <summary>
      /// used for EnableHttpServer
      /// </summary>
      [DataMember]
      public bool EnableHttpServer
      {
         get { return _enableHttpServer; }
         set
         {
            _enableHttpServer = value;
            OnPropertyChanged("EnableHttpServer");
         }
      }
      private bool _enableHttpServer;

      /// <summary>
      /// used for EnableHttpServer
      /// </summary>
      [DataMember]
      public int HttpPort { get; set; }

      /// <summary>
      /// 
      /// </summary>
      [DataMember]
      public bool UseListBoxInQuickSearch { get; set; }

      [DataMember]
      public bool UseSingerListViewInSearchBySinger { get; set; }

      [DataMember]
      public bool UseKTVListViewInSearchBySinger { get; set; }

      [DataMember]
      public bool HideKTVHitCountCol { get; set; }

      [DataMember]
      public bool HideKTVDateCreatedCol { get; set; }

      [DataMember]
      public bool HideKTVDateLastHitCol { get; set; }

      [DataMember]
      public bool HideDurationCol { get; set; }

      [DataMember]
      public bool HideLanguageCol { get; set; }

      [DataMember]
      public bool AutoRandomPlay { get; set; }

      /// <summary>
      /// no need to persist, let player to decide if or not to add song randomly when playlist is empty
      /// </summary>
      public bool RandomPlayEnabled
      {
         get { return _randomPlayEnabled; }
         set
         {
            _randomPlayEnabled = value;
            OnPropertyChanged("RandomPlayEnabled");
         }
      }
      private bool _randomPlayEnabled;

      /// <summary>
      /// false: default behavior, always play original for any play mode
      /// true: override default behavior
      /// </summary>
      [DataMember]
      public bool PlayAccAudio4RandomAddedSong
      {
         get { return _playAccAudio4RandomAddedSong; }
         set
         {
            _playAccAudio4RandomAddedSong = value;
            OnPropertyChanged("PlayAccAudio4RandomAddedSong");
         }
      }
      private bool _playAccAudio4RandomAddedSong;

      [DataMember]
      public bool NotDelayGetMediaDetail { get; set; }

      [DataMember]
      public bool EnableShareDBUpdate
      {
         get { return _enableShareDBUpdate; }
         set
         {
            _enableShareDBUpdate = value;
            OnPropertyChanged("EnableShareDBUpdate");
         }
      }
      private bool _enableShareDBUpdate;

      [DataMember]
      public bool ShareDBUpdateQuestioned { get; set; }

      [DataMember]
      public bool IgnoreDBUpdateInChinese { get; set; }

      [DataMember]
      public int LastMasterDBUpdateID { get; set; }

      /// <summary>
      /// used to configure default search option
      /// </summary>
      [XmlAttribute]
      [DataMember]
      public QuickSearchOption QuickSearchOption { get { return _quickSearchOption; } set { _quickSearchOption = value; } }
      public QuickSearchOption _quickSearchOption = QuickSearchOption.MatchFromStart;

      [DataMember]
      public string LastScannedKTVFolder { get; set; }

      [DataMember]
      public string LastScannedMediaClipFolder { get; set; }

      [DataMember]
      public List<Folder> LastScannedKTVFolders { get; set; }

      [DataMember]
      public List<Folder> LastScannedMediaClipFolders { get; set; }

      [DataMember]
      public int SoundEffectVolume { get; set; }

      /// <summary>
      /// used for air remote for now
      /// </summary>
      [DataMember]
      public int SoundVolume { get; set; }

      [DataMember]
      public SearchType SearchType { get; set; }

      [DataMember]
      public bool UseClassicUI { get; set; }

      /// <summary>
      /// Bit rate for recording mp3 file, 128, 160, 192, 224, 256 and 320 allowed
      /// </summary>
      [DataMember]
      public uint BitRate { get; set; }

      [DataMember]
      public Dictionary<string, AudioFilterSetting> AudioFilterSettings { get; set; }

      [DataMember]
      public string SelectedAudioFilterSettingName { get; set; }

      [DataMember]
      public AudioFilterSetting SelectedAudioFilterSetting { get; set; }

      [DataMember]
      public Dictionary<string, string[]> DateRecordedFormats { get; set; }

      [DataMember]
      public string SelectedRecordingDevice { get; set; }

      [DataMember]
      public bool IsWindowMaximized { get; set; }

      [DataMember]
      public double OriginalAudioVolume { get; set; }

      [DataMember]
      public int WebPageHeight { get; set; }

      [DataMember]
      public int WebPageWidth { get; set; }

      [DataMember]
      public int WebPageBodyFontSize { get; set; }

      [DataMember]
      public int WebPageInputFontSize { get; set; }
      
      [DataMember]
      public bool GroupKTVBySingerInWebPage
      {
         get { return !_notGroupKTVBySingerInWebPage; }
         set
         {
            _notGroupKTVBySingerInWebPage = !value;
            OnPropertyChanged("GroupKTVBySingerInWebPage");
         }
      }
      private bool _notGroupKTVBySingerInWebPage = false;

      [DataMember]
      public int ItemsPerPage { get; set; }

      [DataMember]
      public bool EnableMultiThread { get; set; }

      [DataMember]
      public bool ShareKTVPickHistory { get; set; }

      [DataMember]
      public bool ShareKTVPickHistoryQuestioned { get; set; }

      #region LRC visual setting
      [DataMember]
      public int LRCFontSize { get; set; }

      [DataMember]
      public string LRCFontName { get; set; }

      [DataMember]
      public string LRCFontColor { get; set; }

      [DataMember]
      public string LRCBackgroundImage { get; set; }

      [DataMember]
      public double LRCBackgroundOpacity { get; set; }
      #endregion

      [DataMember]
      public int MPlayerFontSize { get; set; }

      [DataMember]
      public string MPlayerFontName { get; set; }

      [DataMember]
      public bool MPlayerFontBold { get; set; }

      [DataMember]
      public string MPlayerFontColor { get; set; }

      /// <summary>
      /// 0 upperleft, 1 lower left
      /// </summary>
      [DataMember]
      public int MPlayerMessageLocation { get; set; }

      [DataMember]
      public bool MPlayerUseDirectX 
      {
         get { return _mPlayerUseDirectX; }
         set
         {
            _mPlayerUseDirectX = value;
            OnPropertyChanged("MPlayerUseDirectX");
         }
      }
      private bool _mPlayerUseDirectX;

      /// <summary>
      /// -vo directx:noaccel, used when MPlayerUseDirectX==true only
      /// </summary>
      [DataMember]
      public bool MPlayerDisableAcceleration { get; set; }

      [DataMember]
      public int MPlayerMessageDuration { get; set; }

      [DataMember]
      public int MPlayerShortMessageDuration { get; set; }

      [DataMember]
      public bool MPlayerPassLongFileNameToMPlayer { get; set; }

      [DataMember]
      public bool MPlayerDisableLoopFilter { get; set; }

      [DataMember]
      public bool MPlayerUseCoreAVC4HDVideo { get; set; }

      [DataMember]
      public string MPlayerDeinterlaceSetting { get; set; }

      /// <summary>
      /// Enables extraction of Matroska embedded fonts (default: disabled). These fonts can be used for SSA/ASS subtitle rendering (−ass option). Font files are created in the ~/.mplayer/fonts directory.
      ///NOTE: With FontConfig 2.4.2 or newer, embedded fonts are opened directly from memory, and this option is enabled by default.
      /// </summary>
      [DataMember]
      public bool MPlayerUseEmbeddedFonts { get; set; }

      [DataMember]
      public bool MPlayerEnableSubtitle
      {
         get { return _mPlayerEnableSubtitle; }
         set
         {
            _mPlayerEnableSubtitle = value;
            OnPropertyChanged("MPlayerEnableSubtitle");
         }
      }
      private bool _mPlayerEnableSubtitle;

      [DataMember]
      public bool MPlayerDisableOSD { get; set; }

      [DataMember]
      public bool MPlayerEnableFrameDrop { get; set; }

      [DataMember]
      public bool IsPlayerNotTopMost { get; set; }

      #region soft volume
      public bool MPlayerUseSoftVolume
      {
         get
         {
            return _mplayerUseSoftVolume;
         }
         set
         {
            _mplayerUseSoftVolume = value;
            OnPropertyChanged("MPlayerUseSoftVolume");
         }
      }

      [DataMember]
      private bool _mplayerUseSoftVolume;

      [DataMember]
      public int MPlayerSoftVolumeMax { get; set; }
      #endregion

      #region soft volume
      public bool MPlayerAutoNormVolume
      {
         get
         {
            return _mplayerAutoNormVolume;
         }
         set
         {
            _mplayerAutoNormVolume = value;
            OnPropertyChanged("MPlayerAutoNormVolume");
         }
      }

      [DataMember]
      private bool _mplayerAutoNormVolume;
      
      #endregion

      #region auto hide mouse
      public bool MPlayerAutoHideMouse
      {
         get
         {
            return _mplayerAutoHideMouse;
         }
         set
         {
            _mplayerAutoHideMouse = value;
            OnPropertyChanged("MPlayerAutoHideMouse");
         }
      }

      [DataMember]
      private bool _mplayerAutoHideMouse = false;

      #endregion

      #region auto hide mouse
      public bool MPlayerAutoAdjustVideoAdapter
      {
         get
         {
            return _mplayerAutoAdjustVideoAdapter;
         }
         set
         {
            _mplayerAutoAdjustVideoAdapter = value;
            OnPropertyChanged("MPlayerAutoAdjustVideoAdapter");
         }
      }

      [DataMember]
      private bool _mplayerAutoAdjustVideoAdapter = false;

      #endregion
      
      #region select audio device
      public bool MPlayerUseSelectedAudioDevice
      {
         get
         {
            return _mplayerUseSelectedAudioDevice;
         }
         set
         {
            _mplayerUseSelectedAudioDevice = value;
            OnPropertyChanged("MPlayerUseSelectedAudioDevice");
         }
      }

      [DataMember]
      private bool _mplayerUseSelectedAudioDevice;

      [DataMember]
      public int MPlayerSelectedAudioDevice { get; set; }

      public Dictionary<int, string> MPlayerAudioDevices
      {
         get
         {
            return _mplayerAudioDevices;
         }
         set
         {
            _mplayerAudioDevices = value;
            OnPropertyChanged("MPlayerAudioDevices");
         }
      }

      [DataMember]
      private Dictionary<int, string> _mplayerAudioDevices;
      #endregion

      #region DisableVolumeFadeIn
      public bool MPlayerDisableVolumeFadeIn
      {
         get
         {
            return _mplayerDisableVolumeFadeIn;
         }
         set
         {
            _mplayerDisableVolumeFadeIn = value;
            OnPropertyChanged("MPlayerDisableVolumeFadeIn");
         }
      }

      [DataMember]
      private bool _mplayerDisableVolumeFadeIn = false;

      #endregion
      
      [DataMember]
      public string HandwritingRecognizerLanguage { get; set; }

      [DataMember]
      public bool DefaultUnlockPlayListInNoneKaraokeMode { get; set; }

      [DataMember]
      public bool DefaultLockPlayListInKaraokeMode { get; set; }

      [DataMember]
      public bool ApplyButtonInAudioEffectWarned { get; set; }

      [DataMember]
      public bool IntegratePlayerInMainUI
      {
         get { return _integratePlayerInMainUI; }
         set
         {
            if (value)
            {
               _useIntegratedPlayerToPreview = false;
               OnPropertyChanged("UseIntegratedPlayerToPreview");
            }
            _integratePlayerInMainUI = value;
            //OnIntegratedPlayerVisibilityChanged();
         }
      }private bool _integratePlayerInMainUI;

      [DataMember]
      public bool UseIntegratedPlayerToPreview
      {
         get { return _useIntegratedPlayerToPreview; }
         set
         {
            _useIntegratedPlayerToPreview = value;
            //OnEnablePreviewPlayerChanged();
         }
      }private bool _useIntegratedPlayerToPreview;

      [DataMember]
      public WindowLayout WindowLayout { get; set; }

      [DataMember]
      public bool NotSaveCurrentPlayList { get; set; }

      [DataMember]
      public bool DonotAskSaveCurrentPlayList { get; set; }

      [DataMember]
      public bool AutoSaveCurrentPlayList { get; set; }

      [DataMember]
      public bool ShowAllSearchResults
      {
         get { return _showAllSearchResults; }
         set
         {
            _showAllSearchResults = value;
            OnPropertyChanged("ShowAllSearchResults");
         }
      }
      private bool _showAllSearchResults;

      [DataMember]
      public int MaxSearchResultsNum { get; set; }

      [DataMember]
      public int MaxSearchResultsPerPage { get; set; }

      [DataMember]
      public bool IsRecordingFuncDetailWarned { get; set; }

      [DataMember]
      public bool DisableMultiSelectInWebPage { get; set; }

      /// <summary>
      /// record keeper to make sure database structure are up to date
      /// </summary>
      [DataMember]
      public int DBUpgradeTried { get; set; }

      /// <summary>
      /// record keeper to make sure index are up to date
      /// </summary>
      [DataMember]
      public int IndexUpgradeTried { get; set; }

      [DataMember]
      public string KeepFileInFolder { get; set; }

      [DataMember]
      public bool DoNotReportError { get; set; }

      [DataMember]
      public string FeedbackEmail { get; set; }

      [DataMember]
      public bool IsPreferPerformance { get; set; }

      [DataMember]
      public bool KTVPickHistoryUploaded { get; set; }

      [DataMember]
      public bool DisableAirRemote 
      {
         get { return _disableAirRemote; }
         set
         {
            if (_disableAirRemote != value)
            {
               _disableAirRemote = value;
               OnPropertyChanged("DisableAirRemote");
            }
         }
      }
      private bool _disableAirRemote;

      [DataMember]
      public int AirRemotePort { get; set; }

      [DataMember]
      public bool IsAirRemoteClient
      {
         get { return _isAirRemoteClient; }
         set
         {
            _isAirRemoteClient = value;
            OnPropertyChanged("IsAirRemoteClient");
         }
      }
      private bool _isAirRemoteClient;

      [DataMember]
      public bool IsAirRemoteSetting
      {
         get { return _isAirRemoteSetting; }
         set
         {
            _isAirRemoteSetting = value;
            OnPropertyChanged("IsAirRemoteSetting");
         }
      }
      private bool _isAirRemoteSetting;

      [DataMember]
      public string AirRemoteHost { get; set; }

      public bool IsSmartRemoteEnabled
      {
         get { return !_isSmartRemoteDisabled; }
         set
         {
            _isSmartRemoteDisabled = !value;
            OnPropertyChanged("IsSmartRemoteEnabled");
         }
      }
      [DataMember]
      private bool _isSmartRemoteDisabled = false;

      [DataMember]
      public string SmartRemoteHost { get; set; }

      [DataMember]
      public int SmartRemotePort { get; set; }

      #region StreamPlay
      [DataMember]
      public bool UseStreamPlayServer
      {
         get { return _useStreamPlayServer; }
         set
         {
            _useStreamPlayServer = value;
            OnPropertyChanged("UseStreamPlayServer");
         }
      }
      private bool _useStreamPlayServer;

      [DataMember]
      public string StreamPlayHost { get; set; }

      [DataMember]
      public int StreamPlayHostPort { get; set; }

      [DataMember]
      public string StreamPlayLocalHost { get; set; }

      [DataMember]
      public int StreamPlayLocalPort { get; set; }

      [DataMember]
      public List<int> OpennedPorts { get; set; }
      #endregion

      [DataMember]
      public bool DisableSmoothAudioSwitch 
      {
         get { return _disableSmoothAudioSwitch; }
         set
         {
            _disableSmoothAudioSwitch = value;
            OnPropertyChanged("DisableSmoothAudioSwitch");
         }
      }
      private bool _disableSmoothAudioSwitch;

      /// <summary>
      /// used only if it's overwritten by remote setting
      /// </summary>
      public bool DisableSmoothAudioSwitchLocal { get; set; }

      [DataMember]
      public bool FirewallToolExecuted { get; set; }

      [DataMember]
      public bool HandwritingNotSupportedWarned { get; set; }

      [DataMember]
      public bool ShowSearchOptionText
      {
         get { return _showSearchOptionText; }
         set
         {
            if (_showSearchOptionText != value)
            {
               _showSearchOptionText = value;
               OnPropertyChanged("ShowSearchOptionText");
            }
         }
      }private bool _showSearchOptionText = false;

      [DataMember]
      public bool ShowSearchOptionTextConfigured = false;

      [DataMember]
      public int FontSize
      {
         get { return _fontSize; }
         set
         {
            if (_fontSize != value)
            {
               _fontSize = value;
               OnPropertyChanged("FontSize");

               FontHeight = FontSize * 4.0 / 3;
               OnPropertyChanged("FontHeight");
            }
         }
      }private int _fontSize;
      public double FontHeight;

      [DataMember]
      public double BackgroundImageOpacity
      {
         get { return _backgroundImageOpacity; }
         set
         {
            if (_backgroundImageOpacity != value)
            {
               _backgroundImageOpacity = value;
               OnPropertyChanged("BackgroundImageOpacity");
            }
         }
      }private double _backgroundImageOpacity;

      [DataMember]
      public string BackgroundImage
      {
         get { return _backgroundImage; }
         set
         {
            if (_backgroundImage != value)
            {
               _backgroundImage = value;
               OnPropertyChanged("BackgroundImage");
            }
         }
      }private string _backgroundImage;

      [DataMember]
      public string UITheme
      {
         get { return _uitheme; }
         set
         {
            if (_uitheme != value)
            {
               _uitheme = value;
               OnPropertyChanged("UITheme");
            }
         }
      }private string _uitheme;

      public bool IsPlayListHidden
      {
         get { return _isPlayListHidden; }
         set
         {
            if (_isPlayListHidden != value)
            {
               _isPlayListHidden = value;
               OnPropertyChanged("IsPlayListVisible");
               OnPropertyChanged("IsPlayListHidden");
            }
         }
      }

      [DataMember]
      private bool _isPlayListHidden = false;

      public bool IsPlayListVisible
      {
         get { return !_isPlayListHidden; }
         set
         {
            if (_isPlayListHidden == value)
            {
               _isPlayListHidden = !value;               
               OnPropertyChanged("IsPlayListHidden");
               OnPropertyChanged("IsPlayListVisible");
            }
         }
      }

      public bool EnableImageTransition
      {
         get { return _enableImageTransition; }
         set
         {
            if (_enableImageTransition != value)
            {
               _enableImageTransition = value;
               OnPropertyChanged("EnableImageTransition");
            }
         }
      }
      [DataMember]
      private bool _enableImageTransition = false;

      [DataMember]
      public int LastPhotoUpdateID = 0;

      [DataMember]
      public bool IsAutoStart { get; set; }

      [DataMember]
      public DisplayOption AutoMaxMainUI { get; set; }

      [DataMember]
      public bool UseKyeboardABCD
      {
         get { return _useKyeboardABCD; }
         set
         {
            if (_useKyeboardABCD != value)
            {
               _useKyeboardABCD = value;
               OnPropertyChanged("UseKyeboardABCD");
               OnPropertyChanged("UseKyeboardQWER");
               OnPropertyChanged("UseKyeboardTaiwanQWER");
               OnPropertyChanged("UseKyeboardVietnameseQWER");
            }
         }
      }private bool _useKyeboardABCD = false;

      [DataMember]
      public bool UseKyeboardQWER
      {
         get { return _useKyeboardQWER; }
         set
         {
            if (_useKyeboardQWER != value)
            {
               _useKyeboardQWER = value;
               OnPropertyChanged("UseKyeboardABCD");
               OnPropertyChanged("UseKyeboardQWER");
               OnPropertyChanged("UseKyeboardTaiwanQWER");
               OnPropertyChanged("UseKyeboardVietnameseQWER");
            }
         }
      }private bool _useKyeboardQWER = true;

      [DataMember]
      public bool UseKyeboardTaiwanQWER
      {
         get { return _useKyeboardTaiwanQWER; }
         set
         {
            if (_useKyeboardTaiwanQWER != value)
            {
               _useKyeboardTaiwanQWER = value;
               OnPropertyChanged("UseKyeboardABCD");
               OnPropertyChanged("UseKyeboardQWER");
               OnPropertyChanged("UseKyeboardTaiwanQWER");
               OnPropertyChanged("UseKyeboardVietnameseQWER");
            }
         }
      }private bool _useKyeboardTaiwanQWER = false;

      [DataMember]
      public bool UseKyeboardVietnameseQWER
      {
         get { return _useKyeboardVietnameseQWER; }
         set
         {
            if (_useKyeboardVietnameseQWER != value)
            {
               _useKyeboardVietnameseQWER = value;
               OnPropertyChanged("UseKyeboardABCD");
               OnPropertyChanged("UseKyeboardQWER");
               OnPropertyChanged("UseKyeboardTaiwanQWER");
               OnPropertyChanged("UseKyeboardVietnameseQWER");
            }
         }
      }private bool _useKyeboardVietnameseQWER = false;

      [DataMember]
      public CaptureSettings CaptureSettings { get; set; }

      [DataMember]
      public bool RecordAudioOnly 
      {
         get { return _recordAudioOnly; }
         set
         {
            if (_recordAudioOnly != value)
            {
               _recordAudioOnly = value;
               OnPropertyChanged("RecordAudioOnly");
            }
         }
      }
      bool _recordAudioOnly = false;

      public bool RecordVideo
      {
         get
         {
            if (CaptureSettings == null ||
               CaptureSettings.SelectedVideoDevice == null ||
               CaptureSettings.SelectedVideoDevice == "<None>")
               return false;

            return true;
         }
      }

      [DataMember]
      public double LRCSearchWindowHeight { get; set; }

      [DataMember]
      public double LRCSearchWindowWidth { get; set; }

      [DataMember]
      public bool HideSearchHistory { get; set; }

      public bool ShowSearchHistory 
      {
         get
         {
            return !HideSearchHistory;
         }
         set
         {
            HideSearchHistory = !value;
            OnPropertyChanged("ShowSearchHistory");
            OnPropertyChanged("HideSearchHistory");
         }
      }

      #region admin password      
      public bool EnableAdminPassword 
      {
         get { return _enableAdminPassword; }
         set 
         {
            _enableAdminPassword = value;
            if (value)
            {
               AdminPasswordSalted = Guid.Empty;
               AdminPasswordSalt = string.Empty; 
            }

            OnPropertyChanged("EnableAdminPassword");
         }
      }

      [DataMember]
      private bool _enableAdminPassword;

      [DataMember]
      public Guid AdminPasswordSalted { get; set; }

      [DataMember]
      public string AdminPasswordSalt { get; set; }

      #endregion

      [DataMember]
      public bool UseAsioDriver { get; set; }

      [DataMember]
      public int AsioDriverNumber { get; set; }

      [DataMember]
      public bool MediaPlayerVersionWarned { get; set; }

      [DataMember]
      public bool UseMPlayer2 { get; set; }

      [DataMember]
      private bool _notAutoPostFacebookAfterSongUploaded = false;

      public bool AutoPostFacebookAfterSongUploaded
      {
         get 
         {
            return !_notAutoPostFacebookAfterSongUploaded;
         }
         set
         {
            _notAutoPostFacebookAfterSongUploaded = !value;
            OnPropertyChanged("AutoPostFacebookAfterSongUploaded");
         }
      }

      [DataMember]
      public bool ClickOpenPopupMenu { get; set; }

      #region Button size
            
      public int ControlButtonSize
      {
         get
         {
            if (_controlButtonSize == 0)
               _controlButtonSize = 50;
            return _controlButtonSize;
         }
         set
         {
            _controlButtonSize = value;
            OnPropertyChanged("ControlButtonSize");
            OnPropertyChanged("ControlButtonExpandedSize");
            OnPropertyChanged("ControlButtonLargeSize");
         }
      }
      [DataMember]
      int _controlButtonSize = 50;

      public int ControlButtonLargeSize
      {
         get
         {
            if (_controlButtonSize == 0)
               _controlButtonSize = 50;
            return Convert.ToInt32(_controlButtonSize * 1.08);
         }
      }

      public int ControlButtonExpandedSize
      {
         get
         {
            if (_controlButtonSize == 0)
               _controlButtonSize = 50;
            return Convert.ToInt32(_controlButtonSize * 1.1);
         }
      }

      public int PlayListButtonSize
      {
         get
         {
            if (_playListButtonSize == 0)
               _playListButtonSize = 38;
            return _playListButtonSize;
         }
         set
         {
            _playListButtonSize = value;
            OnPropertyChanged("PlayListButtonSize");
         }
      }
      [DataMember]
      int _playListButtonSize = 38;

      public double ChildWindowScale
      {
         get
         {
            if (_childWindowScale == 0)
               _childWindowScale = 1;
            return _childWindowScale;
         }
         set
         {
            _childWindowScale = value;
            OnPropertyChanged("ChildWindowScale");
         }
      }
      [DataMember]
      double _childWindowScale = 1;
      #endregion

      public bool ShowDetailAudioTracks
      {
         get
         {
            return _showDetailAudioTrack;
         }
         set
         {
            _showDetailAudioTrack = value;
            OnPropertyChanged("ShowDetailAudioTracks");
         }
      }
      [DataMember]
      bool _showDetailAudioTrack = false;

      public bool EnablePostingPlayerMessage
      {
         get
         {
            return !_disablePostingPlayerMessage;
         }
         set
         {
            _disablePostingPlayerMessage = !value;
            OnPropertyChanged("EnablePostingPlayerMessage");
         }
      }
      [DataMember]
      bool _disablePostingPlayerMessage = false;

      public bool EnableSingleClickToAddItem
      {
         get
         {
            return _enableSingleClickToAddItem;
         }
         set
         {
            _enableSingleClickToAddItem = value;
            OnPropertyChanged("EnableSingleClickToAddItem");
         }
      }
      [DataMember]
      bool _enableSingleClickToAddItem = false;

      #region singer image related
      public int SingerImageMinHeight
      {
         get
         {
            if (_singerImageMinHeight == 0)
               _singerImageMinHeight = 183;

            return _singerImageMinHeight;
         }
         set
         {
            _singerImageMinHeight = value;
            OnPropertyChanged("SingerImageMinHeight");
         }
      }
      [DataMember]
      int _singerImageMinHeight = 183;

      public int SingerListMaxRowCount
      {
         get
         {
            if (_singerListMaxRowCount == 0)
               _singerListMaxRowCount = 3;

            return _singerListMaxRowCount;
         }
         set
         {
            _singerListMaxRowCount = value;
            OnPropertyChanged("SingerListMaxRowCount");
         }
      }
      [DataMember]
      int _singerListMaxRowCount = 3;

      public int SingerImageMinWidth
      {
         get
         {
            if (_singerImageMinWidth == 0)
               _singerImageMinWidth = 120;

            return _singerImageMinWidth;
         }
         set
         {
            _singerImageMinWidth = value;
            OnPropertyChanged("SingerImageMinWidth");
         }
      }
      [DataMember]
      int _singerImageMinWidth = 120;

      public int SingerListMaxColCount
      {
         get
         {
            if (_singerListMaxColCount == 0)
               _singerListMaxColCount = 8;

            return _singerListMaxColCount;
         }
         set
         {
            _singerListMaxColCount = value;
            OnPropertyChanged("SingerListMaxColCount");
         }
      }
      [DataMember]
      int _singerListMaxColCount = 8;
      #endregion

      #region Virtual Keyboard and size

      public bool EnableTouchscreenKeyboard
      {
         get
         {
            return _enableTouchscreenKeyboard;
         }
         set
         {
            _enableTouchscreenKeyboard = value;
            OnPropertyChanged("EnableTouchscreenKeyboard");
         }
      }
      [DataMember]
      bool _enableTouchscreenKeyboard = false;

      public int TouchscreenKeyboardHeight
      {
         get
         {
            if (_touchscreenKeyboardHeight == 0)
               _touchscreenKeyboardHeight = 390;

            return _touchscreenKeyboardHeight;
         }
         set
         {
            _touchscreenKeyboardHeight = value;
            OnPropertyChanged("TouchscreenKeyboardHeight");
         }
      }
      [DataMember]
      int _touchscreenKeyboardHeight = 390;

      public int TouchscreenHandwritingWidth
      {
         get
         {
            if (_touchscreenHandwritingWidth == 0)
               _touchscreenHandwritingWidth = 380;

            return _touchscreenHandwritingWidth;
         }
         set
         {
            _touchscreenHandwritingWidth = value;
            OnPropertyChanged("TouchscreenHandwritingWidth");
         }
      }
      [DataMember]
      int _touchscreenHandwritingWidth = 380;
      #endregion

      /// <summary>
      /// Height of the volume control slider and playing position slider
      /// </summary>
      public int BottomSliderHeight
      {
         get
         {
            if (_bottomSliderHeight == 0)
               _bottomSliderHeight = 18;

            return _bottomSliderHeight;
         }
         set
         {
            _bottomSliderHeight = value;
            OnPropertyChanged("BottomSliderHeight");
         }
      }
      [DataMember]
      int _bottomSliderHeight = 18;

      /// <summary>
      /// Extra Height of the control bar
      /// </summary>
      public int ControlBarExtraHeight
      {
         get
         {
            return _controlBarExtraHeight;
         }
         set
         {
            _controlBarExtraHeight = value;
            OnPropertyChanged("ControlBarExtraHeight");
         }
      }
      [DataMember]
      int _controlBarExtraHeight = 0;
      
      /// <summary>
      /// Show help button on top toolbar
      /// </summary>
      public bool ShowHelpButton
      {
         get
         {
            return _showHelpButton;
         }
         set
         {
            _showHelpButton = value;
            OnPropertyChanged("ShowHelpButton");
         }
      }
      [DataMember]
      bool _showHelpButton = false;

      /// <summary>
      /// Hide clear search text button on top toolbar
      /// </summary>
      public bool HideClearSearchTextButton
      {
         get
         {
            return _hideClearSearchTextButton;
         }
         set
         {
            _hideClearSearchTextButton = value;
            OnPropertyChanged("HideClearSearchTextButton");
            OnPropertyChanged("ShowClearSearchTextButton");
         }
      }
      [DataMember]
      bool _hideClearSearchTextButton = false;
      public bool ShowClearSearchTextButton
      {
         get
         {
            return !_hideClearSearchTextButton;
         }
         set
         {
            _hideClearSearchTextButton = !value;
            OnPropertyChanged("HideClearSearchTextButton");
            OnPropertyChanged("ShowClearSearchTextButton");
         }
      }

      /// <summary>
      /// Show control button text on bottom toolbar
      /// </summary>
      public bool ShowControlButtonText
      {
         get
         {
            return _showControlButtonText;
         }
         set
         {
            _showControlButtonText = value;
            OnPropertyChanged("ShowControlButtonText");
         }
      }
      [DataMember]
      bool _showControlButtonText = false;

      public int ControlButtonTextSize
      {
         get
         {
            return _controlButtonTextSize;
         }
         set
         {
            _controlButtonTextSize = value;
            OnPropertyChanged("ControlButtonTextSize");
         }
      }
      [DataMember]
      int _controlButtonTextSize = 20;

      /// <summary>
      /// allow delete media file from context menu
      /// </summary>
      public bool EnableDeleteMediaFile
      {
         get
         {
            return _enableDeleteMediaFile;
         }
         set
         {
            _enableDeleteMediaFile = value;
            OnPropertyChanged("EnableDeleteMediaFile");
         }
      }
      [DataMember]
      bool _enableDeleteMediaFile = false;

      /// <summary>
      /// SuppressDeleteMediaFileWarning
      /// </summary>
      [DataMember]
      public bool SuppressDeleteMediaFileWarning = false;

      /// <summary>
      /// Whether the system locale warning has already been shown once
      /// </summary>
      [DataMember]
      public bool LocaleWarningShown = false;

      /// <summary>
      /// enable debug to log more info
      /// </summary>
      public bool IsDebugEnabled
      {
         get
         {
            return _isDebugEnabled;
         }
         set
         {
            _isDebugEnabled = value;
            OnPropertyChanged("IsDebugEnabled");
         }
      }
      [DataMember]
      public bool _isDebugEnabled;

      /// <summary>
      /// enable save column width
      /// </summary>
      public bool AutoAdjustListColumnWidth
      {
         get
         {
            return !_saveAdjustListColumnWidth;
         }
         set
         {
            _saveAdjustListColumnWidth = !value;
            OnPropertyChanged("AutoAdjustListColumnWidth");
         }
      }
      [DataMember]
      public bool _saveAdjustListColumnWidth = false;

      [DataMember]
      public Dictionary<string, double> SavedListColumnWidths;

      
      /// <summary>
      /// hide the first two buttons in control bar
      /// </summary>
      public bool HideSingerKTVButtons
      {
         get
         {
            return _hideSingerKTVButtons;
         }
         set
         {
            _hideSingerKTVButtons = value;
            OnPropertyChanged("HideSingerKTVButtons");
         }
      }
      [DataMember]
      public bool _hideSingerKTVButtons;

      public bool HideRecordButton
      {
         get
         {
            return _hideRecordButton;
         }
         set
         {
            _hideRecordButton = value;
            OnPropertyChanged("HideRecordButton");
         }
      }
      [DataMember]
      public bool _hideRecordButton;

      public bool HideEqButton
      {
         get
         {
            return _hideEqButton;
         }
         set
         {
            _hideEqButton = value;
            OnPropertyChanged("HideEqButton");
         }
      }
      [DataMember]
      public bool _hideEqButton;

      public bool HideVolumeButton
      {
         get
         {
            return _hideVolumeButton;
         }
         set
         {
            _hideVolumeButton = value;
            OnPropertyChanged("HideVolumeButton");
         }
      }
      [DataMember]
      public bool _hideVolumeButton;

      public bool HidePlayListButton
      {
         get
         {
            return _hidePlayListButton;
         }
         set
         {
            _hidePlayListButton = value;
            OnPropertyChanged("HidePlayListButton");
         }
      }
      [DataMember]
      public bool _hidePlayListButton;

      public bool HideSearchOptionPanel
      {
         get
         {
            return _hideSearchOptionPanel;
         }
         set
         {
            _hideSearchOptionPanel = value;
            OnPropertyChanged("HideSearchOptionPanel");
         }
      }
      [DataMember]
      public bool _hideSearchOptionPanel;

      public bool HideLyricsSearchButton
      {
         get
         {
            return _hideLyricsSearchButton;
         }
         set
         {
            _hideLyricsSearchButton = value;
            OnPropertyChanged("HideLyricsSearchButton");
         }
      }
      [DataMember]
      public bool _hideLyricsSearchButton;

      public bool ResetPitchBeforePlaying
      {
         get
         {
            return !_notResetPitchBeforePlaying;
         }
         set
         {
            _notResetPitchBeforePlaying = !value;
            OnPropertyChanged("ResetPitchBeforePlaying");
         }
      }
      [DataMember]
      public bool _notResetPitchBeforePlaying;

      public bool IsClockHidden
      {
         get
         {
            return _isClockHidden;
         }
         set
         {
            _isClockHidden = value;
            OnPropertyChanged("IsClockHidden");
         }
      }
      [DataMember]
      public bool _isClockHidden;

      // Disable listview sorting by clicking column header if this option is true.
      // only used in ktv.
      [DataMember]
      public bool ListviewSortDisabled { get; set; }

      [DataMember]
      public bool OrderByDateAdded { get; set; }

      #endregion

      public Configuration()
      {
      }

#if !SILVERLIGHT
      public static Configuration GetConfigs()
      {
         string configFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "settings.xml"));// + OkeOke.Common.Properties.Resources.N_ConfigFile
         if (!File.Exists(configFile))
            throw (new FileNotFoundException("No local configuration file found"));
         else
         {
            return Configuration.GetConfigs(configFile);
         }
      }

      public static Configuration GetConfigs(string configFile)
      {
         Configuration configs = null;
         try
         {
            using (FileStream fstream = new FileStream(configFile, FileMode.Open, FileAccess.Read))
            {
               List<Type> knowTypes = new List<Type>();
               knowTypes.Add(typeof(Folder));
               DataContractSerializer serializer = new DataContractSerializer(typeof(Configuration), knowTypes);
               configs = serializer.ReadObject(fstream) as Configuration;
            }

            configs = InitDefault(configs);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            throw;
         }
         return configs;
      }

      public static Configuration InitDefault(Configuration configs)
      {
         bool configChanged = false;
         try
         {
            if (string.IsNullOrEmpty(configs.TempFolder))
            {
               configs.TempFolder = "temp";
               configChanged = true;
            }

            if (configs.HttpPort == 0)
            {
               configs.HttpPort = 8080;
               configChanged = true;
            }

            if (configs.BitRate == 0)
            {
               configs.BitRate = 128;
               configChanged = true;
            }

            if (configs.WebPageWidth == 0)
            {
               configs.WebPageWidth = 200;
               configChanged = true;
            }

            if (configs.WebPageHeight == 0)
            {
               configs.WebPageHeight = 240;
               configChanged = true;
            }

            if (configs.WebPageBodyFontSize == 0)
            {
               configs.WebPageBodyFontSize = 14;
               configChanged = true;
            }

            if (configs.WebPageInputFontSize == 0)
            {
               configs.WebPageInputFontSize = 14;
               configChanged = true;
            }

            if (configs.ItemsPerPage == 0)
            {
               configs.ItemsPerPage = 50;
               configChanged = true;
            }

            if (configs.FontSize == 0)
            {
               configs.FontSize = 18;
               configChanged = true;
            }

            //if (configs.BackgroundImageOpacity == 0)
            //{
            //   configs.BackgroundImageOpacity = 0.1;
            //   configChanged = true;
            //}

            if (string.IsNullOrEmpty(configs.BackgroundImage))
            {
               configs.BackgroundImage = System.IO.Path.Combine("Images", "background.jpg");
               configChanged = true;
            }

            configs.TempFolderFullPath = Path.GetFullPath(configs.TempFolder);
            if (!configs.TempFolderFullPath.Equals(configs.TempFolder, StringComparison.InvariantCultureIgnoreCase))
            {
               configs.TempFolderFullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configs.TempFolder);
               if (!Directory.Exists(configs.TempFolderFullPath))
               {
                  Directory.CreateDirectory(configs.TempFolderFullPath);
               }
            }

            configs.DBUpdateFolderFullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DBUpdate");
            if (!Directory.Exists(configs.DBUpdateFolderFullPath))
            {
               Directory.CreateDirectory(configs.DBUpdateFolderFullPath);
            }

            if (!Directory.Exists(Path.Combine(configs.DBUpdateFolderFullPath, "downloads")))
            {
               Directory.CreateDirectory(Path.Combine(configs.DBUpdateFolderFullPath, "downloads"));
            }

            string recordFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Record");
            if (!Directory.Exists(recordFolder))
            {
               Directory.CreateDirectory(recordFolder);
            }

            if (configs.SoundEffectVolume == 0)
            {
               configs.SoundEffectVolume = 50;
               configChanged = true;
            }

            if (configs.AudioFilterSettings == null)
            {
               configs.AudioFilterSettings = new Dictionary<string, AudioFilterSetting>(StringComparer.CurrentCultureIgnoreCase);
               configChanged = true;
            }

            if (configs.SelectedAudioFilterSetting == null)
            {
               configs.SelectedAudioFilterSetting = new AudioFilterSetting();
               configChanged = true;
            }

            if (configs.DefaultKTVSetting == null)
            {
               configs.DefaultKTVSetting = new DefaultKTVSetting();
               if (string.Equals(configs.CultureInfo, "zh-hans", StringComparison.InvariantCultureIgnoreCase))
                  configs.DefaultKTVSetting.Language = "zh-cn";
               else if (string.Equals(configs.CultureInfo, "zh-hant", StringComparison.InvariantCultureIgnoreCase))
                  configs.DefaultKTVSetting.Language = "zh-hk";
               else
                  configs.DefaultKTVSetting.Language = "en";
               configChanged = true;
            }

            if (string.Equals(configs.DefaultKTVSetting.Language, "zh-hans", StringComparison.InvariantCultureIgnoreCase))
            {
               configs.DefaultKTVSetting.Language = "zh-cn";
               configChanged = true;
            }

            if (configs.DateRecordedFormats == null)
            {
               configs.DateRecordedFormats = new Dictionary<string, string[]>(StringComparer.InvariantCultureIgnoreCase);
               configs.DateRecordedFormats.Add("Canon", new string[] { "yyyyMMddhhmmss", "20100531152416" });
               configs.SelectedRecordingDevice = "Canon";
            }

            if (configs.LRCFontSize == 0)
            {
               configs.LRCFontSize = 18;
               configs.LRCFontName = "Microsoft Sans Serif";
               configs.LRCFontColor = "Gold";
               configs.LRCBackgroundOpacity = 0.5;
               configs.LRCBackgroundImage = @"Images\background.jpg";
               configChanged = true;
            }

            if (configs.MPlayerFontSize == 0)
            {
               configs.MPlayerFontSize = 16;
               configs.MPlayerFontName = "Microsoft Sans Serif";
               configs.MPlayerFontBold = true;
               configs.MPlayerFontColor = "Gold";
               configs.MPlayerMessageLocation = 0;
               configs.MPlayerMessageDuration = 5;
               configs.MPlayerShortMessageDuration = 3;
               configChanged = true;
            }

            if (configs.MPlayerMessageDuration == 0)
            {
               configs.MPlayerMessageDuration = 5;
               configChanged = true;
            }

            if (configs.MPlayerShortMessageDuration == 0)
            {
               configs.MPlayerShortMessageDuration = 3;
               configChanged = true;
            }

            if (configs.MaxSearchResultsNum == 0)
            {
               configs.MaxSearchResultsNum = 100;
               configChanged = true;
            }

            if (configs.MaxSearchResultsPerPage == 0)
            {
               configs.MaxSearchResultsPerPage = 20;
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.AirRemoteHost))
            {
               configs.AirRemoteHost = Environment.MachineName;
               configChanged = true;
            }

            if (configs.AirRemotePort == 0)
            {
               configs.AirRemotePort = 33578;
               configChanged = true;
            }

            if (configs.SmartRemotePort == 0)
            {
               configs.SmartRemotePort = 33579;
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.SmartRemoteHost))
            {
               configs.SmartRemoteHost = Environment.MachineName;
               configChanged = true;
            }

            if (configs.StreamPlayHostPort == 0)
            {
               configs.StreamPlayHostPort = 33515;
               configChanged = true;
            }

            if (configs.StreamPlayLocalPort == 0)
            {
               configs.StreamPlayLocalPort = 8090;
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.StreamPlayLocalHost))
            {
               configs.StreamPlayLocalHost = Environment.MachineName;
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.AirRemoteHost))
            {
               configs.AirRemoteHost = Environment.MachineName;
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.SelectedPlayer))
            {
               configs.SelectedPlayer = Path.Combine(@"MPlayer", "MPlayer.exe");
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.MyDatabaseLocation))
            {
               configs.MyDatabaseLocation = Path.Combine(@"data", "MyOkeDB.sdf");
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.MasterDatabaseLocation))
            {
               configs.MasterDatabaseLocation = Path.Combine(@"data", "MasterOkeDB.sdf");
               configChanged = true;
            }

            if (!configs.IsAirRemoteClient &&
               configs.MyDatabaseLocation.EndsWith(@"airremote\myokedb.sdf", StringComparison.InvariantCultureIgnoreCase))
            {
               configs.MyDatabaseLocation = Path.Combine(@"data", "MyOkeDB.sdf");
               configChanged = true;
            }

            if (configs.OpennedPorts == null)
            {
               configs.OpennedPorts = new List<int>();
               configChanged = true;
            }

            if (configs.CaptureSettings == null)
            {
               configs.CaptureSettings = new CaptureSettings();
               configChanged = true;
            }

            if (string.IsNullOrEmpty(configs.UITheme))
            {
               configs.UITheme = "ExpressionDark";
               configChanged = true;
            }

            if (!configs.ShowSearchOptionTextConfigured)
            {
               configs.ShowSearchOptionText = true;
               configs.ShowSearchOptionTextConfigured = true;
               configChanged = true;
            }

            if (configs.MPlayerAudioDevices == null)
            {
               configs.MPlayerAudioDevices = new Dictionary<int, string>();
               configChanged = true;
            }

            if (configs.MPlayerSoftVolumeMax == 0)
            {
               configs.MPlayerSoftVolumeMax = 110;
               configChanged = true;
            }

            if (!configs.MPlayerDisableOSD)
            {
               configs.MPlayerDisableOSD = true;
               configChanged = true;
            }            

            if (configChanged)
               configs.Save();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            throw;
         }
         return configs;
      }

      public void LoadDefaultSetting()
      {
         PlayMode = PlayMode.Karaoke;

         KTVFolders = new List<Folder>();

         SelectedPlayer = Path.Combine(@"MPlayer", "MPlayer.exe");

         MyDatabaseLocation = Path.Combine(@"data", "MyOkeDB.sdf");
         MasterDatabaseLocation = Path.Combine(@"data", "MasterOkeDB.sdf");

         MediaFileExtensions = new List<string>();
         MediaFileExtensions.Add("mpg");
         MediaFileExtensions.Add("avi");
         MediaFileExtensions.Add("rmvb");
         MediaFileExtensions.Add("rm");
         MediaFileExtensions.Add("wmv");
         MediaFileExtensions.Add("dat");
         MediaFileExtensions.Add("mkv");
         MediaFileExtensions.Add("mp3");
         MediaFileExtensions.Add("mp4");
         MediaFileExtensions.Add("wma");

         MediaFileExtensions.Add("mid");
         MediaFileExtensions.Add("kar");
         MediaFileExtensions.Add("zip");

         ShowUncopiedKTV = false;

         EnableVirtualKeyboard = false;

         DefaultOkerID = Guid.Empty;

         //get locale
         string language = GetSystemDefaultLocaleNameInEnglish();
         if (string.Equals(language, "zh-cn", StringComparison.InvariantCultureIgnoreCase))
            CultureInfo = "zh-hans";
         else if (language.ToUpperInvariant().StartsWith("ZH-"))
         {
            CultureInfo = "zh-HANT";
            //MasterDatabaseLocation = @"data\MasterOkeDB_zh-hant.sdf";
            //if (!File.Exists(MasterDatabaseLocation))
            //{
            //   MasterDatabaseLocation = System.IO.Path.Combine("data", "masterokedb.sdf");
            //}
         }
         else
         {
            if (language.Length < 2)
               CultureInfo = "en";
            else
            {
               string cultureName = language.Substring(0, 2).ToLowerInvariant();
               switch (cultureName)
               {
                  case "es":
                     CultureInfo = "es-MX";
                     break;
                  case "id":
                     CultureInfo = "id-ID";
                     break;
                  case "ja":
                     CultureInfo = "ja-JP";
                     break;
                  case "ko":
                     CultureInfo = "ko-KR";
                     break;
                  case "ru":
                     CultureInfo = "ru-RU";
                     break;
                  case "vi":
                     CultureInfo = "vi-VN";
                     break;
                  case "th":
                     CultureInfo = "th-TH";
                     break;
                  default:
                     CultureInfo = "en";
                     break;
               }
            }
         }

         if (CultureInfo.StartsWith("zh-"))
            ShowControlButtonText = true;

         //do not fullscreen at playback start up
         AutoMaxPlayer = DisplayOption.None;

         AutoMaxMainUI = DisplayOption.None;
         IsAutoStart = false;

         AutoDisableMIC = false;

         ShowMediaClipSelection = true;

         ShowMyPerformanceSelection = true;

         EmbeddedPlayerFormat = @"vhttp://flash-mp3-player.net/medias/player_mp3_maxi.swf?width=400&volume=100&showstop=1&showvolume=1&showloading=always&loop=1&bgcolor1=80ffff&autoload=0&mp3={0}";

         DefaultMixerSetting = new MixerSetting();

         TempFolder = "temp";

         EnableHttpServer = true;
         HttpPort = 8080;

         UseListBoxInQuickSearch = false;
         HideKTVDateCreatedCol = false;
         HideKTVDateLastHitCol = false;
         HideKTVHitCountCol = false;

         NotDelayGetMediaDetail = false;

         EnableShareDBUpdate = true;
         ShareDBUpdateQuestioned = false;
         IgnoreDBUpdateInChinese = false;

         LastMasterDBUpdateID = -1;

         RecordedKTVFolder = "Record";

         SoundEffectVolume = 50;

         SearchType = SearchType.KTVQuickSearch;

         UseClassicUI = false;
         UITheme = "ExpressionDark";

         BitRate = 128;

         AudioFilterSettings = new Dictionary<string, AudioFilterSetting>(StringComparer.CurrentCultureIgnoreCase);

         DefaultKTVSetting = new DefaultKTVSetting();

         DateRecordedFormats = new Dictionary<string, string[]>(StringComparer.InvariantCultureIgnoreCase);
         DateRecordedFormats.Add("Canon", new string[] { "yyyyMMddhhmmss", "20100531152416" });
         SelectedRecordingDevice = "Canon";

         IsWindowMaximized = false;

         OriginalAudioVolume = 0;

         WebPageHeight = 240;
         WebPageWidth = 200;
         ItemsPerPage = 50;

         EnableMultiThread = true;

         ShareKTVPickHistory = true;
         ShareKTVPickHistoryQuestioned = false;

         MPlayerFontSize = 16;
         MPlayerFontName = "Microsoft Sans Serif";
         MPlayerFontBold = true;
         MPlayerFontColor = "Gold";
         MPlayerMessageLocation = 0;
         MPlayerMessageDuration = 5;
         MPlayerShortMessageDuration = 3;

         MPlayerUseDirectX = false;
         if (Environment.OSVersion.Version.Major == 5)
         {
            MPlayerUseDirectX = true;
            if (Environment.ProcessorCount == 1)
            {
               MPlayerEnableFrameDrop = true;
            }
            MPlayerDisableLoopFilter = true;
            MPlayerAutoAdjustVideoAdapter = true;
         }

         IsRecordingFuncDetailWarned = false;

         DBUpgradeTried = 0;

         if (Environment.ProcessorCount <= 2)
         {
            IsPreferPerformance = true;           
         }
         else
            IsPreferPerformance = false;

         if (Environment.ProcessorCount == 1)
         {
            MPlayerUseEmbeddedFonts = false;
            MPlayerEnableSubtitle = false;
            DisableSmoothAudioSwitch = true;
         }

         AirRemoteHost = Environment.MachineName;
         AirRemotePort = 33578;

         SmartRemoteHost = Environment.MachineName;
         SmartRemotePort = 33579;

         UseStreamPlayServer = false;
         StreamPlayHostPort = 33515;
         StreamPlayLocalHost = Environment.MachineName;
         StreamPlayLocalPort = 8090;

         if (Environment.OSVersion.Version.Major == 5 &&
             System.Windows.Forms.Screen.AllScreens.Length == 1)
         {
            MPlayerUseDirectX = true;
         }

         SoundVolume = 50;

         _mplayerUseSelectedAudioDevice = false;
         MPlayerSelectedAudioDevice = 0;
         MPlayerAudioDevices = new Dictionary<int, string>();
         MPlayerSoftVolumeMax = 110;
         _mplayerUseSoftVolume = true;

         HideSearchHistory = true;

         MediaPlayerVersionWarned = false;

         UseMPlayer2 = false;

         AutoPostFacebookAfterSongUploaded = true;

         FontSize = 18;
      }

      public void Save()
      {
         lock (this)
         {
            try
            {
               bool? backDisableSmoothAudioSwitch = null;
               if (IsAirRemoteSetting && DisableSmoothAudioSwitch != DisableSmoothAudioSwitchLocal)
                  this.DisableSmoothAudioSwitch = DisableSmoothAudioSwitchLocal;

               string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Data", "settings.xml"));
                  //IsAirRemoteSetting ? "AirRemote" : "Data", "settings.xml"));//+ OkeOke.Common.Properties.Resources.N_ConfigFile
               string dir = Path.GetDirectoryName(file);
               if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                  Directory.CreateDirectory(dir);
               using (FileStream fstream = new FileStream(file, FileMode.Create, FileAccess.Write))
               {
                  List<Type> knowTypes = new List<Type>();
                  knowTypes.Add(typeof(Folder));
                  DataContractSerializer serializer = new DataContractSerializer(typeof(Configuration), knowTypes);
                  serializer.WriteObject(fstream, this);
               }

               if (backDisableSmoothAudioSwitch.HasValue)
                  this.DisableSmoothAudioSwitch = backDisableSmoothAudioSwitch.Value;
            }
            catch (Exception ex)
            {
               ExceptionHandler.HandleException(ex);
            }
         }
      }

      public void OnShowMediaClipSelectionChanged()
      {
         if (ShowMediaClipSelectionChanged != null)
            ShowMediaClipSelectionChanged(this, null);
      }

      public void OnShowMyPerformanceSelectionChanged()
      {
         if (ShowMyPerformanceSelectionChanged != null)
            ShowMyPerformanceSelectionChanged(this, null);
      }

      public void OnVKeyboardVisibilityChanged()
      {
         if (VKeyboardVisibilityChanged != null)
            VKeyboardVisibilityChanged(this, null);
      }

      public void OnPlayModeChanged()
      {
         if (PlayModeChanged != null)
            PlayModeChanged(this, null);
      }

      public void OnIntegratedPlayerVisibilityChanged()
      {
         if (IntegratedPlayerVisibilityChanged != null)
         {
            IntegratedPlayerVisibilityChanged(this, null);
         }
      }

      public void OnEnablePreviewPlayerChanged()
      {
         if (EnablePreviewPlayerChanged != null)
         {
            EnablePreviewPlayerChanged(this, null);
         }
      }

      // The name of a country or region in English
      public static int LOCALE_SENGLISHCOUNTRYNAME = 0x1002;
      public static int LOCALE_SENGLISHLANGUAGENAME = 0x1001;
      public static int LOCALE_SNAME = 0x5c;

      // Use COM interop to call the Win32 API GetLocalInfo.
      [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
      public static extern int GetLocaleInfo(
         // The locale identifier.
         int Locale,
         // The information type.
         int LCType,
         //data
         StringBuilder lpLCData,
         // The buffer size.
         int cchData
       );

      // Use COM interop to call the Win32 API GetLocalInfo.
      [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
      public static extern int GetSystemDefaultLocaleName(
         StringBuilder lpLCData,
         // The buffer size.
         int cchData
       );

      public String GetLocaleInfoInEnglish(int LCType)
      {
         int size = GetLocaleInfo(System.Globalization.CultureInfo.CurrentCulture.LCID, LCType, null, 0);
         //String str = new String(' ', size);
         //int err = GetLocaleInfo(ci.LCID, LOCALE_SENGCOUNTRY, str, size);
         StringBuilder str = new StringBuilder(size);
         int err = GetLocaleInfo(System.Globalization.CultureInfo.CurrentCulture.LCID, LCType, str, size);
         // If the string is not empty, GetLocaleInfo succeeded.
         // It will succeed regardless of whether ci represents
         // a neutral or specific culture.
         if (err != 0)
            return str.ToString();
         else
            return String.Empty;
      }

      // Use COM interop to call the Win32 API GetLocalInfo.
      [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
      public static extern int GetSystemDefaultLCID(
       );

      public static String GetSystemDefaultLocaleNameInEnglish()
      {
         if (Environment.OSVersion.Version.Major >= 6)
         {
            try
            {
               StringBuilder str = new StringBuilder(200);
               int err = GetSystemDefaultLocaleName(str, 200);
               if (err != 0)
                  return str.ToString();
               else
                  return string.Empty;
            }
            catch
            {
            }
         }
         else
         {
            try
            {

               StringBuilder str = new StringBuilder(100);
               int lcid = GetSystemDefaultLCID();
               switch (lcid)
               {
                  case 2052: return "zh-cn";
                  case 3076: return "zh-hk";
                  case 5124: return "zh-hk";
                  case 1028: return "zh-hk";
                  default: return new CultureInfo(lcid).Name;
               }
            }
            catch { }
         }
         return "en";
      }
#endif

      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      protected void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
#if !SILVERLIGHT
            //dispatcher only works for wpf, not winform
            Dispatcher currentDispatcher = null;
            DispatcherObject dispatcherInvoker = handler.Target as DispatcherObject;

            if (dispatcherInvoker != null)
            {
               currentDispatcher = dispatcherInvoker.Dispatcher;

               if (currentDispatcher.Thread.ManagedThreadId != System.Threading.Thread.CurrentThread.ManagedThreadId)
               {
                  currentDispatcher.BeginInvoke(handler, this, new PropertyChangedEventArgs(name));
                  return;
               }
            }
#endif
            handler(this, new PropertyChangedEventArgs(name));
         }
      }

      #endregion

      public object Clone()
      {
         Configuration config = this.MemberwiseClone() as Configuration;
         config.CaptureSettings = this.CaptureSettings.Clone() as CaptureSettings;
         return config;
      }
   }

   [DataContract]
   public class WindowLayout
   {
      [DataMember]
      public Point Location { get; set; } 

      [DataMember]
      public double Height { get; set; }

      [DataMember]
      public double Width { get; set; }

      [DataMember]
      public double MediaSelectionPanelWidth { get; set; }

      [DataMember]
      public double PlayerHeight { get; set; }

      public override bool Equals(object obj)
      {
         WindowLayout layout = obj as WindowLayout;
         if (layout == null)
            return false;

         if (layout.Location != this.Location ||
            layout.Height != this.Height ||
            layout.Width != this.Width ||
            layout.MediaSelectionPanelWidth != this.MediaSelectionPanelWidth ||
            layout.PlayerHeight != this.PlayerHeight)
            return false;

         return true;
      }

      public override int GetHashCode()
      {
         return base.GetHashCode();
      }
   }

#if !SILVERLIGHT
   [Serializable]
#endif
   [DataContract]
   public class Folder
   {
      [XmlAttribute]
      [DataMember]
      public string Path { get; set; }

      [XmlAttribute]
      [DataMember]
      public bool SubFolderIncluded { get; set; }

      public Folder()
      { }
   }

}
