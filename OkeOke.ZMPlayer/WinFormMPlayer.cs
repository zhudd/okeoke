using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Threading;
using OkeOke.ZMPlayer.Utilities;

namespace OkeOke.ZMPlayer
{
   public enum PlayerStatus { Stopped = 0, Running, Paused, Closed, Error }

   public enum ViewState { Normal = 0, CompactMode, FullScreen }

   public partial class WinFormMPlayer : Form, IPlayer
   {
      public static bool IsShuttingDown = false;

      public string N_ScanningFontPleaseWait
      {
         set
         {
            this.ExecuteAsync(delegate
            {
               _fontMessageLabel.Text = value;
            });
         }
      }

      public bool TopMostValue
      {
         get 
         {
            bool topmost = false;
            this.Execute(delegate
            {
               topmost = this.TopMost;
            });
            return topmost;
         }
         set
         {
            this.ExecuteAsync(delegate
            {
               this.TopMost = value;
            });
         }
      }

      #region events / event handler
      public event EventHandler OnPlayerStarted;
      public event EventHandler OnPlayerStopped;
      public event EventHandler OnPlayerPausedChanged;
      public event EventHandler OnMuteOnChanged;

      public event EventHandler OnPlayerFullScreenChanged;
      public event EventHandler<PositionEventArgs> OnCurrentReplayPositionChanged;
      public event EventHandler OnVideSizeUpdated;
      public event EventHandler OnMediaLengthUpdated;
      public event EventHandler OnVolumeChanged;

      public event EventHandler OnLocaleWarning;
      public event EventHandler OnDirect3dFailureWarning;

      public event EventHandler OnNextPlayItemAlert;

      public event EventHandler OnMouseInUpperScreen;

      public event EventHandler OnClosePreview;

      public event EventHandler<AudioTrackEventArg> OnAudioTrackMismatchWarning;

      public new event KeyEventHandler OnKeyUp;
      #endregion

      #region fields, properties

      private object _cursorSyncObject = "";

      public AudioChannel? SelectedChannel { get; set; }

      public int? SelectedTrack { get; set; }

      /// <summary>
      /// add karaoke audio filter if it's true
      /// </summary>
      public bool VoiceRemoval { get; set; }

      /// <summary>
      /// IsKaraokeMode, used for run 2nd mplayer for original audio
      /// </summary>
      public bool IsKaraokeMode { get; set; }

      /// <summary>
      /// used for run 2nd mplayer for original audio
      /// </summary>
      public bool PlayOriginalIn2ndMplayer { get; set; }

      public string MediaFile { get; private set; }
      public string ExtraAudioFile { get; private set; }

      public MediaInfo MediaInfo { get; private set; }

      public double Volume { get { return tbrVolume.Value; } }

      public bool MuteOn
      {
         get { return _muteOn; }
         set
         {
            _muteOn = value;
            this.Execute(delegate
            {
               if (_muteOn)
               {
                  BTN_Mute_On.BringToFront();
               }
               else
               {
                  btnMuteOff.BringToFront();
               }
            });
         }
      }
      private bool _muteOn = false;

      public double OriginalAudioVolume
      {
         get { return _originalAudioVolume; }
         set
         {
            _originalAudioVolume = value;
            this.Execute(delegate
            {
               if (_mPlayer != null && !_mPlayer.HasExited)
               {
                  if (_mPlayer4Audio != null && !_mPlayer4Audio.HasExited)
                  {
                     _mPlayer4Audio.OriginalAudioVolume = value;
                     if (!this.IsMuted)
                     {
                        //_mPlayer4Audio.SetVolume(value * this.Volume / 100);
                        //_mPlayer.SetVolume((1 - value / 100) * this.Volume);

                        SetPlayerVolume(_mPlayer, (1 - value / 100) * this.Volume);
                        SetPlayerVolume(_mPlayer4Audio, value * this.Volume / 100);
                     }
                  }
               }
            });
         }
      }private double _originalAudioVolume = 0;

      public bool Paused { get; private set; }

      public bool Started { get; private set; }

      public bool Stopped { get; private set; }

      public bool IsMuted { get; set; }

      public bool IsPlayingRemote { get; set; }

      public bool IsPlayingOriginal { get; set; }

      public double Duration
      {
         get
         {
            double duration = 0;
            this.Execute(delegate { duration = trackPosition.Maximum; });
            return duration;
         }
      }

      public ViewState PlayerViewState
      {
         get { return _currentView; }
         set
         {
            this.ExecuteAsync(delegate
            {
               SetPlayerViewState(value);
            });
         }
      } private ViewState _currentView;

      public bool ShowControl
      {
         get { return _showControl; }
         set
         {
            if (_showControl != value)
            {
               this.Execute(delegate
               {
                  _showControl = value;
                  pnlControl.Visible = _showControl;
                  ResizeForm();
               });
            }
         }
      } private bool _showControl = true;

      /// <summary>
      /// Multiplier for the video size, 0: customer size; 1: original size; 2: double of original size
      /// </summary>
      public int VideoSizeMultiplier
      {
         get { return _videoSizeMultiplier; }
         set
         {
            this.Execute(delegate
            {
               switch (value)
               {
                  case 0:
                     _videoSizeMultiplier = value;
                     ResizeVideo();
                     break;
                  case 1:
                     _videoSizeMultiplier = value;
                     ResizeVideo();
                     break;
                  case 2:
                     _videoSizeMultiplier = value;
                     ResizeVideo();
                     break;
                  default:
                     throw (new NotImplementedException());
               }
            });
         }
      }private int _videoSizeMultiplier;

      public PlayerStatus Status
      {
         get
         {
            PlayerStatus status = PlayerStatus.Stopped;
            if (!this.IsDisposed)
            {
               this.Execute(delegate
               {
                  try
                  {
                     status = GetPlayerStatus();
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                     status = PlayerStatus.Closed;
                  }
               });
            }

            return status;
         }
      }

      private PlayerStatus GetPlayerStatus()
      {
         if (_useMediaPlayer)
         {
            if (_mediaPlayerPlaying)
               return PlayerStatus.Running;
            else
               return PlayerStatus.Paused;
         }
         else
         {
            if (_mPlayer == null)
            { return PlayerStatus.Closed; }
            else if (_mPlayer.HasExited)
            {
               return PlayerStatus.Closed;
            }
            else if (_mPlayer.Paused)
            {
               return PlayerStatus.Paused;
            }
            else
            {
               return PlayerStatus.Running;
            }
         }
      }

      /// <summary>
      /// used by main UI thread, performance reason.
      /// </summary>
      public double CachedCurrentReplayPosition;

      public double CurrentReplayPosition
      {
         private get
         {
            double position = 0;
            this.Execute(delegate
            {
               if (_useMediaPlayer)
               {
                  position = _mediaPlayer.Position.TotalSeconds;
               }
               else
               {
                  if (_mPlayer != null)
                     position = _mPlayer.CurrentReplayPosition;
                  else
                     position = 0;
               }
            });
            return position;
         }
         set
         {
            if (_mPlayer != null)
               _mPlayer.CurrentReplayPosition = value;
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.CurrentReplayPosition = value;
         }
      }

      public double MaxReplayPosition
      {
         get
         {
            double max = 0;

            try
            {
               if (!this.IsDisposed)
               {
                  this.Execute(delegate
                  {
                     try
                     {
                        max = trackPosition.Maximum;
                     }
                     catch { }
                  });
               }
            }
            catch { }

            return max;
         }
      }

      public bool Resizable
      {
         set
         {
            if (!this.IsDisposed)
            {
               this.Execute(delegate
               {
                  try
                  {
                     if (!value)
                        this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide;
                     else
                        this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Auto;
                  }
                  catch { }
               });
            }
         }
      }

      public AudioFilters AudioFilters { get; set; }

      public bool StandaloneMode
      {
         get { return _standaloneMode; }
         set { _standaloneMode = value; }
      }
      private bool _standaloneMode = false;

      public bool IsIntegrated
      {
         get { return _isIntegrated; }
         set
         {
            _isIntegrated = value;
            this.Execute(delegate
            {
            //this.FormBorderStyle = value ? System.Windows.Forms.FormBorderStyle.FixedSingle : 
               //System.Windows.Forms.FormBorderStyle.None;
            if (!IsPreviewPlayer)
            {
               pnlControl.Visible = !_isIntegrated;
               _showControl = pnlControl.Visible;
            }
            else
            {
               List<Control> controls = new List<Control>();
               foreach (Control control in pnlControl.Controls)
               {
                  if (control != null && control != trackPosition)
                  {
                     controls.Add(control);
                     //control.Visible = false;
                     //Console.WriteLine(control.GetType().ToString());
                  }
               }
               controls.ForEach((c) => pnlControl.Controls.Remove(c));
               pnlControl.Controls.Add(btnClosePreview);
               btnClosePreview.Visible = true;
               btnClosePreview.Height = trackPosition.Height;
               //btnClosePreview.Text = "X";
               btnClosePreview.BackColor = Color.Azure;

               ToolTip toolTip1 = new ToolTip();
               // Set up the delays for the ToolTip.
               toolTip1.AutoPopDelay = 5000;
               toolTip1.InitialDelay = 100;
               toolTip1.ReshowDelay = 500;
               // Force the ToolTip text to be displayed whether or not the form is active.
               toolTip1.ShowAlways = true;

               // Set up the ToolTip text for the Button and Checkbox.
               toolTip1.SetToolTip(this.btnClosePreview, "Close Preview");


               pnlControl.Height = trackPosition.Height;

               btnClosePreview.Dock = DockStyle.Right;
               //trackPosition.Anchor = AnchorStyles.Right | AnchorStyles.Top;
               trackPosition.Dock = DockStyle.Fill;
            }
            if (value)
            {
               try
               {
                  this.Resize -= new System.EventHandler(this.WinFormMPlayer_Resize);
                  this.KeyPreview = false;
                  this.KeyUp -= new KeyEventHandler(WinFormMPlayer_KeyUp);

                  this.pnlMask.MouseDoubleClick -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDoubleClick);
                  this.pnlMask.MouseDown -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDown);
                  this.pnlMask.MouseMove -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseMove);
                  this.pnlMask.MouseUp -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseUp);

                  //this.pnlPlayer.MouseClick -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseClick);
                  this.pnlPlayer.MouseDoubleClick -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDoubleClick);
                  this.pnlPlayer.MouseDown -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseDown);
                  this.pnlPlayer.MouseMove -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseMove);
                  this.pnlPlayer.MouseUp -= new System.Windows.Forms.MouseEventHandler(this.pnlPlayer_MouseUp);

                  pnlLeft.MouseDown -= new MouseEventHandler(pnlPlayer_MouseDown);
                  pnlLeft.MouseMove -= new MouseEventHandler(pnlPlayer_MouseMove);
                  pnlFill.MouseDown -= new MouseEventHandler(pnlPlayer_MouseDown);
                  pnlFill.MouseMove -= new MouseEventHandler(pnlPlayer_MouseMove);
                  pnlRight.MouseDown -= new MouseEventHandler(pnlPlayer_MouseDown);
                  pnlRight.MouseMove -= new MouseEventHandler(pnlPlayer_MouseMove);

                  pbxCdgViewer.MouseDoubleClick -= new MouseEventHandler(pnlPlayer_MouseDoubleClick);
                  pbxCdgViewer.MouseDown -= new MouseEventHandler(pnlPlayer_MouseDown);
                  pbxCdgViewer.MouseUp -= new MouseEventHandler(pnlPlayer_MouseUp);
                  pbxCdgViewer.MouseMove -= new MouseEventHandler(pnlPlayer_MouseMove);
                  pbxCdgViewer.MouseClick -= new MouseEventHandler(pnlPlayer_MouseClick);
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }            
            }
            });
         }
      }
      private bool _isIntegrated = false;

      public bool IsPreviewPlayer = false;

      public bool DisableSmoothAudioSwitch { get; set; }

      /// <summary>
      /// use .Net MediaPlayer, instead of mplayer (used for playing midi file)
      /// </summary>
      public bool UseMediaPlayer
      {
         get { return _useMediaPlayer; }
      }
      private bool _useMediaPlayer = false;

      /// <summary>
      /// used for playing midi file
      /// </summary>
      private System.Windows.Media.MediaPlayer _mediaPlayer;

      /// <summary>
      /// used for playing midi file
      /// </summary>
      private double _mediaPlayerVolume;

      /// <summary>
      /// used for playing midi file
      /// </summary>
      private bool _mediaPlayerPlaying = false;

      /// <summary>
      /// used for playing midi file
      /// </summary>
      private System.Windows.Forms.Timer _durationTimer;

      /// <summary>
      /// used for showing cdg file
      /// </summary>
      private System.Windows.Forms.Timer _cdgTimer;

      /// <summary>
      /// used for playing midi file
      /// </summary>
      private Stopwatch _durationStopWatch;

      private CDGFile _cdgFile;

      /// <summary>
      /// last value whe OnCurrentReplayPositionChanged event is raised
      /// </summary>
      private double _lastRelayPosition = -1;

      /// <summary>
      /// last value whe lblCurrentTime is changed
      /// </summary>
      private double _lastRelayPositionText = 0;
      #endregion

      #region private fields
      private string _appDirectory;
      
      private bool _mouseDown = false;
      private bool _mouseMoved = false;
      private Point _distanceFormMouse;
      private Stopwatch _mouseDownWatch = new Stopwatch();
      private bool _codeMakingResize = false;
      private bool _FormTransparentInit = false;

      private string _colorKey = string.Empty;

      private Label _messageLabel = new Label();


      private Label _fontScanningLabel = new Label();
      private Label _fontMessageLabel = new Label();

      private ConsoleMPlayer _mPlayer;

      private ConsoleMPlayer _mPlayer4Audio;

      private VolumeFader _volumeFader;
      private VolumeFader _volumeFader4Audio;

      private bool _isGlassSupported = false;
      private bool _gotCoreHandle = false;
      private Form FormTransparent = new Form();

      private bool _isWindows7 = false;

      /// <summary>
      /// flag if _mplayer4Audio is synced, the flag is reset at every restart
      /// </summary>
      private bool _originalAudioSynced = false;

      private int _originalAudioSyncCount = 0;

      private System.Timers.Timer _hideMessageTimer = new System.Timers.Timer(3000);

      #endregion

      #region ctors
      private string _fileToBePlayed = null;
      public WinFormMPlayer(bool standaloneMode, params string[] args)
      {
         _standaloneMode = standaloneMode;

         DefaultCtor(SettingAccessor.Setting.MPlayerPath, AppDomain.CurrentDomain.BaseDirectory);

         _videoSizeMultiplier = 1;

         if (args != null &&
            args.Length == 1 &&
            File.Exists(args[0]))
         {
            _fileToBePlayed = args[0];
            //MediaInfo info = new MediaInfo() { Path = args[0] };
            //this.Play(args[0], info);
         }
      }

      void WinFormMPlayer_Load(object sender, EventArgs e)
      {
         if (_standaloneMode && 
            !string.IsNullOrEmpty(_fileToBePlayed))
         {
            MediaInfo info = new MediaInfo() { Path = _fileToBePlayed };
            this.Play(_fileToBePlayed, info);
            _fileToBePlayed = null;
         }

         _mediaPlayer.MediaEnded += new EventHandler(_mediaPlayer_MediaEnded);
         _mediaPlayer.MediaFailed += new EventHandler<System.Windows.Media.ExceptionEventArgs>(_mediaPlayer_MediaFailed);
      }

      public WinFormMPlayer(string mPlayerPath, string appDirectory, bool isPlayingRemote = false)
      {
         IsPlayingRemote = isPlayingRemote;
         DefaultCtor(mPlayerPath, appDirectory);
      }

      public void DefaultCtor(string mPlayerPath, string appDirectory)
      {
         InitializeComponent();

         SettingAccessor.Setting.MPlayerPath = mPlayerPath;
         _appDirectory = appDirectory;

         _currentView = ViewState.Normal;

         if (Environment.OSVersion.Version.Major < 6)
         {
            //W98 reports 4
            //MessageBox.Show(Environment.OSVersion.Version.Major.ToString());
         }
         else
         {
            //MessageBox.Show(Environment.OSVersion.Version.Major.ToString());
            //_isGlassSupported = Api.DwmIsCompositionEnabled();

            if (Environment.OSVersion.Version.Major == 6 &&
                Environment.OSVersion.Version.Minor == 1)
            {
               _isWindows7 = true;
            }
         }

         pnlLeft.MouseDown += new MouseEventHandler(pnlPlayer_MouseDown);
         pnlLeft.MouseMove += new MouseEventHandler(pnlPlayer_MouseMove);
         pnlFill.MouseDown += new MouseEventHandler(pnlPlayer_MouseDown);
         pnlFill.MouseMove += new MouseEventHandler(pnlPlayer_MouseMove);
         pnlRight.MouseDown += new MouseEventHandler(pnlPlayer_MouseDown);
         pnlRight.MouseMove += new MouseEventHandler(pnlPlayer_MouseMove);

         AudioFilters = new AudioFilters();

         BuildConsoleMPlayer();
         
         this.KeyPreview = true;
         this.KeyUp += new KeyEventHandler(WinFormMPlayer_KeyUp);

         this.AutoScaleBaseSize = new Size(5, 13);

         trackPosition.Value = 0;

         tbrVolume.Value = SettingAccessor.Setting.Volume;

         #region message label _messageLabel
         this.Controls.Add(_messageLabel);

         UpdateMessageControl();

         _messageLabel.BackColor = Color.Transparent;
         _messageLabel.AutoSize = true;
         #endregion

         #region message label  _fontMessageLabel
         this.Controls.Add(_fontMessageLabel);

         try
         {
            _fontMessageLabel.Font = new Font(SettingAccessor.Setting.FontName,
                  SettingAccessor.Setting.FontSize, FontStyle.Regular);
         }
         catch
         {
            _fontMessageLabel.Font = new Font(_fontMessageLabel.Font.FontFamily, 16, FontStyle.Regular);
         }
         _fontMessageLabel.ForeColor = Color.Gold;

         _fontMessageLabel.BackColor = Color.Transparent;
         _fontMessageLabel.AutoSize = true;
         _fontMessageLabel.Visible = false;
         _fontMessageLabel.MaximumSize = new Size(this.Width, 0);
         _fontMessageLabel.Location = new Point(40, this.Height / 2 - SettingAccessor.Setting.FontSize);
         _fontMessageLabel.Text = "MPlayer is scanning system font, please wait...";
         #endregion

         #region message label _fontScanningLabel
         this.Controls.Add(_fontScanningLabel);

         try
         {
            _fontScanningLabel.Font = new Font(SettingAccessor.Setting.FontName,
                  SettingAccessor.Setting.FontSize - 4, FontStyle.Regular);
         }
         catch
         {
            _fontScanningLabel.Font = new Font(_fontScanningLabel.Font.FontFamily, 12, FontStyle.Regular);
         }
         _fontScanningLabel.ForeColor = Color.Gold;

         _fontScanningLabel.BackColor = Color.Transparent;
         _fontScanningLabel.AutoSize = true;
         _fontScanningLabel.Visible = false;
         _fontScanningLabel.MaximumSize = new Size(this.Width, 0);
         _fontScanningLabel.Location = new Point(40, this.Height / 2 + 10);
         _fontScanningLabel.Text = "Scanning file... ";
         #endregion

         _hideMessageTimer.AutoReset = false;
         _hideMessageTimer.Elapsed += new System.Timers.ElapsedEventHandler(_hideMessageTimer_Elapsed);

         if (!this.IsPlayingRemote)
         {
            try
            {
               this.AllowDrop = true;
               this.DragEnter += new DragEventHandler(WinFormMPlayer_DragEnter);
               this.DragLeave += new EventHandler(WinFormMPlayer_DragLeave);
               this.DragDrop += new DragEventHandler(WinFormMPlayer_DragDrop);
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }

         this.MouseMove += new MouseEventHandler(WinFormMPlayer_MouseMove);
         this.pnlMask.MouseMove += new MouseEventHandler(WinFormMPlayer_MouseMove);
         this.pnlPlayer.MouseMove += new MouseEventHandler(WinFormMPlayer_MouseMove);
         this.LostFocus += new EventHandler(WinFormMPlayer_LostFocus);

         //_lrcViewer = new LRCViewer();
         //_lrcViewer.Background = System.Windows.Media.Brushes.Transparent;
         //_lrcViewer.Foreground = System.Windows.Media.Brushes.WhiteSmoke;
         //elementHost.Child = _lrcViewer;
         //this.pnlPlayer.Controls.Add(this.elementHost);

         lrcViewer1.Player = this;

         _mediaPlayer = new System.Windows.Media.MediaPlayer();
         
         _durationTimer = new System.Windows.Forms.Timer();
         _durationTimer.Interval = 250;
         _durationTimer.Tick += new EventHandler(_durationTimer_Tick);

         _cdgTimer = new System.Windows.Forms.Timer();
         _cdgTimer.Interval = 80;
         _cdgTimer.Tick += new EventHandler(_cdgTimer_Tick);

         _durationStopWatch = new Stopwatch();

         lrcViewer1.MouseDoubleClick += new System.Windows.Input.MouseButtonEventHandler(lrcViewer1_MouseDoubleClick);
         lrcViewer1.PreviewMouseDown += new System.Windows.Input.MouseButtonEventHandler(lrcViewer1_MouseDown);
         lrcViewer1.MouseMove += new System.Windows.Input.MouseEventHandler(lrcViewer1_MouseMove);
         lrcViewer1.MouseUp += new System.Windows.Input.MouseButtonEventHandler(lrcViewer1_MouseUp);

         pbxCdgViewer.Visible = true;
         pbxCdgViewer.BringToFront();

         pbxCdgViewer.MouseDoubleClick += new MouseEventHandler(pnlPlayer_MouseDoubleClick);
         pbxCdgViewer.MouseDown+=new MouseEventHandler(pnlPlayer_MouseDown);
         pbxCdgViewer.MouseUp += new MouseEventHandler(pnlPlayer_MouseUp);
         pbxCdgViewer.MouseMove += new MouseEventHandler(pnlPlayer_MouseMove);
         pbxCdgViewer.MouseClick += new MouseEventHandler(pnlPlayer_MouseClick);

         if (!string.IsNullOrEmpty(SettingAccessor.Setting.LRCBackgroundImage))
         {
            string bgPath = System.IO.Path.GetFullPath(SettingAccessor.Setting.LRCBackgroundImage);
            if (File.Exists(bgPath))
            {
               pnlPlayer.BackgroundImage = new Bitmap(Image.FromFile(bgPath),
                  new Size(pnlPlayer.Width, pnlPlayer.Height));
            }
         }

         this.Load += new EventHandler(WinFormMPlayer_Load);
         this.Leave += new EventHandler(WinFormMPlayer_Leave);
         this.MouseLeave += new EventHandler(WinFormMPlayer_MouseLeave);

         if (SettingAccessor.Setting.AutoHideMouse)
            timerHideCursor.Start();
      }

      void WinFormMPlayer_LostFocus(object sender, EventArgs e)
      {
         lock (_cursorSyncObject)
         {
            if (_cursorHidden)
            {
               Cursor.Show();
               _cursorHidden = false;
            }
         }
      }

      void WinFormMPlayer_MouseLeave(object sender, EventArgs e)
      {
         lock (_cursorSyncObject)
         {
            if (_cursorHidden)
            {
               Cursor.Show();
               _cursorHidden = false;
            }
         }
      }

      void WinFormMPlayer_Leave(object sender, EventArgs e)
      {
         lock (_cursorSyncObject)
         {
            if (_cursorHidden)
            {
               Cursor.Show();
               _cursorHidden = false;
            }
         }
      }

      void _cdgTimer_Tick(object sender, EventArgs e)
      {
         if (!_mediaPlayerPlaying)
            return;

         long pos = Convert.ToInt64(CurrentReplayPosition * 1000);
         _cdgFile.renderAtPosition(pos);

         pbxCdgViewer.Image = _cdgFile.RGBImage;

         Color backColor = ((Bitmap)_cdgFile.RGBImage).GetPixel(1, 1);
         if (pbxCdgViewer.BackColor != backColor)
         {
            pbxCdgViewer.BackColor = backColor;
         }

         pbxCdgViewer.Refresh();
      }

      void lrcViewer1_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
      {
         if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
         {
            MouseEventArgs args = new MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 0, 1, 1, 1);
            pnlPlayer_MouseUp(this, args);
         }
      }

      void lrcViewer1_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
      {
         if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
         {
            MouseEventArgs args = new MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 0, 1, 1, 1);
            pnlPlayer_MouseMove(this, args);
         }
      }

      void lrcViewer1_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
      {
         if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
         {
            double deltaX = MousePosition.X - this.Location.X - pnlPlayer.Location.X - elementHost1.Location.X - lrcViewer1.ActualWidth;
            if (deltaX > -28)
               return;

            MouseEventArgs args = new MouseEventArgs(System.Windows.Forms.MouseButtons.Left, 0, 1, 1, 1);
            pnlPlayer_MouseDown(this, args);
         }
      }

      void lrcViewer1_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
      {
         pnlPlayer_MouseDoubleClick(this, null);
      }

      void _durationTimer_Tick(object sender, EventArgs e)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new EventHandler(this._durationTimer_Tick),
                new object[] { sender, e });
            return;
         }

         TimeSpan span = _mediaPlayer.Position;

         lblCurrentTime.Text = string.Format("{0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);

         double totalSeconds = span.TotalSeconds;
         if (OnCurrentReplayPositionChanged != null &&
            Math.Abs(totalSeconds - _lastRelayPosition) > 0.2)
         {
            _lastRelayPosition = totalSeconds;
            CachedCurrentReplayPosition = totalSeconds;
            OnCurrentReplayPositionChanged(this, new PositionEventArgs(totalSeconds));
         }

         trackPosition.ValueChanged -= new EventHandler(trackPosition_ValueChanged);
         trackPosition.Value = totalSeconds;
         trackPosition.ValueChanged += new EventHandler(trackPosition_ValueChanged);

         if (trackPosition.Maximum - trackPosition.Value < SettingAccessor.Setting.MessageDuration &&
            !_messageLabel.Visible)
         {
            if (OnNextPlayItemAlert != null)
            {
               OnNextPlayItemAlert(this, null);
            }
         }
      }

      void _mediaPlayer_MediaFailed(object sender, System.Windows.Media.ExceptionEventArgs e)
      {
         if (e.ErrorException.Message == "Windows Media Player version 10 or later is required.")
         {
            MessageBox.Show("Windows Media Player version 10 or later is required to play midi or kar file. \nPlease try to upgrade your Windows Media Player if you want to play midi or kar file!",
               "Windows Media Player Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
         }
         
         LocalLog.WriteMessage(e.ErrorException);

         _mPlayer_PlayerStopped(this, null);
      }

      void _mediaPlayer_MediaEnded(object sender, EventArgs e)
      {
         _mPlayer_PlayerStopped(this, null);
      }

      void WinFormMPlayer_MouseMove(object sender, MouseEventArgs e)
      {
         if (this.IsIntegrated ||
            this.WindowState != FormWindowState.Maximized)
         {
            return;
         }

         if (e.Y < 50)
         {
            lock (_cursorSyncObject)
            {
               if (_cursorHidden)
               {
                  Cursor.Show();
                  _cursorHidden = false;
               }
            }

            //show main UI
            if (OnMouseInUpperScreen != null)
            {
               OnMouseInUpperScreen(this, null);
            }
         }
      }

      #endregion

      #region drag drop
      void WinFormMPlayer_DragDrop(object sender, DragEventArgs e)
      {
         try
         {
            if (_isIntegrated && 
               e.Data.GetDataPresent("OkeOke.Net.Controls.DragDataWrapper"))
            {
               string path = string.Format("{0}", e.Data.GetData("System.String"));
               if (!string.IsNullOrEmpty(path))
               {
                  Play(path);
               }
            }
            else if (e.Data.GetDataPresent("FileName"))
            {
               Play((e.Data.GetData("FileName") as string[])[0]);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         this.BackColor = Color.Black;
      }

      void WinFormMPlayer_DragLeave(object sender, EventArgs e)
      {
         this.BackColor = Color.Black;
      }

      void WinFormMPlayer_DragEnter(object sender, DragEventArgs e)
      {
         if (_isIntegrated)
         {
            if (e.Data.GetDataPresent("OkeOke.Net.Controls.DragDataWrapper"))
            {
               e.Effect = DragDropEffects.Move;
               this.BackColor = Color.DarkGray;
            }
         }
         else
         {
            if (e.Data.GetDataPresent("FileName"))
            {
               //TODO: add more check on file type
               e.Effect = DragDropEffects.Move;
               this.BackColor = Color.DarkGray;
            }
         }
      }
      #endregion

      void _hideMessageTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
      {
         try
         {
            this.BeginInvoke(new Action(() => 
            {
               if (string.IsNullOrEmpty(_messageToBeRestored))
                  _messageLabel.Hide();
               else
               {
                  _messageLabel.Text = _messageToBeRestored;
                  _messageToBeRestored = null;
                  _hideMessageTimer.Interval = _hideMessageRemain;
                  _hideMessageTimer.Start();
               }
            }));
         }
         catch { }
      }

      private void BuildConsoleMPlayer()
      {
         Random myrandom = new Random();
         int rcolorkey = myrandom.Next(1, 15);
         Color mc = System.Drawing.Color.FromArgb(((int)(((byte)(rcolorkey)))), ((int)(((byte)(rcolorkey)))), ((int)(((byte)(rcolorkey)))));
         //string scolorkey = rcolorkey.ToString() + rcolorkey.ToString() + rcolorkey.ToString();
         int icolorkey = ColorTranslator.ToWin32(mc);
         _colorKey = "0x" + ColorTranslator.ToHtml(mc).TrimStart('#');

         pnlPlayer.BackColor = ColorTranslator.FromWin32(icolorkey);

         _mPlayer = new ConsoleMPlayer(SettingAccessor.GetMPlayerPath(), _appDirectory);
         _mPlayer.VideoAdapterID = GetVideoAdapterID();
         _mPlayer.IsPlayingRemote = IsPlayingRemote;
         _mPlayer.IsPreviewPlayer = this.IsPreviewPlayer;
         _mPlayer.OnPlayerStarted += new EventHandler(_mPlayer_PlayerStarted);
         _mPlayer.OnPlayerStopped += new EventHandler(_mPlayer_PlayerStopped);
         _mPlayer.OnPlayerPausedChanged += new EventHandler(_mPlayer_PlayerPaused);
         _mPlayer.OnPlayerScanFont += new EventHandler(_mPlayer_OnPlayerScanFont);

         _mPlayer.OnCurrentReplayPositionChanged += new EventHandler<PositionEventArgs>(_mPlayer_CurrentReplayPositionChanged);
         _mPlayer.OnVideSizeUpdated += new EventHandler(_mPlayer_VideSizeUpdated);
         _mPlayer.OnMediaLengthUpdated += new EventHandler(_mPlayer_MediaLengthUpdated);

         _mPlayer.OnLocaleWarning += new EventHandler(_mPlayer_OnLocaleWarning);
         _mPlayer.OnDirect3dFailureWarning += new EventHandler(_mPlayer_OnDirect3dFailureWarning);

         _mPlayer.SelectedChannel = SelectedChannel;
         _mPlayer.SelectedTrack = SelectedTrack;
         _mPlayer.VoiceRemoval = VoiceRemoval;
         if (IsPreviewPlayer)
            _mPlayer.Volume = 0;
         else
            _mPlayer.Volume = tbrVolume.Value;

         if (DisableSmoothAudioSwitch)
         {
            _mPlayer.OriginalAudioVolume = 0;
         }

         if (_isGlassSupported)
         {
            _mPlayer.InitMPlayerArgs = SettingAccessor.Setting.VistaMPlayerArgs;
            _ApplyAudioFilters(_mPlayer);

            //gl mode for Aero (experimental)
            //mps.StartInfo.Arguments = filename + adparams + " -vo gl -dr -noborder -slave -quiet -identify -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add screenshot" + vFilters + aSoftVol + " -volstep 1" + aFilters; //,pp=a:10"; // -autoq 10"; // -colorkey " + colorkey + " -wid " + panelhandle + " <- it was after -identify, but it's not Aero compatible (because of the directx driver)
            //SDL
            //mps.StartInfo.Arguments = filename + adparams + " -vo sdl -slave -quiet -identify  -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add screenshot" + vFilters + aSoftVol + " -volstep 1" + aFilters; //,pp=a:10"; // -autoq 10"; // -colorkey " + colorkey + " -wid " + panelhandle + " <- it was after -identify, but it's not Aero compatible (because of the directx driver)

            if (!_FormTransparentInit)
            {
               //This is the trick to actually handle the mouse clicks in fullscreen mode
               this.AddOwnedForm(FormTransparent);
               FormTransparent.KeyPreview = true;
               FormTransparent.FormBorderStyle = FormBorderStyle.FixedToolWindow;
               FormTransparent.ShowIcon = false;
               FormTransparent.ShowInTaskbar = false;

               if (!_isIntegrated)
               {
                  FormTransparent.KeyUp += new KeyEventHandler(WinFormMPlayer_KeyUp);
                  FormTransparent.MouseClick += new MouseEventHandler(pnlPlayer_MouseClick);
                  FormTransparent.MouseDoubleClick += new MouseEventHandler(pnlPlayer_MouseDoubleClick);
                  FormTransparent.MouseDown += new MouseEventHandler(pnlPlayer_MouseDown);
                  FormTransparent.MouseUp += new MouseEventHandler(pnlPlayer_MouseUp);
                  FormTransparent.MouseMove += new MouseEventHandler(pnlPlayer_MouseMove);
                  //FormTransparent.MouseEnter += new EventHandler(pnlPlayer_MouseEnter);
                  //FormTransparent.MouseLeave += new EventHandler(pnlPlayer_MouseLeave);
                  //FormTransparent.PreviewKeyDown += new PreviewKeyDownEventHandler(Form1_PreviewKeyDown);
               }

               FormTransparent.Opacity = 0.01;
               FormTransparent.ControlBox = false;
               FormTransparent.Text = null;
               FormTransparent.Location = pnlPlayer.Location;
               FormTransparent.Size = pnlPlayer.Size;
               FormTransparent.AllowDrop = true;
               //FormTransparent.DragDrop += new DragEventHandler(Form1_DragDrop);
               //FormTransparent.DragEnter += new DragEventHandler(Form1_DragEnter);
               _FormTransparentInit = true;
            }
         }
         else
         {
            //-vf-add pp=fd
            //-nokeepaspect
            //_mPlayer.InitMPlayerArgs = " -vo gl -vf-add pp=hb -vf-add pp=vb  -noborder -slave -quiet -identify  -framedrop -autosync 100 -ao dsound -wid " + pnlPlayer.Handle;

            //_mPlayer.InitMPlayerArgs = " -vo gl -dr -vf-add pp=hb  -noborder -slave  -wid " + pnlPlayer.Handle;

            if (Environment.OSVersion.Version.Major == 5)
            {
               if (SettingAccessor.Setting.UseConsolePlayer)
               {
                  _mPlayer.InitMPlayerArgs = SettingAccessor.Setting.WinXPMPlayerArgs.Replace("-colorkey  {0} -wid {1}", " ");
               }
               else
               {
                  _mPlayer.InitMPlayerArgs = string.Format(SettingAccessor.Setting.WinXPMPlayerArgs, _colorKey, pnlPlayer.Handle);
               }
            }
            else
            {
               if (SettingAccessor.Setting.UseConsolePlayer)
               {
                  _mPlayer.InitMPlayerArgs = SettingAccessor.Setting.MPlayerArgs.Replace("-colorkey  {0} -wid {1}", " ");
               }
               else
               {
                  _mPlayer.InitMPlayerArgs = string.Format(SettingAccessor.Setting.MPlayerArgs, _colorKey, pnlPlayer.Handle);
               }
            }
            _ApplyAudioFilters(_mPlayer);
            //
            //"-dr -slave -quiet -identify -colorkey 0x010101  -wid 663328                        -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add screenshot,pp=a:10 -softvol -softvol-max 1000 -volstep 1 "	string

            //this.TopMost = true;
            //delay bring to top, to avoid black screen
            //pnlPlayer.BringToFront();
            //_mPlayer.InitMPlayerArgs = " -dr -slave -quiet -identify -colorkey 0x0C0C0C -wid " + pnlPlayer.Handle + " -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add screenshot,pp=a:10 -softvol -softvol-max 1000 -volstep 1 ";
            //mps.StartInfo.Arguments = filename + adparams + " -dr -slave -quiet -identify -colorkey " + colorkey + " -wid " + panelhandle + " -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add screenshot" + vFilters + aSoftVol + " -volstep 1" + aFilters; //,pp=a:10"; // -autoq 10"; 
         }

         if (_isWindows7 &&
                 _mPlayer.InitMPlayerArgs.ToLowerInvariant().Contains("-vo direct3d"))
         {
            //_mPlayer.InitMPlayerArgs = _mPlayer.InitMPlayerArgs.ToLowerInvariant().Replace("-vo direct3d", "");
         }

         if (MediaInfo != null && !DisableSmoothAudioSwitch)
         {
            if (this.IsKaraokeMode && MediaInfo.AidAcc != null)
            {
               _mPlayer.IsMuted = !((MediaInfo.AidAcc.Value < 0 && SelectedChannel != null && (int)SelectedChannel.Value == MediaInfo.AidAcc.Value) ||
                  (MediaInfo.AidAcc.Value >= 0 && SelectedTrack != null && SelectedTrack.Value == MediaInfo.AidAcc.Value));
            }
            else if (MediaInfo.AidOrg != null)
            {
               _mPlayer.IsMuted = !((MediaInfo.AidOrg.Value < 0 && SelectedChannel != null && (int)SelectedChannel.Value == MediaInfo.AidOrg.Value) ||
                  (MediaInfo.AidOrg.Value >= 0 && SelectedTrack != null && SelectedTrack.Value == MediaInfo.AidOrg.Value));
            }

            //if (MediaInfo.Note != null && 
            //   MediaInfo.Note.ToLowerInvariant().Contains("mask43") &&
            //   MediaInfo.Height.HasValue &&
            //   MediaInfo.Width.HasValue)
            //{
            //   int width = MediaInfo.Width.Value;
            //   int height = Convert.ToInt32(Math.Floor(MediaInfo.Width.Value * 3.0 * 9 / 4 / 16));
            //   int x = 0;
            //   int y = Convert.ToInt32(Math.Floor((MediaInfo.Height.Value - MediaInfo.Width.Value * 3.0 * 9 / 4 / 16) / 2));
            //   _mPlayer.InitMPlayerArgs += string.Format( " -vf crop={0}:{1}:{2}:{3} ", width, height, x, y);
            //}
         }

         _mPlayer.IsMuted |= MuteOn;

         _mPlayer.OnAudioTrackMismatchWarning += new EventHandler<AudioTrackEventArg>(_mPlayer_OnAudioTrackMismatchWarning);

         _volumeFader = new VolumeFader(_mPlayer);
      }

      void _mPlayer_OnPlayerScanFont(object sender, EventArgs e)
      {
         this.BeginInvoke(new Action(() =>
         {
            if (sender != null)
            {
               if (!_fontMessageLabel.Visible)
               {
                  //show message
                  _fontMessageLabel.Visible = true;
                  _fontMessageLabel.BringToFront();
               }

               //show sender.ToString()
               if (!_fontScanningLabel.Visible)
               {
                  _fontScanningLabel.Visible = true;
                  _fontScanningLabel.BringToFront();
               }
               _fontScanningLabel.Text = sender.ToString();
            }
            else
            {
               //hide message
               _fontScanningLabel.Visible = false;
               _fontMessageLabel.Visible = false;
            }
         }));
      }

      void _mPlayer_OnAudioTrackMismatchWarning(object sender, AudioTrackEventArg e)
      {
         this.Execute(delegate
       {
          if (OnAudioTrackMismatchWarning != null)
          {
             OnAudioTrackMismatchWarning(this, e);
          }
       });
      }

      private void BuildConsoleMPlayer4Audio()
      {
         _mPlayer4Audio = new ConsoleMPlayer(SettingAccessor.GetMPlayerPath(), _appDirectory);

         _mPlayer4Audio.OnPlayerStarted += new EventHandler(_mPlayer4Audio_OnPlayerStarted);
         _mPlayer4Audio.VoiceRemoval = false;
         _mPlayer4Audio.OriginalAudioVolume = _originalAudioVolume;
         _mPlayer4Audio.Is4OriginalAudio = true;

         _mPlayer4Audio.InitMPlayerArgs = SettingAccessor.Setting.VistaMPlayerArgs.Replace("direct3d", "null").Replace("directx", "null");
         _ApplyAudioFilters(_mPlayer4Audio);

         if (this.IsKaraokeMode && MediaInfo.AidOrg != null)
         { 
            _mPlayer4Audio.IsMuted = !((MediaInfo.AidOrg.Value < 0 && SelectedChannel != null && (int)SelectedChannel.Value == MediaInfo.AidOrg.Value) ||
               (MediaInfo.AidOrg.Value >= 0 && SelectedTrack != null && SelectedTrack.Value == MediaInfo.AidOrg.Value));
         }
         else if (MediaInfo.AidAcc != null)
         {
            _mPlayer4Audio.IsMuted = !((MediaInfo.AidAcc.Value < 0 && SelectedChannel != null && (int)SelectedChannel.Value == MediaInfo.AidAcc.Value) ||
               (MediaInfo.AidAcc.Value >= 0 && SelectedTrack != null && SelectedTrack.Value == MediaInfo.AidAcc.Value));
         }

         _volumeFader4Audio = new VolumeFader(_mPlayer4Audio);
      }

      void _mPlayer_OnLocaleWarning(object sender, EventArgs e)
      {
         this.Execute(delegate
       {
          if (OnLocaleWarning != null)
          {
             OnLocaleWarning(this, null);
          }
       });
      }

      void _mPlayer_OnDirect3dFailureWarning(object sender, EventArgs e)
      {
         this.Execute(delegate
       {
          if (OnDirect3dFailureWarning != null)
          {
             OnDirect3dFailureWarning(this, null);
          }
       });
      }      

      public void RebuildPlayerArguments()
      {
         this.Execute(delegate
         {
            if (_isGlassSupported)
            {
               _mPlayer.InitMPlayerArgs = SettingAccessor.Setting.VistaMPlayerArgs;
               _ApplyAudioFilters(_mPlayer);
            }
            else
            {
               if (SettingAccessor.Setting.UseConsolePlayer)
               {
                  _mPlayer.InitMPlayerArgs = SettingAccessor.Setting.MPlayerArgs.Replace("-colorkey  {0} -wid {1}", " ");
               }
               else
               {
                  _mPlayer.InitMPlayerArgs = string.Format(SettingAccessor.Setting.MPlayerArgs, _colorKey, pnlPlayer.Handle);
               }
               _ApplyAudioFilters(_mPlayer);
            }

            if (_isWindows7 &&
                    _mPlayer.InitMPlayerArgs.ToLowerInvariant().Contains("-vo direct3d"))
            {
               //_mPlayer.InitMPlayerArgs = _mPlayer.InitMPlayerArgs.ToLowerInvariant().Replace("-vo direct3d", "");
            }
         });
      }

      private void _ApplyAudioFilters(ConsoleMPlayer player)
      {
         if (AudioFilters == null)
            return;

         StringBuilder filterBuilder = new StringBuilder();

         if (!string.IsNullOrEmpty(AudioFilters.Equalizer))
         {
            filterBuilder.Append(string.Format("equalizer={0},", AudioFilters.Equalizer));
         }

         if (AudioFilters.Enable51Audio)
         {
            filterBuilder.Append(string.Format("sub,center,surround,"));
         }

         if (AudioFilters.PitchOffset != 0)
         {
            //_mPlayer.PitchSetting = string.Format(" -af scaletempo=speed=pitch -speed {0} ", 1 + AudioFilters.PitchOffset * 0.02);
            player.PitchSetting = string.Format(" -speed {0} ", 1 + AudioFilters.PitchOffset * 0.02);
         }
         else
         {
            player.PitchSetting = string.Empty;
         }

         if (MediaInfo != null && MediaInfo.VolumeAdjust != null)
         {
            double adjust = MediaInfo.VolumeAdjust.Value;
            //if (MediaInfo.VolumeAdjust.Value > 0)
            //{
            //   if (MediaInfo.VolumeAdjust.Value >= 10)
            //      adjust = 60;
            //   else
            //      adjust = MediaInfo.VolumeAdjust.Value * 6;
            //}
            //else
            //{
            //   if (MediaInfo.VolumeAdjust.Value <= -10)
            //      adjust = -200;
            //   else
            //      adjust = 20 * MediaInfo.VolumeAdjust.Value;
            //}
            if (MediaInfo.VolumeAdjust.Value > 0)
            {
               if (MediaInfo.VolumeAdjust.Value >= 10)
                  adjust = 10;

               adjust = 60 * adjust / 40;
            }
            else
            {
               if (MediaInfo.VolumeAdjust.Value <= -10)
                  adjust = -10;

               adjust = 20 * adjust / 8;
            }
            filterBuilder.Append(string.Format("volume={0:00.0}:0,", adjust));
         }

         string filter = filterBuilder.ToString();
         if (filter.EndsWith(","))
            filter = filter.Substring(0, filter.Length - 1);

         if (!string.IsNullOrEmpty(filter))
            //_mPlayer.InitMPlayerArgs += " -af " + filter;            
            player.InitAudioFilter = filter;

      }

      protected override void WndProc(ref Message m)
      {
         const int margin = 5;
         const int WM_NCHITTEST = 0x84;
         if (m.Msg == WM_NCHITTEST && !IsIntegrated && !SettingAccessor.Setting.IsCommercialMode)
         {
            this.DefWndProc(ref m);
            if (m.Result == new IntPtr(Api.HTCLIENT))
            {
               Point cursorPosition = new Point(Cursor.Position.X - this.Location.X, Cursor.Position.Y - this.Location.Y);
               // cursorPosition.X = cursorPosition.X - this.loca
               if (cursorPosition.X <= margin && cursorPosition.Y <= margin)
               {
                  m.Result = new IntPtr(Api.HTTOPLEFT);
               }
               else if (cursorPosition.X <= margin && cursorPosition.Y >= this.Size.Height - margin)
               {
                  m.Result = new IntPtr(Api.HTBOTTOMLEFT);
               }
               else if (cursorPosition.X >= this.Size.Width - margin && cursorPosition.Y <= margin)
               {
                  m.Result = new IntPtr(Api.HTTOPRIGHT);
               }
               else if (cursorPosition.X >= this.Size.Width - margin && cursorPosition.Y >= this.Size.Height - margin)
               {
                  m.Result = new IntPtr(Api.HTBOTTOMRIGHT);
               }
               else if (cursorPosition.X <= margin)
               {
                  m.Result = new IntPtr(Api.HTLEFT);
               }
               else if (cursorPosition.X >= this.Size.Width - margin)
               {
                  m.Result = new IntPtr(Api.HTRIGHT);
               }
               else if (cursorPosition.Y <= margin)
               {
                  m.Result = new IntPtr(Api.HTTOP);
               }
               else if (cursorPosition.Y >= this.Size.Height - margin)
               {
                  m.Result = new IntPtr(Api.HTBOTTOM);
               }
            }
            else
               base.WndProc(ref m);
         }
         else
            base.WndProc(ref m);
      }

      #region ConsoleMPlayer event handler
      void _mPlayer_PlayerPaused(object sender, EventArgs e)
      {
         this.ExecuteAsync(delegate
         {
            if (_useMediaPlayer)
            {
               TimerPosition.Enabled = !_mediaPlayerPlaying;
               Paused = !_mediaPlayerPlaying;
            }
            else
            {
               TimerPosition.Enabled = !_mPlayer.Paused;
               Paused = _mPlayer.Paused;
            }
            if (OnPlayerPausedChanged != null)
            {
               OnPlayerPausedChanged(this, e);
            }
         });
      }

      void _mPlayer_MediaLengthUpdated(object sender, EventArgs e)
      {
         this.Execute(delegate
       {
          if (trackPosition.InvokeRequired)
          {
             trackPosition.Invoke((Action)(delegate
             {
                if (_useMediaPlayer)
                   trackPosition.Maximum = _mediaPlayer.NaturalDuration.HasTimeSpan ? _mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds : 0;
                else
                   trackPosition.Maximum = _mPlayer.MediaInfo.Duration.Value;
             }));
          }
          else
          {
             if (_useMediaPlayer)
                trackPosition.Maximum = _mediaPlayer.NaturalDuration.HasTimeSpan ? _mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds : 0;
             else
                trackPosition.Maximum = _mPlayer.MediaInfo.Duration.Value;
          }

          if (OnMediaLengthUpdated != null)
          {
             OnMediaLengthUpdated(this, null);
          }
       });
      }

      void _mPlayer_VideSizeUpdated(object sender, EventArgs e)
      {
         this.Execute(delegate
       {
          if (this.InvokeRequired)
          {
             this.BeginInvoke(new EventHandler(this._mPlayer_VideSizeUpdated),
                 new object[] { sender, e });
             return;
          }

          ResizeVideo();
          if (OnVideSizeUpdated != null)
          {
             OnVideSizeUpdated(this, null);
          }
       });
      }

      private double _lastDiff = 0;
      private int _setVolumePending = 0;
      int _posChangedLock = 0;
      void _mPlayer_CurrentReplayPositionChanged(object sender, PositionEventArgs e)
      {
         this.Execute(delegate
       {
          try
          {
             if (0 == Interlocked.CompareExchange(ref _posChangedLock, 1, 0))
             {
                try
                {
                   _mPlayer_CurrentReplayPositionChanged_Internal(sender, e);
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
       });
      }

      void _mPlayer_CurrentReplayPositionChanged_Internal(object sender, PositionEventArgs e)
      {
         //adjust original audio position
         if (( //!SettingAccessor.Setting.IsPreferPerformance &&
            !DisableSmoothAudioSwitch &&
            ((IsKaraokeMode && MediaInfo.AidOrg != null) ||
            MediaInfo.AidAcc != null)) || !string.IsNullOrEmpty(ExtraAudioFile))
         {
            try
            {
               if (_mPlayer4Audio == null ||
                  (_mPlayer4Audio.TimePositionRetrieved == DateTime.MinValue && !_mPlayer4Audio.HasExited) ||
                  _mPlayer.TimePositionRetrieved == DateTime.MinValue)
                  return;

               if (!_mPlayer4Audio.HasExited && Math.Abs((_mPlayer.TimePositionRetrieved - _mPlayer4Audio.TimePositionRetrieved).TotalSeconds) > 2)
                  return;

               double diff = e.Position - _mPlayer4Audio.CurrentReplayPosition -
                  (_mPlayer.TimePositionRetrieved - _mPlayer4Audio.TimePositionRetrieved).TotalSeconds;

               if(SettingAccessor.Setting.DebugLevel > 0)
                  LocalLog.WriteMessage(string.Format("Diff: {0}", diff));

               if (_originalAudioStartPending)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(string.Format("_originalAudioStartPending == true"));

                  bool audio4Exited = _mPlayer4Audio == null || _mPlayer4Audio.HasExited;
                  if (!audio4Exited && (!_mPlayer.Started || !_mPlayer4Audio.Started))
                     return;
                  else
                  {
                     if (!audio4Exited && e.Position < 2)
                        return;

                     _originalAudioStartPending = false;                     

                     if (!audio4Exited)
                     {
                        _mPlayer.Seek(_originalAudioStartPosition);
                        _mPlayer4Audio.Seek(_originalAudioStartPosition);
                     }

                     if (OnPlayerStarted != null)
                     {
                        OnPlayerStarted(this, null);
                     }

                     _setVolumePending = 1;
                     TimerPosition.Interval = 200;

                     if (SettingAccessor.Setting.DebugLevel > 0)
                        LocalLog.WriteMessage(string.Format("............. seek to {0}", _originalAudioStartPosition));

                     this.BeginInvoke(new Action(() =>
                     {
#if DEBUG
                        LocalLog.WriteMessage(string.Format("show pnlPlayer zindex {0} visible {1}", this.Controls.GetChildIndex(pnlPlayer), pnlPlayer.Visible));
#endif

                        pnlPlayer.Show();
                        pnlPlayer.BringToFront();

#if DEBUG
                        LocalLog.WriteMessage(string.Format("show pnlPlayer finished zindex {0} visible {1}", this.Controls.GetChildIndex(pnlPlayer), pnlPlayer.Visible));
#endif

                        if (_messageLabel.Visible)
                           _messageLabel.BringToFront();

                        _originalAudioSyncCount = 0;
                     }));
                  }
               }

               //if (_originalAudioSyncCount <= 50000)
               //{
               //   //if (Math.Abs(diff) < 2e-1)
               //   //   _originalAudioSyncCount = 5;

               //   if (Math.Abs(diff) > 2e-1 && _originalAudioSyncCount > 0 && _originalAudioSyncCount % 20 == 0)
               //   {
               //      #region seek

               //      //                     double newPosition = _mPlayer.CurrentReplayPosition + (DateTime.Now - _mPlayer.TimePositionRetrieved).TotalSeconds;
               //      //                     if (_originalAudioSyncCount >= 4 && _lastDiff * diff > 0 && Math.Abs(diff) < 3)
               //      //                     {
               //      //                        newPosition += diff;
               //      //                        Debug.WriteLine(string.Format("===========> add extra {0} seconds", diff));
               //      //                     }

               //      //                     _lastDiff = diff;
               //      //                     if (diff > 0 || diff > -3)
               //      //                     {
               //      //                        //_mPlayer.Seek(newPosition);
               //      //                        _mPlayer4Audio.Seek(newPosition);
               //      //                     }
               //      //                     else
               //      //                     {
               //      //                        _mPlayer4Audio.Seek(0);
               //      //                        //_originalAudioSyncCount = 5;
               //      //                        //_mPlayer4Audio.Pause(true);
               //      //                        //Thread.Sleep(TimeSpan.FromSeconds(-diff));
               //      //                        //_mPlayer4Audio.Pause(false);
               //      //                     }
               //      //#if DEBUG
               //      //                     LocalLog.WriteMessage(string.Format("{0}.{1} debug> _mPlayer4Audio position adjusted. new position: {2}", DateTime.Now.Second, DateTime.Now.Millisecond, newPosition));
               //      //                     Debug.WriteLine(string.Format("{2}> _mPlayer: {0} _mPlayer4Audio: {1}", _mPlayer.GetHashCode(), _mPlayer4Audio.GetHashCode(), _originalAudioSyncCount));
               //      //                     Debug.WriteLine(string.Format("{0}.{1} debug> _mPlayer4Audio position adjusted. new position: {2}", DateTime.Now.Second, DateTime.Now.Millisecond, newPosition));
               //      //#endif
               //      #endregion

               //      #region pause
               //      double pauseTime = (_lastDiff + diff) / 2;
               //      if (pauseTime > 0)
               //      {
               //         _mPlayer.Pause(true, false);
               //         Thread.Sleep(TimeSpan.FromSeconds(-pauseTime));
               //         _mPlayer.Pause(false, false);
               //      }
               //      else
               //      {
               //         _mPlayer4Audio.Pause(true, false);
               //         Thread.Sleep(TimeSpan.FromSeconds(pauseTime));
               //         _mPlayer4Audio.Pause(false, false);
               //      }

               //      if (SettingAccessor.Setting.DebugLevel > 0)
               //      {
               //         string message = string.Format("{0}.{1} debug> {3} paused for {2}s",
               //            DateTime.Now.Second, DateTime.Now.Millisecond, pauseTime, pauseTime < 0 ? "_mPlayer4Audio" : "_mPlayer");
               //         LocalLog.WriteMessage(message);
               //         Debug.WriteLine(message);
               //      }

               //      #endregion

               //      #region seek relative

               //      //                        double offset = diff;
               //      //                        //if (_originalAudioSyncCount >= 8 && diff > 0 && diff < 0.5)
               //      //                        //{
               //      //                        //   offset = (diff + _lastDiff)/2;
               //      //                        //   Debug.WriteLine(string.Format("add extra {0} seconds", diff));
               //      //                        //}
               //      //                        _lastDiff = diff;

               //      //                        _mPlayer4Audio.SeekRelative(offset);

               //      //#if DEBUG
               //      //                        LocalLog.WriteMessage(string.Format("{0}.{1} debug> _mPlayer4Audio position adjusted. offset: {2}", DateTime.Now.Second, DateTime.Now.Millisecond, offset));
               //      //                        Debug.WriteLine(string.Format("_mPlayer: {0} _mPlayer4Audio: {1}", _mPlayer.GetHashCode(), _mPlayer4Audio.GetHashCode()));
               //      //                        Debug.WriteLine(string.Format("{0}.{1} debug> _mPlayer4Audio position adjusted. offset: {2}", DateTime.Now.Second, DateTime.Now.Millisecond, offset));
               //      //#endif
               //      #endregion

               //   }

               //   _lastDiff = diff;
               //   _originalAudioSyncCount++;
               //   //_originalAudioSynced = true;
               //}
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }

         _mPlayer_CurrentReplayPositionChanged_dowork(sender, e);
      }

      void _mPlayer_CurrentReplayPositionChanged_dowork(object sender, PositionEventArgs e)
      {
         CachedCurrentReplayPosition = e.Position;
         double currentPosition = e.Position;

         if (SettingAccessor.Setting.DisableVolumeFadeIn)
         {
            if (_setVolumePending == 1 ||
               (_setVolumePending > 2 && _setVolumePending <= 10) ||
                (_setVolumePending >= 15 && _setVolumePending < 20))
               _setVolumePending++;
            else if (_setVolumePending == 2 ||
               (_setVolumePending > 8 && _setVolumePending < 15) ||
               _setVolumePending == 20)
            {
               if (!this.MuteOn)
               {
                  if (this.IsKaraokeMode)
                  {
                     if (string.IsNullOrEmpty(ExtraAudioFile))
                     {
                        _mPlayer.SetVolume(Volume * (1 - _originalAudioVolume / 100));
                        _mPlayer4Audio.SetVolume(_originalAudioVolume * Volume / 100);
                     }
                     else
                     {
                        _mPlayer4Audio.SetVolume(Volume * (1 - _originalAudioVolume / 100));
                        _mPlayer.SetVolume(_originalAudioVolume * Volume / 100);
                     }
                  }
                  else
                  {
                     if (string.IsNullOrEmpty(ExtraAudioFile))
                     {
                        _mPlayer.SetVolume(Volume);
                     }
                     else
                     {
                        _mPlayer4Audio.SetVolume(Volume);
                     }
                  }

                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(string.Format("set volume attempt {0} @ position {1}", _setVolumePending, currentPosition));
               }
               else
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage("mute on, set volume cancelled");
               }

               if (_setVolumePending == 20)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage("_setVolumePending reset to 0");
                  _setVolumePending = 0;

                  TimerPosition.Interval = 1000;
               }
               else
               {
                  _setVolumePending++;
               }
            }
         }
         else
         {
            if (_setVolumePending == 1)
            {
               if (this.IsKaraokeMode)
               {
                  if (string.IsNullOrEmpty(ExtraAudioFile))
                  {
                     SetPlayerVolume(_mPlayer, Volume * (1 - _originalAudioVolume / 100));
                     SetPlayerVolume(_mPlayer4Audio, _originalAudioVolume * Volume / 100);
                  }
                  else
                  {
                     SetPlayerVolume(_mPlayer, _originalAudioVolume * Volume / 100);
                     SetPlayerVolume(_mPlayer4Audio, Volume * (1 - _originalAudioVolume / 100));
                  }
               }
               else
               {
                  if (string.IsNullOrEmpty(ExtraAudioFile))
                  {
                     SetPlayerVolume(_mPlayer, Volume);
                  }
                  else
                  {
                     SetPlayerVolume(_mPlayer4Audio, Volume);
                  }
               }
               _setVolumePending++;
            }
         }

         if (!_originalAudioStartPending)
         {
            if (Math.Floor(currentPosition) - Math.Floor(_lastRelayPositionText) != 0)
            {
               TimeSpan span = new TimeSpan(Convert.ToInt64(currentPosition * 1e7));
               lblCurrentTime.Text = string.Format("{0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);
               _lastRelayPositionText = currentPosition;
            }

            //correct the main UI position every 5 seconds, for better performance
            if (OnCurrentReplayPositionChanged != null &&
               Math.Abs(currentPosition - _lastRelayPosition) > 5)
            {
               _lastRelayPosition = currentPosition;
               OnCurrentReplayPositionChanged(this, new PositionEventArgs(currentPosition));
            }
            
            trackPosition.ValueChanged -= new EventHandler(trackPosition_ValueChanged);
            trackPosition.Value = currentPosition;
            trackPosition.ValueChanged += new EventHandler(trackPosition_ValueChanged);

            double timeLeft = trackPosition.Maximum - trackPosition.Value;
            if ((timeLeft < SettingAccessor.Setting.MessageDuration ||
               (timeLeft < 30 && timeLeft > 30 - SettingAccessor.Setting.MessageDuration)) &&
               !_messageLabel.Visible)
            {
               if (OnNextPlayItemAlert != null)
               {
                  OnNextPlayItemAlert(this, null);
               }
            }
         }
      }

      void _mPlayer_PlayerStopped(object sender, EventArgs e)
      {
         this.Execute(delegate
       {
          TimerPosition.Enabled = false;

          Stopped = true;
          Started = false;
                    
          if (this.PlayerViewState == ViewState.CompactMode)
             this.TopMost = false;

          if (elementHost1.Visible)
             elementHost1.Visible = false;

          if (pbxCdgViewer.Visible)
          {
             pbxCdgViewer.Visible = false;
          }
          
          if (_cdgTimer.Enabled)
             _cdgTimer.Stop();

          if (_durationTimer.Enabled)
             _durationTimer.Stop();

          _mediaPlayerPlaying = false;
          trackPosition.Value = 0;
          lblCurrentTime.Text = "";
          lblDurationTime.Text = "";

          if (OnPlayerStopped != null)
          {
             if (MediaInfo != null && MediaInfo.Duration == null)
             {
                Thread.Sleep(2000);
             }

             Debug.WriteLine("Player stopped");
             OnPlayerStopped(this, null);
          }

       });
      }

      private DateTime _mPlayerStartedTime = DateTime.MaxValue;
      void _mPlayer_PlayerStarted(object sender, EventArgs e)
      {
         this.ExecuteAsync(delegate
         {
            _mPlayerStartedTime = DateTime.Now;
            if (this.InvokeRequired)
            {
               this.BeginInvoke(new EventHandler(_mPlayer_PlayerStarted), new object[] { this, null });
               return;
            }

            //if (_originalAudioStartPending)
            //{
            //   if (!_mPlayer.Started || !_mPlayer4Audio.Started)
            //      return;
            //   else
            //   {
            //      _originalAudioStartPending = false;

            //      Thread.Sleep(1000);

            //      _mPlayer4Audio.Seek(0);
            //      _mPlayer.Seek(0);

            //      _mPlayer.Volume = this.Volume;
            //      _mPlayer4Audio.Volume = this.Volume;

            //      _mPlayer.SetVolume(Volume * (1 - _originalAudioVolume / 100));
            //      _mPlayer4Audio.SetVolume(_originalAudioVolume * Volume / 100);

            //      pnlPlayer.Show();
            //   }
            //}


            if (this.PlayerViewState == ViewState.CompactMode)
               this.TopMost = true;

            pnlPlayer.BringToFront();

            if (_messageLabel.Visible)
               _messageLabel.BringToFront();

            btnPause.BringToFront();
            this.VideoSizeMultiplier = _videoSizeMultiplier;

            TimerPosition.Enabled = true;
            TimeSpan span = TimeSpan.FromSeconds(Convert.ToDouble(_useMediaPlayer ? MediaInfo.Duration : _mPlayer.MediaInfo.Duration));
            lblDurationTime.Text = string.Format("/ {0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);

            if (OnPlayerStarted != null)
            {
               CachedCurrentReplayPosition = CurrentReplayPosition;
               if (_mPlayer4Audio == null || !_originalAudioStartPending)
                  OnPlayerStarted(this, null);
            }

            //            this.BeginInvoke(new Action(() =>
            //            {
            //               if (_originalAudioStartPending)
            //               {
            //                  _mPlayer.TryGetCurrentTimePosition();
            //                  Thread.Sleep(1100);
            //                  _originalAudioSynced = false;
            //                  _originalAudioSyncCount = 0;
            //                  double position = _originalAudioStartPosition;
            //                  if (_mPlayer.TimePositionRetrieved > DateTime.MinValue)
            //                  {
            //                     double offset = (DateTime.Now - _mPlayer.TimePositionRetrieved).TotalSeconds;
            //                     if (_mPlayer.CurrentReplayPosition + offset > _originalAudioStartPosition)
            //                        position = _mPlayer.CurrentReplayPosition + offset;

            //                     Debug.WriteLine(string.Format("***** Use player offset, new start position: {0}", position));
            //                  }
            //                  else
            //                  {
            //                     double offset = (DateTime.Now - _mPlayerStartedTime).TotalSeconds;
            //                     position += offset;
            //                     Debug.WriteLine(string.Format("***** Use start timer offset, new start position: {0}", position));
            //                  }

            ////9/9/2010 4:55:09 PM> 13273752>ANS_TIME_POSITION=0.4
            ////9/9/2010 4:55:12 PM>   "G:\SONG\MKV1-178\123\罗文聪\罗文聪-坠落情海.MKV" 
            //// -vo null  -dr -noborder -slave -quiet -identify -nokeepaspect -autosync 100 -ao dsound 
            ////-vf-add screenshot,pp=a:10   -aid 0  -ss 1.28 -volume 91.11   -demuxer lavf  -nofontconfig 

            //                  _mPlayer4Audio.Play(this.MediaFile, this.ExtraAudioFile, this.MediaInfo, position);

            //                  _originalAudioStartPending = false;
            //               }

            //               _mPlayer4Audio.TryGetCurrentTimePosition();
            //            }));
         });
      }

      void _mPlayer4Audio_OnPlayerStarted(object sender, EventArgs e)
      {
         // _mPlayer_PlayerStarted(sender, e);
      }
      #endregion

      public bool HasExited
      {
         get
         {
            bool hasExited = false;
            try
            {
               hasExited = _mPlayer.HasExited;
            }
            catch
            {
               hasExited = true;
            }
            return hasExited;
         }
      }

      public void Kill(bool cancelExitEvent)
      {
         this.Execute(delegate
         {
            _mPlayer.Kill(cancelExitEvent);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Kill(cancelExitEvent);

            ProcessKiller.AddProcess(_mPlayer);
            if (_mPlayer4Audio != null)
               ProcessKiller.AddProcess(_mPlayer4Audio);
         });
      }

      public void Kill()
      {
         this.Execute(delegate
         {
            try
            {
               _mPlayer.CancelExitEvent();
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.CancelExitEvent();

               _mPlayer.Quit();
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Quit();
            }
            catch { }

            ProcessKiller.AddProcess(_mPlayer);
            if (_mPlayer4Audio != null)
               ProcessKiller.AddProcess(_mPlayer4Audio);
         });
      }

      #region Play status control
      public void Play(string mediaFile)
      {
         Play(mediaFile, new MediaInfo(), 0);
      }

      public void Play(string mediaFile, MediaInfo info)
      {
         Play(mediaFile, info, 0);
      }

      public void Play(string mediaFile, MediaInfo info, double position)
      {
         if (string.IsNullOrEmpty(mediaFile) || !File.Exists(mediaFile))
         {
            throw (new Exception("No File is selected to play!"));
         }
         else
            _Play(mediaFile, null, info, position);
      }

      public void Play(string mediaFile, string extraAudioFile, MediaInfo info)
      {
         _Play(mediaFile, extraAudioFile, info, 0);
      }

      public void Play(string mediaFile, string extraAudioFile, MediaInfo info, double position)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action<string, string, MediaInfo, double>(Play),
                  new object[] { mediaFile, extraAudioFile, info, position });
            return;
         }
         _Play(mediaFile, extraAudioFile, info, position);
      }

      private bool _originalAudioStartPending = false;
      private double _originalAudioStartPosition = 0;

      public void PlayRemoteFile(
         string remotePath, 
         string playArgs, 
         MediaInfo mediaInfo, 
         double position,
         int? selectedChannel,
         int? selectedTrack,
         AudioFilters filters,
         bool removeVocal)
      {
         Started = true;
         Stopped = false;

         VoiceRemoval = removeVocal;
         IsPlayingRemote = true;
         if (selectedChannel == null)
            SelectedChannel = null;
         else if (selectedChannel == (int)AudioChannel.Left)
            SelectedChannel = AudioChannel.Left;
         else
            SelectedChannel = AudioChannel.Right;
         SelectedTrack = selectedTrack;
         if (filters != null)
            AudioFilters = filters;

         _originalAudioStartPending = false;

         MediaFile = remotePath;
         ExtraAudioFile = null;
         MediaInfo = mediaInfo;
         DisableSmoothAudioSwitch = true;

         if (_isGlassSupported)
         {
            _gotCoreHandle = false;
         }

         if (_mPlayer != null && !_mPlayer.HasExited)
         {
            _mPlayer.Kill();
         }

         if (_mPlayer4Audio != null && !_mPlayer4Audio.HasExited)
         {
            _mPlayer4Audio.Kill();
         }
         //TODO: remove with next .net release
         // https://connect.microsoft.com/VisualStudio/feedback/ViewFeedback.aspx?FeedbackID=318891
         // Second Process.Start does not generate OutputDataReceived events 
         BuildConsoleMPlayer();
         
         _mPlayer.SelectedChannel = SelectedChannel;
         _mPlayer.SelectedTrack = SelectedTrack;

         //TODO: set location ( -geometry ) if _isGlassSupported
         _mPlayer.Play(remotePath, null, mediaInfo, position);

         if (_isGlassSupported)
         {
            TimerVista.Start();
         }

         InitTrackInfo();

         if (!this.Visible)
            this.ShowHideUI(true);

         _messageLabel.Visible = false;

         if (_hideMessageTimer.Enabled)
            _hideMessageTimer.Stop();
      }

      private void _Play(string mediaFile, string extraAudioFile, MediaInfo info, double position)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() =>
            {
               _Play(mediaFile, extraAudioFile, info, position);
            }));
            return;
         }

         try
         {

            TimerPosition.Interval = 1000;

            _mediaPlayerPlaying = false;
            Started = true;
            Stopped = false;

            _originalAudioStartPending = false;

            MediaFile = mediaFile;
            ExtraAudioFile = extraAudioFile;
            MediaInfo = info;

            string ext = Path.GetExtension(mediaFile).ToUpperInvariant().TrimStart('.');

            string cdgFile = null;
            if (ext == "CDG")
            {
               #region mp3 with cdg file
               string mp3FileName = mediaFile.Remove(mediaFile.Length - 4) + ".mp3";
               if (File.Exists(mp3FileName))
               {
                  cdgFile = mediaFile;
                  mediaFile = mp3FileName;
                  MediaFile = mediaFile;
                  info.Path = mediaFile;
                  ext = "MP3";
               }
               #endregion
            }
            else if (ext == "MP3")
            {
               #region mp3 with cdg file
               cdgFile = mediaFile.Remove(mediaFile.Length - 4) + ".cdg";
               #endregion
            }

            _useMediaPlayer = ext == "MID" || ext == "KAR" || ext == "ZIP" || ext == "CDG"
                || (ext == "MP3" && !string.IsNullOrEmpty(cdgFile) && File.Exists(cdgFile));

            if (_isGlassSupported)
            {
               _gotCoreHandle = false;
            }

            if (_mPlayer != null && !_mPlayer.HasExited)
            {
               _mPlayer.Kill();
            }

            if (_mPlayer4Audio != null && !_mPlayer4Audio.HasExited)
            {
               _mPlayer4Audio.Kill();
            }
            //TODO: remove with next .net release
            // https://connect.microsoft.com/VisualStudio/feedback/ViewFeedback.aspx?FeedbackID=318891
            // Second Process.Start does not generate OutputDataReceived events 
            BuildConsoleMPlayer();

            _durationTimer.Stop();
            _durationStopWatch.Stop();
            _cdgTimer.Stop();
            pbxCdgViewer.Visible = false;

            _mPlayer.SelectedChannel = SelectedChannel;
            _mPlayer.SelectedTrack = SelectedTrack;

            if (!DisableSmoothAudioSwitch)
            {
               if (//!SettingAccessor.Setting.IsPreferPerformance &&
                  ((this.IsKaraokeMode && (MediaInfo.AidOrg != null)) ||
                  MediaInfo.AidAcc != null))
               {
                  pnlPlayer.Hide();
                  _mPlayer.Volume = 0;
               }
            }
        
            if (!_useMediaPlayer)
            {
               //TODO: set location ( -geometry ) if _isGlassSupported
               _mPlayer.Play(mediaFile, null, info, position);

               if (_isGlassSupported)
               {
                  TimerVista.Start();
               }
            }

            if (!this.Visible)
               this.ShowHideUI(true);

            _messageLabel.Visible = false;

            if (_hideMessageTimer.Enabled)
               _hideMessageTimer.Stop();

            if (!_useMediaPlayer)
            {
               #region original audio
               //if (this.IsKaraokeMode &&
               //   (MediaInfo.AidOrg != null))
               //{
               //   //TODO: remove with next .net release
               //   // https://connect.microsoft.com/VisualStudio/feedback/ViewFeedback.aspx?FeedbackID=318891
               //   // Second Process.Start does not generate OutputDataReceived events 
               //   BuildConsoleMPlayer4Audio();

               //   _mPlayer4Audio.Volume = 0;

               //   if (MediaInfo.AidOrg != null && MediaInfo.AidOrg.Value >= 0)
               //      _mPlayer4Audio.SelectedTrack = MediaInfo.AidOrg.Value;
               //   else
               //      _mPlayer4Audio.SelectedChannel = (AudioChannel)MediaInfo.AidOrg.Value;

               //   _mPlayer4Audio.Play(mediaFile, extraAudioFile, info, position);
               //   _originalAudioStartPending = true;
               //   _originalAudioStartPosition = position;
               //}
               if ((MediaInfo.AidOrg != null && MediaInfo.AidAcc != null &&
                  !DisableSmoothAudioSwitch) || !string.IsNullOrEmpty(extraAudioFile))
               //&& !SettingAccessor.Setting.IsPreferPerformance)
               {
                  //TODO: remove with next .net release
                  // https://connect.microsoft.com/VisualStudio/feedback/ViewFeedback.aspx?FeedbackID=318891
                  // Second Process.Start does not generate OutputDataReceived events 
                  BuildConsoleMPlayer4Audio();

                  _mPlayer4Audio.Volume = 0;

                  if(string.IsNullOrEmpty(extraAudioFile))
                  {
                     if (IsKaraokeMode)
                     {
                        if (MediaInfo.AidOrg != null)
                        {
                           if (MediaInfo.AidOrg.Value >= 0)
                           {
                              _mPlayer4Audio.SelectedTrack = MediaInfo.AidOrg.Value;
                              if (MediaInfo.AidOrg.Value == SelectedTrack)
                                 IsPlayingOriginal = true;
                              else
                                 IsPlayingOriginal = false;
                           }
                           else
                           {
                              _mPlayer4Audio.SelectedChannel = (AudioChannel)MediaInfo.AidOrg.Value;
                              if ((AudioChannel)MediaInfo.AidOrg.Value == SelectedChannel)
                                 IsPlayingOriginal = true;
                              else
                                 IsPlayingOriginal = false;
                           }
                        
                        }
                     }
                     else
                     {
                        if (MediaInfo.AidAcc != null)
                        {
                           if (MediaInfo.AidAcc.Value >= 0)
                           {
                              _mPlayer4Audio.SelectedTrack = MediaInfo.AidAcc.Value;
                              if (MediaInfo.AidAcc.Value == SelectedTrack)
                                 IsPlayingOriginal = false;
                              else
                                 IsPlayingOriginal = true;
                           }
                           else
                           {
                              _mPlayer4Audio.SelectedChannel = (AudioChannel)MediaInfo.AidAcc.Value;
                              if ((AudioChannel)MediaInfo.AidAcc.Value == SelectedChannel)
                                 IsPlayingOriginal = false;
                              else
                                 IsPlayingOriginal = true;
                           }
                        }
                     }
                  }
                  else
                     IsPlayingOriginal = false;

                  if (extraAudioFile != null)
                  {
                     //force to play extra audio
                     _originalAudioVolume = 0;
                     _mPlayer4Audio.Play(extraAudioFile, null, info, position);
                  }
                  else
                     _mPlayer4Audio.Play(mediaFile, extraAudioFile, info, position);
                  _originalAudioStartPending = true;
                  _originalAudioStartPosition = position;
               }
               else
               {
                  if (_mPlayer4Audio == null)
                     _mPlayer4Audio = new ConsoleMPlayer(SettingAccessor.GetMPlayerPath(), _appDirectory);
               }
               #endregion
            }

            elementHost1.Visible = false;
            lrcViewer1.HideLRC();

            //show possible LRC
            if (ext == "MP3" ||
               ext == "CDG" ||
               ext == "WMA" ||
               ext == "MP2" ||
               ext == "WAV" ||
               ext == "MID" ||
               ext == "KAR" ||
               ext == "ZIP")
            {
               //locate lrc file
               string xmlFile = mediaFile.Remove(mediaFile.Length - 4) + ".xml";
               string xmlLRC = null;
               if (File.Exists(xmlFile))
               {
                  xmlLRC = XmlLrcParser.Parse(xmlFile);
               }

               //locate lrc file
               string lrcFile = mediaFile.Remove(mediaFile.Length - 4) + ".lrc";
                  //mediaFile.ToUpperInvariant().Replace("." + ext, ".lrc");
               if (File.Exists(lrcFile))
               {
                  pnlPlayer.Visible = true;
                  elementHost1.Visible = true;

                  lrcViewer1.ShowLRC(lrcFile);
               }
               else if (!string.IsNullOrEmpty(xmlLRC))
               {
                  pnlPlayer.Visible = true;
                  elementHost1.Visible = true;
                  lrcViewer1.ShowLRC(xmlLRC, false);
               }
               else if (ext == "MID" ||
                  ext == "KAR")
               {
                  #region midi and kar file
                  LRCFile lrc = null;
                  string report;
                  TimeSpan mediaDuration = TimeSpan.FromSeconds(0);
                  try
                  {
                     MidiFileReader.ReadFile(mediaFile, out report, out lrc, out mediaDuration);
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                  }

                  if (lrc != null)
                  {
                     pnlPlayer.Visible = true;
                     elementHost1.Visible = true;
                     lrcViewer1.ShowLRC(lrc);
                  }

                  if (ext == "KAR")
                  {
                     //copy the file to .mid
                     mediaFile = FileHelper.CopyKarToMid(mediaFile);
                  }

                  _mediaPlayer.Open(new Uri(Path.GetFullPath(mediaFile)));
                  _mediaPlayer.Play();
                  _mediaPlayerPlaying = true;
                  _durationTimer.Start();
                  _durationStopWatch.Reset();
                  _durationStopWatch.Start();

                  _mPlayer_MediaLengthUpdated(this, null);
                  TimeSpan span = _mediaPlayer.NaturalDuration.HasTimeSpan ? _mediaPlayer.NaturalDuration.TimeSpan : mediaDuration;
                  lblDurationTime.Text = string.Format("/ {0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);

                  InitTrackInfo(mediaDuration.TotalSeconds);

                  if (OnPlayerStarted != null)
                  {
                     CachedCurrentReplayPosition = CurrentReplayPosition;
                     OnPlayerStarted(this, null);
                  }
                  #endregion
               }
               else if (ext == "ZIP")
               {
                  #region zipped mp3g file
                  string mp3FileName;
                  string cdgFileName;
                  string error;
                  if (FileHelper.TryUnzipMP3GFiles(mediaFile, out mp3FileName, out cdgFileName, out error))
                  {
                     _PlayMP3GFile(info, mp3FileName, cdgFileName);
                  }
                  else
                  {
                     ShowMessage(error);
                  }
                  #endregion
               }
               else if (ext == "CDG")
               {
                  #region mp3 with cdg file
                  string mp3FileName = mediaFile.Remove(mediaFile.Length - 4) + ".mp3";
                  if (File.Exists(mp3FileName))
                  {
                     _PlayMP3GFile(info, mp3FileName, mediaFile);
                     //pnlPlayer.Visible = true;
                     //pbxCdgViewer.Visible = true;
                     //pbxCdgViewer.BringToFront();

                     //try
                     //{
                     //   _cdgFile = new CDGFile(mediaFile);
                     //   _cdgTimer.Start();
                     //}
                     //catch (Exception ex)
                     //{
                     //   LocalLog.WriteMessage(ex);
                     //}
                  }
                  #endregion
               }
               else if (ext == "MP3")
               {
                  #region mp3 with cdg file
                  string cdgFileName = mediaFile.Remove(mediaFile.Length - 4) + ".cdg";
                  if (File.Exists(cdgFileName))
                  {
                     _PlayMP3GFile(info, mediaFile, cdgFileName);
                     //pnlPlayer.Visible = true;
                     //pbxCdgViewer.Visible = true;
                     //pbxCdgViewer.BringToFront();

                     //try
                     //{
                     //   _cdgFile = new CDGFile(cdgFileName);
                     //   _cdgTimer.Start();
                     //}
                     //catch (Exception ex)
                     //{
                     //   LocalLog.WriteMessage(ex);
                     //}
                  }
                  #endregion
               }

               _mPlayer_PlayerStarted(this, null);
            }
            else
            {
               elementHost1.Visible = false;
               InitTrackInfo();
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            _mPlayer_PlayerStopped(this, null);
         }
      }

      void _PlayMP3GFile(MediaInfo info, string mp3FileName, string cdgFileName)
      {
         pnlPlayer.Visible = true;
         pbxCdgViewer.Visible = true;
         pbxCdgViewer.BringToFront();
         if (info.Duration == null)
         {
            LRCFile lrc;
            MediaInfo mediaInfo = new MediaInfo();
            mediaInfo.Path = mp3FileName;
            if (MediaFileHelper.GetVideoInfo(ref mediaInfo, out lrc))
            {
               MediaInfo = mediaInfo;
               MediaInfo.AidAcc = 0;
            }
         }
         if (!MediaInfo.Duration.HasValue)
            MediaInfo.Duration = 0;

         _useMediaPlayer = true;
         MediaFile = mp3FileName;

         _mediaPlayer.Open(new Uri(Path.GetFullPath(MediaFile)));
         _mediaPlayer.Play();
         _mediaPlayerPlaying = true;
         try
         {
            _cdgFile = new CDGFile(cdgFileName);
            _cdgTimer.Start();

            _durationTimer.Start();
            _durationStopWatch.Reset();
            _durationStopWatch.Start();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         _mPlayer_MediaLengthUpdated(this, null);
         TimeSpan span = _mediaPlayer.NaturalDuration.HasTimeSpan ? _mediaPlayer.NaturalDuration.TimeSpan : TimeSpan.FromSeconds(MediaInfo.Duration.Value);
         lblDurationTime.Text = string.Format("/ {0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);
         if (!MediaInfo.Duration.HasValue && _mediaPlayer.NaturalDuration.HasTimeSpan)
            MediaInfo.Duration = Convert.ToSingle(span.TotalSeconds);

         InitTrackInfo(MediaInfo.Duration.Value);

         if (OnPlayerStarted != null)
         {
            CachedCurrentReplayPosition = CurrentReplayPosition;
            OnPlayerStarted(this, null);
         }
      }

      //private void ShowCDG(string cdgFile)
      //{
      //   int mFrameCount = 0;
      //   CDGFile cdg = new CDGFile(cdgFile);
      //   long cdgLength = cdg.getTotalDuration(); 
      //   DateTime startTime = DateTime.Now;
      //   DateTime endTime = startTime.AddMilliseconds(cdg.getTotalDuration());
      //   long millisecondsRemaining = cdgLength;
      //   //int counter = 0;
      //   while (millisecondsRemaining > 0)
      //   {
      //      if (mStop)
      //      {
      //         break; // TODO: might not be correct. Was : Exit While
      //      }
      //      millisecondsRemaining = (long)endTime.Subtract(DateTime.Now).TotalMilliseconds;
      //      long pos = cdgLength - millisecondsRemaining;
      //      while (mPaused)
      //      {
      //         endTime = DateTime.Now.AddMilliseconds(millisecondsRemaining);
      //         Application.DoEvents();
      //      }
      //      cdg.renderAtPosition(pos);
      //      mFrameCount += 1;
      //      pbxCdgViewer.Image = cdg.RGBImage;

      //      //mCDGFile.SavePng(string.Format("{0}.png", counter));
      //      //counter++;

      //      pbxCdgViewer.BackColor = ((Bitmap)cdg.RGBImage).GetPixel(1, 1);
      //      pbxCdgViewer.Refresh();
      //      float myFrameRate = (float)Math.Round((float)mFrameCount / (pos / 1000), 1);
      //      Application.DoEvents();
      //   }
      //}

      public void ShowLRC(string lrc)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() => ShowLRC(lrc)));
            return;
         }

         elementHost1.Visible = true;
         lrcViewer1.ShowLRC(lrc, false);
      }

      private void InitTrackInfo(double duration = 0)
      {
         trackPosition.Value = 0;
         trackPosition.Minimum = 0;
         if (_useMediaPlayer)
         {
            trackPosition.Maximum = _mediaPlayer.NaturalDuration.HasTimeSpan ? _mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds : duration;
         }
         else
         {
            trackPosition.Maximum = _mPlayer.MediaInfo.Duration != null ? _mPlayer.MediaInfo.Duration.Value : duration;
         }
      }

      public void Seek(double position)
      {
         if (SettingAccessor.Setting.UseConsolePlayer)
         {
            this.Execute(delegate
            {
               if (_useMediaPlayer)
               {
                  _mediaPlayer.Position = TimeSpan.FromSeconds(position);
               }
               else
               {
                  if (!SettingAccessor.Setting.DisableVolumeFadeIn)
                  {
                     SetPlayerVolume(_mPlayer, _mPlayer.Volume);
                     if (_mPlayer4Audio != null)
                        SetPlayerVolume(_mPlayer4Audio, _mPlayer4Audio.Volume);
                  }

                  _originalAudioSynced = false;
                  //_originalAudioSyncCount = 0;
                  _mPlayer.Seek(position);
                  if (_mPlayer4Audio != null)
                     _mPlayer4Audio.Seek(position);
               }
               return;
            });
         }

         this.BeginInvoke(new Action(() =>
         {
            if (_useMediaPlayer)
            {
               _mediaPlayer.Position = TimeSpan.FromSeconds(position);
            }
            else
            {
               if (!SettingAccessor.Setting.DisableVolumeFadeIn)
               {
                  SetPlayerVolume(_mPlayer, _mPlayer.Volume);
                  if (_mPlayer4Audio != null)
                     SetPlayerVolume(_mPlayer4Audio, _mPlayer4Audio.Volume);
               }

               _originalAudioSynced = false;
               //_originalAudioSyncCount = 0;
               _mPlayer.Seek(position);
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Seek(position);
               
            }

            if (elementHost1.Visible)
            {
               lrcViewer1.Seek(position);
            }
         }));
      }

      public void Pause(bool pauseOn)
      {
         this.Execute(delegate
         {
            if (pauseOn)
               btnPause_Click(this, null);
            else
               btnPlay_Click(this, null);
         });
      }

      public void Stop()
      {
         if (this.IsDisposed)
            return;

         if (this.InvokeRequired)
         {
            this.Invoke(new Action(Stop));
            return;
         }

         try
         {
            if (_useMediaPlayer)
            {
               _mediaPlayer.Stop();
               _mediaPlayerPlaying = false;
            }
            else
            {
               _mPlayer.CancelExitEvent();
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.CancelExitEvent();

               _mPlayer.Quit();
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Quit();
            }

            if (elementHost1.Visible)
               elementHost1.Visible = false;

            if (pbxCdgViewer.Visible)
            {
               pbxCdgViewer.Visible = false;
            }

            if (_cdgTimer.Enabled)
               _cdgTimer.Stop();

            if (_durationTimer.Enabled)
               _durationTimer.Stop();

            trackPosition.Value = 0;
            lblCurrentTime.Text = "";
            lblDurationTime.Text = "";
         }
         catch { }

         ProcessKiller.AddProcess(_mPlayer);
         if (_mPlayer4Audio != null)
            ProcessKiller.AddProcess(_mPlayer4Audio);

         if (PlayerViewState == ViewState.CompactMode)
         {
            this.TopMost = false;
         }
      }

      public void Mute(bool muteOn)
      {
         this.Execute(delegate
         {
            if (_useMediaPlayer)
            {
               if (muteOn)
               {
                  _mediaPlayerVolume = _mediaPlayer.Volume;
                  _mediaPlayer.Volume = 0;
               }
               else
               {
                  _mediaPlayer.Volume = _mediaPlayerVolume;
               }
            }
            else
            {
               if (!muteOn && _mPlayer.Volume == 0)
               {
                  if (this.IsKaraokeMode || MediaInfo.AidAcc != null)
                  {

                     SetPlayerVolume(_mPlayer, Volume * (1 - _originalAudioVolume / 100));
                     SetPlayerVolume(_mPlayer4Audio, _originalAudioVolume * Volume / 100);

                     //_mPlayer.SetVolume(Volume * (1 - _originalAudioVolume / 100));
                     //if (_mPlayer4Audio != null)
                     //   _mPlayer4Audio.SetVolume(_originalAudioVolume * Volume / 100);
                  }
                  else
                  {
                     SetPlayerVolume(_mPlayer, Volume);
                     //_mPlayer.SetVolume(Volume);
                  }
               }
               else
               {
                  _mPlayer.Mute(muteOn);
                  if (_mPlayer4Audio != null)
                     _mPlayer4Audio.Mute(muteOn);
               }
            }
            MuteOn = muteOn;
         });
      }

      public void SetVolume(double volume)
      {
         this.Execute(new Action(() =>
            {
               tbrVolume.Value = volume;
               tbrVolume_ValueChanged(this, null);
            }));

         //if (this.InvokeRequired)
         //{
         //   this.BeginInvoke(new Action(() =>
         //   { SetVolume(volume); }));
         //}
         //else
         //{
         //   tbrVolume.Value = volume;
         //   tbrVolume_ValueChanged(this, null);
         //}
      }

      public void SwitchAudioTrack()
      {
         throw new NotImplementedException();
         //_mPlayer.SwitchAudioTrack();
      }

      public void SwitchAudioChannel()
      {
         throw new NotImplementedException();
         //_mPlayer.SwitchAudioChannel();
      }

      //only used when there is extra audio
      public void SwitchAudio()
      {
         this.Execute(delegate
                 {
                    try
                    {
                       _mPlayer.IsMuted = !_mPlayer.IsMuted;
                       _mPlayer4Audio.IsMuted = !_mPlayer4Audio.IsMuted;
                       IsPlayingOriginal = !IsPlayingOriginal;

                       _setVolumePending = 0;
                       if (_mPlayer.IsMuted)
                       {
                          if (SettingAccessor.Setting.DebugLevel > 0)
                             LocalLog.WriteMessage(string.Format("WinFormMPlayer>set accompany volume {0}; original volume to {1}\n",
                                0, Convert.ToInt32(Volume)));

                          if (_volumeFader != null)
                             _volumeFader.TargetVolume = 0;
                          _mPlayer.SetVolume(0);
                          if (_mPlayer4Audio != null)
                          {
                             if (_volumeFader4Audio != null)
                                _volumeFader4Audio.TargetVolume = Volume;
                             _mPlayer4Audio.SetVolume(Volume);
                          }
                       }
                       else
                       {
                          double accVol = Volume * (1 - _originalAudioVolume / 100);
                          double orgVol = _originalAudioVolume * Volume / 100;
                          if (SettingAccessor.Setting.DebugLevel > 0)
                             LocalLog.WriteMessage(string.Format("WinFormMPlayer>set accompany volume {0}; original volume to {1}\n",
                                Convert.ToInt32(accVol),
                                Convert.ToInt32(orgVol)));

                          if (_volumeFader != null)
                             _volumeFader.TargetVolume = accVol;
                          _mPlayer.SetVolume(accVol);
                          if (_mPlayer4Audio != null)
                          {
                             if (_volumeFader4Audio != null)
                                _volumeFader4Audio.TargetVolume = orgVol;
                             _mPlayer4Audio.SetVolume(orgVol);
                          }
                       }
                    }
                    catch (Exception ex)
                    {
                       LocalLog.WriteMessage(ex);
                    }
                 });
      }

      public void SwitchAudio(AudioChannel? selectedChannel, int? selectedTrack, bool voiceRemoval)
      {
         this.Execute(delegate
         {
            try
            {
               bool audioSelectionExisted = false;
               if (((selectedChannel == _mPlayer.SelectedChannel && selectedTrack == _mPlayer.SelectedTrack && _mPlayer.VoiceRemoval == voiceRemoval) ||
                (_mPlayer4Audio != null && selectedChannel == _mPlayer4Audio.SelectedChannel && selectedTrack == _mPlayer4Audio.SelectedTrack && _mPlayer4Audio.VoiceRemoval == voiceRemoval)))
                  audioSelectionExisted = true;

               // possible selectTrack = 0, SelectedTrack = 128 (1 - 129)
               if (!audioSelectionExisted &&
                  selectedChannel == null && _mPlayer4Audio != null &&
                  _mPlayer.VoiceRemoval == false && voiceRemoval == false && _mPlayer4Audio.VoiceRemoval == false &&
                  selectedTrack != null && _mPlayer.SelectedTrack != null &&
                  _mPlayer4Audio.SelectedTrack != null &&
                  (_mPlayer.SelectedTrack > 0 || _mPlayer4Audio.SelectedTrack > 0))
               {
                  audioSelectionExisted = true;
                  if (_mPlayer4Audio.SelectedTrack < _mPlayer.SelectedTrack)
                  {
                     // 128 129
                     selectedTrack = selectedTrack == 0 ? _mPlayer4Audio.SelectedTrack : _mPlayer.SelectedTrack;
                  }
                  else
                  {
                     // 129 128
                     selectedTrack = selectedTrack > 0 ? _mPlayer4Audio.SelectedTrack : _mPlayer.SelectedTrack;
                  }
               }

               if (DisableSmoothAudioSwitch)
                  audioSelectionExisted = false;

               if (MediaInfo.AidAcc != null && MediaInfo.AidOrg != null && audioSelectionExisted)
               {
                  if (MediaInfo.AidAcc.Value == -3)
                  {
                     if (voiceRemoval)
                     {
                        _mPlayer.IsMuted = false;
                        _mPlayer4Audio.IsMuted = true;
                     }
                     else
                     {
                        _mPlayer.IsMuted = true;
                        _mPlayer4Audio.IsMuted = false;
                     }
                  }
                  else
                  {
                     _mPlayer.IsMuted = !((MediaInfo.AidAcc.Value < 0 && selectedChannel != null && (int)selectedChannel.Value == MediaInfo.AidAcc.Value) ||
                         (MediaInfo.AidAcc.Value >= 0 && selectedTrack != null && selectedTrack.Value == MediaInfo.AidAcc.Value));
                     _mPlayer4Audio.IsMuted = !((MediaInfo.AidOrg.Value < 0 && selectedChannel != null && (int)selectedChannel.Value == MediaInfo.AidOrg.Value) ||
                         (MediaInfo.AidOrg.Value >= 0 && selectedTrack != null && selectedTrack.Value == MediaInfo.AidOrg.Value));

                     if (!IsKaraokeMode)
                     {
                        _mPlayer.IsMuted = !_mPlayer.IsMuted;
                        _mPlayer4Audio.IsMuted = !_mPlayer4Audio.IsMuted;
                     }
                  }

                  _setVolumePending = 0;
                  if (_mPlayer.IsMuted)
                  {
                     if (SettingAccessor.Setting.DebugLevel > 0)
                        LocalLog.WriteMessage(string.Format("WinFormMPlayer>set accompany volume {0}; original volume to {1}\n",
                           0, Convert.ToInt32(Volume)));

                     if (_volumeFader != null)
                        _volumeFader.TargetVolume = 0;
                     _mPlayer.SetVolume(0);
                     if (_mPlayer4Audio != null)
                     {
                        if (_volumeFader4Audio != null)
                           _volumeFader4Audio.TargetVolume = Volume;
                        _mPlayer4Audio.SetVolume(Volume);
                     }
                  }
                  else
                  {
                     double accVol = Volume * (1 - _originalAudioVolume / 100);
                     double orgVol = _originalAudioVolume * Volume / 100;
                     if (SettingAccessor.Setting.DebugLevel > 0)
                        LocalLog.WriteMessage(string.Format("WinFormMPlayer>set accompany volume {0}; original volume to {1}\n",
                           Convert.ToInt32(accVol),
                           Convert.ToInt32(orgVol)));

                     if (_volumeFader != null)
                        _volumeFader.TargetVolume = accVol;
                     _mPlayer.SetVolume(accVol);
                     if (_mPlayer4Audio != null)
                     {
                        if (_volumeFader4Audio != null)
                           _volumeFader4Audio.TargetVolume = orgVol;
                        _mPlayer4Audio.SetVolume(orgVol);
                     }
                  }
                  if (_mPlayer != null)
                     IsPlayingOriginal = _mPlayer.IsMuted;
                  else
                     IsPlayingOriginal = false;
               }
               else
               {
                  SelectedChannel = selectedChannel;
                  SelectedTrack = selectedTrack;
                  VoiceRemoval = voiceRemoval;

                  if (MediaInfo != null && MediaInfo.AidAcc != null && MediaInfo.AidOrg != null)
                  {
                     if (MediaInfo.AidAcc.Value == -3)
                        IsPlayingOriginal = !voiceRemoval;
                     else if (MediaInfo.AidOrg.Value < 0)
                        IsPlayingOriginal = selectedChannel != null && (int)selectedChannel.Value == MediaInfo.AidOrg.Value;
                     else
                        IsPlayingOriginal = selectedTrack != null && selectedTrack.Value == MediaInfo.AidOrg.Value;
                  }
                  else
                  {
                     IsPlayingOriginal = false;
                  }

                  Replay(true);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         });
      }

      public void Replay(bool keepPosition, double newPosition = 0)
      {
         this.Execute(delegate
         {
            string screenShot = _mPlayer.TakeScreenshot();

            try
            {
               _mPlayer.OnPlayerStopped -= new EventHandler(_mPlayer_PlayerStopped);
               Stop();
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

            try
            {
               //post screenshot in panel
               if (!string.IsNullOrEmpty(screenShot))
               {
#if DEBUG
                  string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, screenShot);
                  if (File.Exists(path))
                  {
                     FileInfo info = new FileInfo(path);
                     LocalLog.WriteMessage(string.Format("loading screenshot file {0}, size {1}", path, info.Length));
                  }
                  else
                  {
                     LocalLog.WriteMessage(string.Format("screenshot file not found {0}", path));
                  }
#endif

                  Graphics graphics = pnlMask.CreateGraphics();
                  Image image = Bitmap.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, screenShot));//"shot0001.bmp"));

                  //graphics.DrawImage(image, pnlPlayer.Location.X, pnlPlayer.Location.Y, pnlPlayer.Width, pnlPlayer.Height);
                  graphics.DrawImage(image, pnlPlayer.Location.X - pnlMask.Location.X,
                     pnlPlayer.Location.Y - pnlMask.Location.Y, pnlPlayer.Width, pnlPlayer.Height);

                  image.Dispose();
                  File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, screenShot));

                  pnlMask.BringToFront();
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
            finally
            {
               try
               {
                  string screenShotFilename = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, screenShot);
                  if (File.Exists(screenShotFilename))
                  {
                     File.Delete(screenShotFilename);
                  }
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }

#if DEBUG
            LocalLog.WriteMessage(string.Format("_Play {0}", MediaFile));
#endif

            double position = CurrentReplayPosition;
            if (!keepPosition)
               position = newPosition;

            if (this.IsPlayingRemote)
            {
               int? selectedChannel = null;
               if (SelectedChannel != null)
                  selectedChannel = (int)SelectedChannel.Value;
               PlayRemoteFile(MediaFile, null, MediaInfo,
                 position,
                  selectedChannel, SelectedTrack, AudioFilters, VoiceRemoval);
            }
            else
            {
               _Play(MediaFile, ExtraAudioFile, MediaInfo, position);
            }
         });
      }

      #endregion

      public void ShowMessage(string message)
      {
         ShowMessage(message, false, false);
      }

      public void ShowMessage(string message, bool autoHide)
      {
         ShowMessage(message, autoHide, false);
      }

      public void ShowMessage(string message, bool autoHide, bool isShort)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() =>
            { _showMessage(message, autoHide, isShort); }));
         }
         else
            _showMessage(message, autoHide, isShort);
      }

      string _messageToBeRestored;
      double _hideMessageRemain;
      private void _showMessage(string message, bool autoHide, bool isShort)
      {
         if (autoHide)
         {
            if (_hideMessageTimer.Enabled)
            {             
               _hideMessageTimer.Stop();
            }

            if (_messageLabel.Visible &&
               Math.Abs(_hideMessageTimer.Interval - SettingAccessor.Setting.MessageDuration * 1000) < 0.01)
            {
               _messageToBeRestored = _messageLabel.Text;
               _hideMessageRemain = _hideMessageTimer.Interval;
            }

            if (isShort)
               _hideMessageTimer.Interval = (SettingAccessor.Setting.ShortMessageDuration == 0 ? 3 : SettingAccessor.Setting.ShortMessageDuration) * 1000;
            else
               _hideMessageTimer.Interval = (SettingAccessor.Setting.MessageDuration == 0 ? 5 : SettingAccessor.Setting.MessageDuration) * 1000;

            _hideMessageTimer.Start();
         }

         _messageLabel.MaximumSize = new Size(this.Width, 0);
         _messageLabel.Visible = true;
         _messageLabel.Text = message;
         _messageLabel.BringToFront();
      }

      public void ChangePlayer()
      {
         _mPlayer.ChangePlayer();
      }

      public void UpdateMessageControl()
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() => { UpdateMessageControl(); }));
            return;
         }
         try
         {
            switch (SettingAccessor.Setting.MessageLocation)
            {
               case 1:
                  int height = SettingAccessor.Setting.FontSize + 10 > 50 ? SettingAccessor.Setting.FontSize + 10 : 50;
                  _messageLabel.Location = new Point(40, pnlPlayer.Height - height - 40);
                  break;
               case 0:
               default:
                  _messageLabel.Location = new Point(40, 40);
                  break;
            }

            _messageLabel.Font = new Font(SettingAccessor.Setting.FontName,
               SettingAccessor.Setting.FontSize,
               SettingAccessor.Setting.FontBold ? FontStyle.Bold : FontStyle.Regular);
            try
            {
               if (SettingAccessor.Setting.FontColor.StartsWith("#"))
                  _messageLabel.ForeColor = Color.FromArgb(Convert.ToInt32(SettingAccessor.Setting.FontColor.Substring(1), 16));
               else
                  _messageLabel.ForeColor = Color.FromName(SettingAccessor.Setting.FontColor);
            }
            catch
            {

               _messageLabel.ForeColor = Color.Gold;
            }
         }
         catch (Exception ex1)
         {
            LocalLog.WriteMessage(ex1);

            try
            {
               _messageLabel.Font = new Font(_messageLabel.Font.FontFamily, 16, FontStyle.Bold);
               _messageLabel.ForeColor = Color.Gold;
            }
            catch (Exception ex2)
            {
               LocalLog.WriteMessage(ex2);
            }
         }
      }

      private void WinFormMPlayer_FormClosing(object sender, FormClosingEventArgs e)
      {
         if (!_standaloneMode)
         {
            e.Cancel = true;
            this.ShowHideUI(false);
         }

         if (_mPlayer != null && !_mPlayer.HasExited)
         {
            _mPlayer.Kill();
         }

         if (_mPlayer4Audio != null && !_mPlayer4Audio.HasExited)
         {
            _mPlayer4Audio.Kill();
         }

         if (SettingAccessor.SaveFailed)
         {
            SettingAccessor.SaveSettings();
         }

         if (!e.Cancel)
            LocalLog.Close();
      }

      private void WinFormMPlayer_LocationChanged(object sender, EventArgs e)
      {
         if (_isGlassSupported && _gotCoreHandle) //&& !_mPlayer.HasExited
         {
            Api.MoveWindow(_mPlayer.MainWindowHandle.ToInt32(), 0, 0, pnlPlayer.Width, pnlPlayer.Height, true);
            Api.MoveWindow(FormTransparent.Handle.ToInt32(),
                this.Location.X + pnlPlayer.Location.X,
                this.Location.Y + pnlPlayer.Location.Y,
                pnlPlayer.Width,
                pnlPlayer.Height,
                true);
            FormTransparent.BringToFront();
         }

         if (SettingAccessor.Setting.AutoAdjustVideoAdapter &&
            _mPlayer!= null)
            _mPlayer.VideoAdapterID = GetVideoAdapterID();
      }

      private void WinFormMPlayer_Resize(object sender, EventArgs e)
      {
         if (SettingAccessor.Setting.IsCommercialMode)
            return;

         //return if the form is not loaded yet
         if (!this.Visible)
            return;

         if (!_codeMakingResize)
         {
            VideoSizeMultiplier = 0;
            ResizeVideo();
         }

         if (!string.IsNullOrEmpty(SettingAccessor.Setting.LRCBackgroundImage))
         {
            string bgPath = System.IO.Path.GetFullPath(SettingAccessor.Setting.LRCBackgroundImage);
            if (File.Exists(bgPath))
            {
               pnlPlayer.BackgroundImage = new Bitmap(Image.FromFile(bgPath),
                  new Size(pnlPlayer.Width, pnlPlayer.Height));
            }
         }

         _messageLabel.MaximumSize = new Size(this.Width, 0);
         _fontScanningLabel.MaximumSize = new Size(this.Width, 0);
         _fontMessageLabel.MaximumSize = new Size(this.Width, 0);
      }

      private void pnlPlayer_MouseDown(object sender, MouseEventArgs e)
      {         
         //force cursor to show up
         lock (_cursorSyncObject)
         {
            if (_cursorHidden)
            {
               Cursor.Show();
               _cursorHidden = false;
            }
         }

         switch (e.Button)
         {
            case MouseButtons.Left:
               _distanceFormMouse = new Point(MousePosition.X - this.Location.X, MousePosition.Y - this.Location.Y);
               _mouseDown = true;
               _mouseDownWatch.Reset();
               _mouseDownWatch.Start();
               break;
         }
      }

      Point _lastMousePosition = new Point();
      bool _cursorHidden = false;
      private void pnlPlayer_MouseMove(object sender, MouseEventArgs e)
      {
         Debug.WriteLine("mouse move mouse is hidden? " + _cursorHidden + " ShowControl " + ShowControl + "  ViewState " + PlayerViewState.ToString());

         if (e.Button == MouseButtons.Left && _mouseDown)
         {
            this.Location = new Point(MousePosition.X - _distanceFormMouse.X, MousePosition.Y - _distanceFormMouse.Y);
         }

         if (PlayerViewState == ViewState.FullScreen)
         {
            if (Math.Abs(_lastMousePosition.X - e.X) <= 5 ||
               Math.Abs(_lastMousePosition.Y - e.Y) <= 5)
               return;

            Debug.WriteLine("_mouseMoved = true");
            _mouseMoved = true;
            Console.WriteLine("{0} {1} ==> {2} {3}", _lastMousePosition.X, _lastMousePosition.Y, e.X, e.Y);
            lock (_cursorSyncObject)
            {
               if (_cursorHidden)
               {
                  _cursorHidden = false;                
                  Cursor.Show();
               }
            }

            _lastMousePosition = new Point(e.X, e.Y);
         }

         //show/hide main UI if player is maximized.
         WinFormMPlayer_MouseMove(sender, e);
      }

      private void pnlPlayer_MouseUp(object sender, MouseEventArgs e)
      {
         if (!_mouseDownWatch.IsRunning)
            return;

         _mouseDown = false;
         _mouseDownWatch.Stop();

         if (SettingAccessor.Setting.IsCommercialMode)
            return;

         if (_mouseDownWatch.ElapsedMilliseconds < 200)
         {
            pnlControl.Visible = !pnlControl.Visible;
            _showControl = pnlControl.Visible;
            _codeMakingResize = true;
            ResizeVideo();
            _codeMakingResize = false;
         }
      }

      private void pnlPlayer_MouseDoubleClick(object sender, MouseEventArgs e)
      {
         if (SettingAccessor.Setting.IsCommercialMode)
            return;

         Debug.WriteLine("pnlPlayer_MouseDoubleClick: " + this.PlayerViewState.ToString());
         switch (this.PlayerViewState)
         {
            case ViewState.Normal:
               this.PlayerViewState = ViewState.CompactMode;
               break;
            case ViewState.CompactMode:
               this.PlayerViewState = ViewState.FullScreen;
               break;
            case ViewState.FullScreen:
               this.PlayerViewState = ViewState.Normal;
               break;
         }
      }

      private void pnlPlayer_MouseClick(object sender, MouseEventArgs e)
      {
         if (_isIntegrated)
         {
            _mPlayer.Pause(!_mPlayer.Paused);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Pause(true);
            if (OnPlayerPausedChanged != null)
            {
               OnPlayerPausedChanged(this, null);
            }
         }
      }

      /// <summary>
      /// Resize the form without changing the size of video (except full screen mode)
      /// </summary>
      private void ResizeForm()
      {
         if (_mPlayer != null && _mPlayer.Resizable)
         {
            switch (PlayerViewState)
            {
               case ViewState.CompactMode:
                  this.Resize -= new System.EventHandler(this.WinFormMPlayer_Resize);
                  this.Height = _mPlayer.ViewSize.Height + this.Padding.Top + this.Padding.Bottom +
                      (pnlControl.Visible ? pnlControl.Height : 0);
                  this.Resize += new System.EventHandler(this.WinFormMPlayer_Resize);
                  break;
               case ViewState.FullScreen:
                  ResizeVideo();
                  break;
            }
         }
      }

      /// <summary>
      /// Resize the video without changing the size of form
      /// </summary>
      public void ResizeVideo()
      {
         if (_mPlayer != null && _mPlayer.Resizable)
         {
            //if (DateTime.Now - _lastResizeTimestamp < TimeSpan.FromSeconds(1))
            //{
            //   return;
            //}
            //_lastResizeTimestamp = DateTime.Now;

            float ratio;
            if (_mPlayer.ViewSize.Width == 0 || _mPlayer.ViewSize.Height == 0)
               ratio = 640 / 480;
            else
               ratio = Convert.ToSingle(_mPlayer.ViewSize.Height) / _mPlayer.ViewSize.Width;

            int viewSpaceHeight = this.Height - this.Padding.Top - this.Padding.Bottom
                - (pnlControl.Visible ? pnlControl.Height : 0);
            int viewSpaceWidth = this.Width - this.Padding.Left - this.Padding.Right;

            if (!_isIntegrated)
               this.Resize -= new System.EventHandler(this.WinFormMPlayer_Resize);

            int newWidth = 0;
            int newHeight = 0;

            bool playPending = false;
            if (!_mPlayer.Paused)
            {
               _mPlayer.Pause(true);
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Pause(true);
               playPending = true;
            }

            switch (VideoSizeMultiplier)
            {
               case 0:
                  if (SettingAccessor.Setting.StretchFullScreen)
                  {
                     pnlPlayer.Height = viewSpaceHeight;
                     pnlPlayer.Width = viewSpaceWidth;
                     pnlPlayer.Location = new Point(this.Padding.Left, this.Padding.Top);
                  }
                  else
                  {
                     if (ratio > Convert.ToSingle(viewSpaceHeight) / viewSpaceWidth)
                     {
                        pnlPlayer.Height = viewSpaceHeight;
                        pnlPlayer.Width = Convert.ToInt32(Math.Floor(viewSpaceHeight / ratio));
                        pnlPlayer.Location = new Point((viewSpaceWidth - pnlPlayer.Width) / 2 + this.Padding.Left, this.Padding.Top);
                     }
                     else
                     {
                        pnlPlayer.Width = viewSpaceWidth;
                        pnlPlayer.Height = Convert.ToInt32(Math.Floor(viewSpaceWidth * ratio));
                        pnlPlayer.Location = new Point(this.Padding.Left, (viewSpaceHeight - pnlPlayer.Height) / 2 + this.Padding.Top);
                     }
                  }
                  break;
               case 1:
                  pnlPlayer.Height = _mPlayer.ViewSize.Height;
                  pnlPlayer.Width = _mPlayer.ViewSize.Width;
                  pnlPlayer.Location = new Point(this.Padding.Left, this.Padding.Top);

                  newHeight = _mPlayer.ViewSize.Height + this.Padding.Top + this.Padding.Bottom +
                      (pnlControl.Visible ? pnlControl.Height : 0);
                  newWidth = _mPlayer.ViewSize.Width + this.Padding.Left + this.Padding.Right;
                  break;
               case 2:
                  pnlPlayer.Height = _mPlayer.ViewSize.Height * 2;
                  pnlPlayer.Width = _mPlayer.ViewSize.Width * 2;
                  pnlPlayer.Location = new Point(this.Padding.Left, this.Padding.Top);
                  newHeight = _mPlayer.ViewSize.Height * 2 + this.Padding.Top + this.Padding.Bottom +
                      (pnlControl.Visible ? pnlControl.Height : 0);
                  newWidth = _mPlayer.ViewSize.Width * 2 + this.Padding.Left + this.Padding.Right;
                  break;
            }

            if (pnlControl.Visible && !IsPreviewPlayer)
            {
               if (newWidth != 0 && newWidth < 520)
               {
                  pnlPlayer.Location = new Point(this.Padding.Left + (520 - newWidth) / 2, pnlPlayer.Location.Y);
                  newWidth = 520;
               }
               else if (newWidth == 0 && this.Width < 520)
               {
                  pnlPlayer.Location = new Point(this.Padding.Left + (520 - this.Width) / 2, pnlPlayer.Location.Y);
                  newWidth = 520;
                  newHeight = this.Height;
               }

               if (newHeight != 0 && newHeight < 240)
               {
                  pnlPlayer.Location = new Point(pnlPlayer.Location.X, this.Padding.Top + (240 - newHeight) / 2);
                  newHeight = 240;
               }
               else if (newHeight == 0 && this.Height < 240)
               {
                  pnlPlayer.Location = new Point(pnlPlayer.Location.X, this.Padding.Top + (240 - newHeight) / 2);
                  newHeight = 240;
                  newWidth = this.Width;
               }
            }

            if (newWidth != 0 && newHeight != 0)
            {
               if (this.InvokeRequired)
               {
                  this.Invoke((Action)(delegate { this.Width = newWidth; this.Height = newHeight; }));
               }
               else
               {
                  this.Width = newWidth; this.Height = newHeight;
               }
            }

            if (!_isIntegrated)
               this.Resize += new System.EventHandler(this.WinFormMPlayer_Resize);

            WinFormMPlayer_LocationChanged(this, null);

            if (playPending)
            {
               _mPlayer.Pause(false);
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Pause(false);
            }
         }
         else if (_mPlayer == null || !_mPlayer.Started)
         {
            int viewSpaceHeight = this.Height - this.Padding.Top - this.Padding.Bottom
                - (pnlControl.Visible ? pnlControl.Height : 0);
            int viewSpaceWidth = this.Width - this.Padding.Left - this.Padding.Right;
            pnlPlayer.Location = new Point(0, 0);
            pnlPlayer.Width = viewSpaceWidth;
            pnlPlayer.Height = viewSpaceHeight;
         }
      }

      private void pnlUpper_Resize(object sender, EventArgs e)
      {
         //return if the form is not loaded yet
         if (!this.Visible)
            return;

         if (!_codeMakingResize)
         {
            VideoSizeMultiplier = 0;
         }
         ResizeVideo();
      }

      private void btnQuit_Click(object sender, EventArgs e)
      {
         this.Close();
      }

      private void btnPlay_Click(object sender, EventArgs e)
      {
         if (_useMediaPlayer)
         {
            _mediaPlayer.Play();
            _mediaPlayerPlaying = true;

            _mPlayer_PlayerPaused(this, null);
         }
         else
         {
            _mPlayer.Pause(false);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Pause(false);
         }

         btnPause.BringToFront();
         if (OnPlayerStarted != null)
         {
            CachedCurrentReplayPosition = CurrentReplayPosition;
            OnPlayerStarted(this, null);
         }

         if (elementHost1.Visible)
         {
            lrcViewer1.Pause(false, this.CurrentReplayPosition);
         }

         if (this.PlayerViewState == ViewState.CompactMode)
            this.TopMost = true;
      }

      private void btnPause_Click(object sender, EventArgs e)
      {
         if (_useMediaPlayer)
         {
            _mediaPlayer.Pause();
            _mediaPlayerPlaying = false;

            _mPlayer_PlayerPaused(this, null);
         }
         else
         {
            _mPlayer.Pause(true);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Pause(true);
         }

         btnPlay.BringToFront();
         if (OnPlayerPausedChanged != null)
         {
            OnPlayerPausedChanged(this, null);
         }

         this.TopMost = false;

         if (elementHost1.Visible)
         {
            lrcViewer1.Pause(true);
         }
      }

      private void btnFullscreen_Click(object sender, EventArgs e)
      {
         this.PlayerViewState = ViewState.FullScreen;
      }

      private void btnMuteOn_Click(object sender, EventArgs e)
      {
         if (_useMediaPlayer)
         {
            _mediaPlayerVolume = _mediaPlayer.Volume;
            _mediaPlayer.Volume = 0;
         }
         else
         {
            _mPlayer.Mute(false);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Mute(false);
         }

         MuteOn = false;

         if (OnMuteOnChanged != null)
         {
            OnMuteOnChanged(this, null);
         }
      }

      private void btnMuteOff_Click(object sender, EventArgs e)
      {
         if (_useMediaPlayer)
         {
            _mediaPlayer.Volume = _mediaPlayerVolume;
         }
         else
         {
            _mPlayer.Mute(true);
            if (_mPlayer4Audio != null)
               _mPlayer4Audio.Mute(true);
         }
         MuteOn = true;

         if (OnMuteOnChanged != null)
         {
            OnMuteOnChanged(this, null);
         }
      }

      private void trackPosition_ValueChanged(object sender, EventArgs e)
      {
         this.BeginInvoke(new Action(() =>
         {
            if (_useMediaPlayer)
            {
               _mediaPlayer.Position = TimeSpan.FromSeconds(trackPosition.Value);
            }
            else
            {
               if (!SettingAccessor.Setting.DisableVolumeFadeIn)
               {
                  SetPlayerVolume(_mPlayer, _mPlayer.Volume);
                  if (_mPlayer4Audio != null)
                     SetPlayerVolume(_mPlayer4Audio, _mPlayer4Audio.Volume);
               }

               _originalAudioSynced = false;
               //_originalAudioSyncCount = 0;
               if (_mPlayer != null)
                  _mPlayer.Seek(Convert.ToSingle(trackPosition.Value));
               if (_mPlayer4Audio != null)
                  _mPlayer4Audio.Seek(Convert.ToSingle(trackPosition.Value));
            }

            if (elementHost1.Visible)
            {
               lrcViewer1.Seek(Convert.ToSingle(trackPosition.Value));
            }
         }));
      }

      private void tbrVolume_ValueChanged(object sender, EventArgs e)
      {
         double totalVolume = tbrVolume.Value;
         double accVolume = 0;
         double orgVolume = 0;

         if (_useMediaPlayer)
         {
            _mediaPlayer.Volume = totalVolume/100;
         }
         else
         {
            if (_mPlayer4Audio != null)
            {
               if (!string.IsNullOrEmpty(ExtraAudioFile))
               {
                  if (!this.IsPlayingOriginal)
                  {
                     accVolume = 0;
                     orgVolume = totalVolume;
                  }
                  else
                  {
                     accVolume = totalVolume;
                     orgVolume = 0;
                  }
               }
               else
               {
                  if (!this.IsPlayingOriginal)
                  {
                     accVolume = totalVolume * (1 - OriginalAudioVolume / 100);
                     orgVolume = totalVolume * OriginalAudioVolume / 100;
                  }
                  else
                  {
                     accVolume = 0;
                     orgVolume = totalVolume;
                  }
               }
            }
            else
            {
               accVolume = totalVolume;
            }

            SetPlayerVolume(_mPlayer, accVolume);
            SetPlayerVolume(_mPlayer4Audio, orgVolume);
         }

         btnMuteOff.BringToFront();

         SettingAccessor.Setting.Volume = tbrVolume.Value;
         SettingAccessor.SaveSettings();

         if (OnVolumeChanged != null)
         {
            OnVolumeChanged(this, null);
         }
      }

      private void SetPlayerVolume(ConsoleMPlayer player, double volume)
      {
         if (player != null)
         {
            if (SettingAccessor.Setting.DisableVolumeFadeIn)
               player.SetVolume(volume);
            else
            {
               if (player == _mPlayer)
               {
                  if (_volumeFader != null)
                  {
                     _volumeFader.TargetVolume = volume;
                  }
               }
               else
               {
                  if (_volumeFader4Audio != null)
                  {
                     _volumeFader4Audio.TargetVolume = volume;
                  }
               }
            }
         }
      }

      private void btnOpen_Click(object sender, EventArgs e)
      {
         OpenFileDialog dlg = new OpenFileDialog();
         dlg.Multiselect = false;
         if (dlg.ShowDialog() == DialogResult.OK)
         {
            MediaInfo info = new MediaInfo();
            info.Path = dlg.FileName;
            MediaFileHelper.GetVideoInfo(ref info);

            this.SelectedChannel = null;
            this.SelectedTrack = null;
            this.VoiceRemoval = false; 
            this.Play(dlg.FileName, info);
         }
      }

      private void TimerVista_Tick(object sender, EventArgs e)
      {
         //Auto move, and resize to te size that panel 1 has
         if (_isGlassSupported)
         {
            //(pnlPlayer.BackgroundImage == null) && 
            if ((_mPlayer.HasExited == false))
            {
               if (_gotCoreHandle)
               {
                  Api.MoveWindow(_mPlayer.MainWindowHandle.ToInt32(), 0, 0, pnlPlayer.Width, pnlPlayer.Height, true);
                  //if (!FormTransparent.IsDisposed)
                  //{
                  //    //FormTransparent.Show();
                  //    //Api.SetParent(FormTransparent.Handle.ToInt32(), pnlPlayer.Handle.ToInt32());
                  //    Api.MoveWindow(FormTransparent.Handle.ToInt32(), 0, 0, this.Width, this.Height, true);

                  //}
               }
               if (_mPlayer.Responding && !_gotCoreHandle)
               {
                  _mPlayer.Refresh();
                  if (_mPlayer.MainWindowHandle != (IntPtr)null)
                  {
                     _gotCoreHandle = true;
                     Api.SetParent(_mPlayer.MainWindowHandle.ToInt32(), pnlPlayer.Handle.ToInt32());
                     int windowStyle = Api.GetWindowLong(_mPlayer.MainWindowHandle, Api.GWL_EXSTYLE);
                     Api.SetWindowLong(_mPlayer.MainWindowHandle, Api.GWL_EXSTYLE, windowStyle | Api.WS_DISABLED);
                     Api.MoveWindow(_mPlayer.MainWindowHandle.ToInt32(), 0, 0, pnlPlayer.Width, pnlPlayer.Height, true);

                     //FormTransparent
                     FormTransparent.Show();
                     Api.MoveWindow(FormTransparent.Handle.ToInt32(),
                         this.Location.X + pnlPlayer.Location.X,
                         this.Location.Y + pnlPlayer.Location.Y,
                         pnlPlayer.Width,
                         pnlPlayer.Height,
                         true);

                     FormTransparent.BringToFront();

                     this.Activate();

                     TimerVista.Stop();
                  }
               }
            }
         }
      }

      private void timerHideCursor_Tick(object sender, EventArgs e)
      {
         if (!_mouseMoved &&
            PlayerViewState == ViewState.FullScreen &&
            Form.ActiveForm == this &&
            !SettingAccessor.Setting.IsCommercialMode)
         {
            lock (_cursorSyncObject)
            {
               if (!_cursorHidden)
               {
                  Cursor.Hide();
                  _cursorHidden = true;
               }
            }
         }

         //reset mouse moved flag
         _mouseMoved = false;
         Debug.WriteLine("_mouseMoved = false " + "Form.ActiveForm == this? " + (Form.ActiveForm == this).ToString());
      }

      int _getPositionLock = 0;
      private void TimerPosition_Tick(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _getPositionLock, 1, 0))
            {
               try
               {
                  if (_mPlayer4Audio != null && !_mPlayer4Audio.HasExited && _mPlayer4Audio.Started)
                  {
                     //Debug.WriteLine(string.Format("{0}.{1} > 4Audio> get position", DateTime.Now.Second, DateTime.Now.Millisecond));
                     _mPlayer4Audio.TryGetCurrentTimePosition();
                  }
                  if (_mPlayer != null && !_mPlayer.HasExited && _mPlayer.Started)
                  {
                     //Debug.WriteLine(string.Format("{0}.{1} > get position", DateTime.Now.Second, DateTime.Now.Millisecond));
                     _mPlayer.TryGetCurrentTimePosition();
                  }
               }
               finally
               {
                  _getPositionLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }         
      }

      private void WinFormMPlayer_KeyUp(object sender, KeyEventArgs e)
      {
         if (OnKeyUp != null)
         {
            OnKeyUp(this, e);
            e.Handled = true;
         }
         else
         {
            if (_mPlayer.HasExited)
               return;

            switch (e.KeyCode)
            {
               case Keys.Space:
                  _mPlayer.Pause(!_mPlayer.Paused);

                  if (_mPlayer.Paused)
                  {
                     btnPlay.BringToFront();
                  }
                  else
                  {
                     btnPause.BringToFront();
                  }
                  break;
            }
         }
      }

      private void btnClosePreview_Click(object sender, EventArgs e)
      {
         if (OnClosePreview != null)
            OnClosePreview(this, null);
      }

      public void ShowHideUI(bool isShow)
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() =>
            { ShowHideUI(isShow); }));
         }
         else
         {
            if (SettingAccessor.Setting.UseConsolePlayer)
               return;

            if (this.IsDisposed)
            {
               MessageBox.Show("The player was closed unexpectedly, please try to restart the application to fix this issue.",
                  "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
               return;
            }

            this.Visible = isShow;

            if (isShow)
               this.BringToFront();
         }
      }

      public void AutoHideMouseChanged()
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() =>
            { AutoHideMouseChanged(); }));
         }
         else
         {
            if (SettingAccessor.Setting.AutoHideMouse)
            {
               if (!timerHideCursor.Enabled)
                  timerHideCursor.Start();
            }
            else
            {
               if (timerHideCursor.Enabled)
                  timerHideCursor.Stop();
            }
         }
      }

      private int GetVideoAdapterID()
      { 
         foreach (Screen screen in System.Windows.Forms.Screen.AllScreens)
         {
            if (screen.Bounds.Contains(this.Location))
            {
               if (screen.Primary)
                  return SettingAccessor.Setting.FlipVideoAdapterID ? 2 : 1;
               else
                  return SettingAccessor.Setting.FlipVideoAdapterID ? 1 : 2;
            }
         }

         //default
         return 1;
      }

      public void CloseAsync()
      {
         if (this.InvokeRequired)
         {
            this.BeginInvoke(new Action(() =>
            { CloseAsync(); }));
         }
         else
            this.Close();
      }

      private void SetPlayerViewState(ViewState state)
      {
         ViewState oldViewState = _currentView;
         Debug.WriteLine("hide cursor");
         lock (_cursorSyncObject)
         {
            if (_cursorHidden)
            {
               Cursor.Show();
               _cursorHidden = false;
            }
         }
         Debug.WriteLine(DateTime.Now.ToLongTimeString() + "Cursor show in viewstate setter");

         _currentView = state;
         switch (state)
         {
            case ViewState.Normal:
               this.TopMost = false;
               pnlControl.Visible = true;
               _showControl = true;
               if (this.WindowState != FormWindowState.Normal)
               {
                  this.WindowState = FormWindowState.Normal;
               }
               VideoSizeMultiplier = 0;
               break;
            case ViewState.CompactMode:
               this.TopMost = true;
               pnlControl.Visible = false;
               _showControl = false;
               this.TopMost = true;
               this.WindowState = FormWindowState.Normal;
               VideoSizeMultiplier = 1;
               break;
            case ViewState.FullScreen:
               pnlControl.Visible = false;
               _showControl = false;
               //this.TopMost = true;
               this.WindowState = FormWindowState.Maximized;
               ResizeVideo();

               if(IsIntegrated)
                  this.KeyUp += new KeyEventHandler(WinFormMPlayer_KeyUp);
               break;
         }

         if (oldViewState == ViewState.FullScreen || this.PlayerViewState == ViewState.FullScreen)
         {
            if (OnPlayerFullScreenChanged != null)
            {
               OnPlayerFullScreenChanged(this, null);
            }
         }
      }

      public Screen GetPlayerScreen()
      {
         Screen screen = null;
         this.Execute(delegate
         {
            screen = System.Windows.Forms.Screen.FromControl(this);
         });
         return screen;
      }

      public void SetTopMost(bool isTopMost)
      { 
         this.Execute(delegate
         {
            this.TopMost = isTopMost;
         }); 
      }

      public void BringToFrontAsync()
      {
         this.ExecuteAsync(delegate
         {
            this.BringToFront();
         });
      }

      public void SetLRCBackgroundAsync()
      {
         this.ExecuteAsync(delegate
         {
            this.lrcViewer1.SetLRCBackground();
         });
      }

      public void ChangeFontColorAsync()
      {
         this.ExecuteAsync(delegate
         {
            this.lrcViewer1.ChangeFontColor();
         });
      }

      public void SetLocation(Point location)
      {
         this.ExecuteAsync(delegate
         {
            this.Location = location;
         });
      }

      public void SetWindowState(FormWindowState state)
      {
         this.ExecuteAsync(delegate
         {
            this.WindowState = state;
         });
      }

      public void SetStartPosition(FormStartPosition position)
      {
         this.ExecuteAsync(delegate
         {
            this.StartPosition = position;
         });
      }
   }
}
