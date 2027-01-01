using System;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Management;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace OkeOke.ZMPlayer
{
    public class ConsoleMPlayer : Process, IPlayer
    {
        //-nokeepaspect
        // -vo gl : slow
        //-af equalizer=0:0:0:0:0:0:0:0:0:0 
       //-framedrop removed, this is only useful for slow system, but causing problem playing mkv file
       public string InitMPlayerArgs = " -dr -noborder -slave -quiet -identify -ao dsound -vf-add pp=fd "; //-autosync 100 

        public string InitAudioFilter;

        public int VideoAdapterID = -1;

        public string PitchSetting = "";

        public event EventHandler OnPlayerStarted;
        public event EventHandler OnPlayerStopped;
        public event EventHandler OnPlayerPausedChanged;

        public event EventHandler<PositionEventArgs> OnCurrentReplayPositionChanged;
        public event EventHandler OnVideSizeUpdated;
        public event EventHandler OnMediaLengthUpdated;

        public event EventHandler OnLocaleWarning;

        public event EventHandler OnDirect3dFailureWarning;

        public event EventHandler<AudioTrackEventArg> OnAudioTrackMismatchWarning;

       /// <summary>
       /// raise when detecting player is scanning font
       /// </summary>
        public event EventHandler OnPlayerScanFont;

        public AudioChannel? SelectedChannel { get; set; }

        public int? SelectedTrack { get; set; }

        public double Volume = 50;

        /// <summary>
        /// add karaoke audio filter if it's true
        /// </summary>
        public bool VoiceRemoval { get; set; }
        
        public bool Paused { get; private set; }

        public bool Started { get; private set; }

        public bool IsMuted { get; set; }

        public bool IsPlayingRemote { get; set; }

        public new bool HasExited
        {
            get 
            {
                try
                {
                   if (this.Started)
                   {
                      DateTime now = DateTime.Now;
                      if (now - _hasExitedQueryTime > TimeSpan.FromSeconds(.1))
                      {
                         _hasExited = (this as Process).HasExited;
                         _hasExitedQueryTime = now;
                      }

                      return _hasExited;

                      //return (this as Process).HasExited;
                   }
                   else
                      return true;
                }
                catch
                {
                    return true;
                }
            }
        }
        private DateTime _hasExitedQueryTime = DateTime.MinValue;
        private bool _hasExited = false;

        //public KTV PlayingKTV { get; private set; }
        //public MyPerformance PlayingMyPerformance { get; private set; }
        //public MediaClip PlayingMediaClip { get; private set; }
        public string MediaFile { get; private set; }
        public string ExtraAudioFile { get; private set; }

        public MediaInfo MediaInfo { get; private set; }

        public double CurrentReplayPosition 
        {
            get { return _currentReplayPosition; }
            set
            {
                _currentReplayPosition = value;
                TimePositionRetrieved = DateTime.MinValue;
                this.Seek(value);
            }
        }private double _currentReplayPosition;

       /// <summary>
       /// File start time (ID_START_TIME)
       /// </summary>
        private double _fileStartTime = 0;

        public DateTime TimePositionRetrieved { get; private set; }

        public bool Resizable
        {
            get
            {
                return MediaInfo.Width != null && MediaInfo.Height != null;
            }
        }

        public System.Drawing.Size ViewSize
        {
            get 
            {
                if (this.Resizable)
                {
                    return new System.Drawing.Size(MediaInfo.Width.Value, MediaInfo.Height.Value);
                }
                return new System.Drawing.Size(0, 0);
            }
        }

        public bool IsRunningInVM
        {
           get
           {
              if (!_isRunningInVM.HasValue)
              {
                 _isRunningInVM = IsVMMachine();
              }
              return _isRunningInVM.Value;
           }
        }
        private bool? _isRunningInVM = null;

        public double OriginalAudioVolume
        {
           set
           {
              _originalAudioVolume = value;
           }
        }private double _originalAudioVolume = 0;

        public bool IsPreviewPlayer
        {
           set
           {
              _sPreviewPlayer = value;
              if (value)
                 Volume = 0;
           }
        }private bool _sPreviewPlayer = false;

        public bool Is4OriginalAudio = false;

        private StreamWriter _input;
        private StreamReader _output;
        //private StreamReader _error;

        /// <summary>
        /// true of this.BeginOutputReadLine() called
        /// </summary>
        private bool _outputReadStarted = false;

       /// <summary>
       /// used to store track IDs, in case acc and org id are 0 and 1, while actual ids are different
       /// </summary>
        private List<int> _audioTracksFromMPlayerOutput = new List<int>();

        private DateTime _lastScreenClick = DateTime.MinValue;

        private bool _localWarningFired = false;

        static ConsoleMPlayer()
        {
            
        }
        
        public ConsoleMPlayer(string mPlayerPath, string appDirectory)
        {
            InitMPlayerArgs = SettingAccessor.Setting.MPlayerArgs;

            if (mPlayerPath.Length > 1 && mPlayerPath[1] != ':')
            {
                mPlayerPath = Path.Combine(appDirectory, mPlayerPath);
            }
            this.StartInfo.FileName = Path.GetFullPath(mPlayerPath); ;//@"c:\program files\mplayer\mplayer.exe";
            this.StartInfo.WorkingDirectory = appDirectory;
            this.StartInfo.CreateNoWindow = true;
            this.StartInfo.UseShellExecute = false;
            this.StartInfo.RedirectStandardOutput = true;
            this.StartInfo.RedirectStandardInput = true;
            this.StartInfo.RedirectStandardError = false;
#if DEBUG
            this.StartInfo.RedirectStandardError = true;
#endif
            this.EnableRaisingEvents = true;

            //this.StartInfo.Arguments = " -vo gl -dr -noborder -slave -quiet -identify -nokeepaspect -framedrop -autosync 100 -ao dsound -vf-add pp=fd ";// +" -wid " + pnlPlayer.Handle;

            this.Exited += new EventHandler(ConsoleMPlayer_Exited);

            if (!File.Exists(this.StartInfo.FileName) &&
               !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer.exe"))) //not unzipped yet
               throw (new Exception(string.Format("Player not found! Expecting file: {0}", this.StartInfo.FileName)));

            Started = false;

            MediaInfo = new MediaInfo();

            Volume = SettingAccessor.Setting.Volume;
        }

        void ConsoleMPlayer_Exited(object sender, EventArgs e)
        {
            if (OnPlayerStopped != null && !WinFormMPlayer.IsShuttingDown)
            {
                OnPlayerStopped(this, null);
            }
        }

        public void CancelExitEvent()
        {
           try 
           {
              this.Exited -= new EventHandler(ConsoleMPlayer_Exited);
           }
           catch { }
        }

        public new void Kill()
        {
            this.Kill(true);
        }

        public void Kill(bool cancelExitEvent)
        {
            if (cancelExitEvent)
                this.Exited -= new EventHandler(ConsoleMPlayer_Exited);

            int procID = this.HasExited ? 0 : this.Id;

            if (!this.HasExited)
            {
                Debug.WriteLine("call this.Quit()");
                //this.Stop();
                this.Quit();
                this.WaitForExit(2000);
            }

            if (!this.HasExited && this.Id == procID)
            {
                try
                {
                    Debug.WriteLine("call CloseMainWindow");
                    this.CloseMainWindow();
                }
                catch(Exception ex) 
                {
                    Debug.WriteLine(ex.Message);
                }
            }
            //this.WaitForExit();
            //this.Close();

            if (!this.HasExited && this.Id == procID)
            {
                Debug.WriteLine("call proc.Kill();");
                Process proc = null;
                try
                {
                    proc = Process.GetProcessById(procID);
                }
                catch
                {
                    Debug.WriteLine("proc == null");
                }
                if (proc != null)
                {
                    proc.Kill();
                    proc.WaitForExit();
                }
                else
                {
                    Debug.WriteLine("proc == null");
                }
            }

            //if (!this.HasExited)
            //{
            //    (this as Process).Kill();
            //    this.WaitForExit(1000);
            //}

            if (cancelExitEvent)
                this.Exited += new EventHandler(ConsoleMPlayer_Exited);

        }

        #region Play status control
        public void Play(string mediaFile)
        {
            Play(mediaFile, 0);
        }

        public void Play(string mediaFile, double position)
        {
            if (string.IsNullOrEmpty(mediaFile) || !File.Exists(mediaFile))
                throw (new Exception("No File is selected to play!"));

            MediaFile = mediaFile;
            MediaInfo = new MediaInfo();

            _Play(position);
        }

        public void Play(string mediaFile, string extraAudioFile)
        {
            Play(mediaFile, extraAudioFile, new MediaInfo(), 0);
        }

        public void Play(string mediaFile, string extraAudioFile, MediaInfo info, double position)
        {
            //if (string.IsNullOrEmpty(mediaFile) || File.Exists(mediaFile) ||
            //    string.IsNullOrEmpty(extraAudioFile) || File.Exists(extraAudioFile))
            //    throw (new Exception("No media is selected to play!"));

            MediaFile = mediaFile;
            ExtraAudioFile = extraAudioFile;

            MediaInfo = info;

            _Play(position);
        }

        private void _Play()
        {
            _Play(0);
        }

        private void _Play(double position)
        {
           try
           {
              _fileStartTime = 0;
              _audioTracksFromMPlayerOutput.Clear();

              if (_outputReadStarted)
              {
                 this.OutputDataReceived -= new DataReceivedEventHandler(ConsoleMPlayer_OutputDataReceived);
                 //this.CancelOutputRead();
                 _outputReadStarted = false;
              }

#if DEBUG
              LocalLog.WriteMessage("play starting");
#endif

              if (!this.HasExited)
              {
#if DEBUG
                 LocalLog.WriteMessage("try to stop player");
#endif

                 this.Refresh();

                 this.Kill();
                 this.Refresh();
                 //this.WaitForExit();
                 //this.StartInfo.CreateNoWindow = true;
                 //this.StartInfo.UseShellExecute = false;
                 //this.StartInfo.RedirectStandardOutput = true;
                 //this.StartInfo.RedirectStandardInput = true;
                 //this.StartInfo.RedirectStandardError = true;
              }
              
              CompileMPlayerArguments(position);

              if (SettingAccessor.Setting.DebugLevel > 0)
                 LocalLog.WriteMessage(this.StartInfo.Arguments);

              if (!_outputReadStarted)
              {
                 this.OutputDataReceived += new DataReceivedEventHandler(ConsoleMPlayer_OutputDataReceived);
              }
#if DEBUG
              this.ErrorDataReceived += new DataReceivedEventHandler(ConsoleMPlayer_ErrorDataReceived);
#endif
#if DEBUG
              LocalLog.WriteMessage("player starting");
#endif
              Debug.WriteLine(this.StartInfo.Arguments);

              this.Start();

#if DEBUG
              LocalLog.WriteMessage("play started");
#endif

              if (!_outputReadStarted)
              {
                 this.BeginOutputReadLine();
                 _outputReadStarted = true;
              }

              this.PriorityClass = ProcessPriorityClass.High;//.AboveNormal;
              this.PriorityBoostEnabled = true;

              _input = this.StandardInput;
              _input.AutoFlush = true;
              //_error = this.StandardError;
              //}
              //else
              //{
              //    //load file
              //    _input.WriteLine(string.Format("loadfile \"{0}\"\n", PlayingKTV.Path));
              //}

           }
           catch (Exception ex)
           {
              throw (new Exception(string.Format("Failed to start MPlayer!\n File: {3} Arguments: {0}\nException: {1}\nStackTrace: {2}",
                  this.StartInfo.Arguments, ex.Message, ex.StackTrace, this.StartInfo.FileName)));
           }
        }

        void ConsoleMPlayer_ErrorDataReceived(object sender, DataReceivedEventArgs e)
        {
           if (string.IsNullOrEmpty(e.Data))
              return;

           Debug.WriteLine(string.Format("{0}.{1}>error>", DateTime.Now.Second, DateTime.Now.Millisecond) +
              this.GetHashCode().ToString() + "\tMPlayer: " + e.Data);
           if (SettingAccessor.Setting.DebugLevel > 0)
              LocalLog.WriteMessage(this.GetHashCode().ToString() + ">error> " + e.Data);
        }

        private void CompileMPlayerArguments(double position)
        {
           List<string> audioFilters = new List<string>();
           
           if (!string.IsNullOrEmpty(PitchSetting))
           {
              audioFilters.Add("scaletempo=speed=pitch");
           }

           if (SettingAccessor.Setting.AutoNormVolume)
           {
              audioFilters.Add("volnorm=2");
           }

           string shortName = MediaFile;
           if (!SettingAccessor.Setting.PassLongFileNameToMPlayer &&
              !IsPlayingRemote)
           {
              try
              {
                 string path = Path.GetFullPath(MediaFile);
                 int length = Math.Max(300, path.Length * 2);
                 //StringBuilder sb = new StringBuilder(length);
                 byte[] sb = new byte[length];

                 int n = Api.GetShortPathNameW(Encoding.Unicode.GetBytes(path), sb, length);
                 if (n == 0) // check for errors
                    LocalLog.WriteMessage(string.Format("Get short path name failed with error: {0}", Marshal.GetLastWin32Error().ToString()));
                 else
                    shortName = Encoding.Unicode.GetString(sb, 0, n * 2);
              }
              catch (Exception ex)
              {
                 LocalLog.WriteMessage(ex);
              }
           }
           this.StartInfo.Arguments = string.Format(" \"{0}\"", shortName);

           if (!string.IsNullOrEmpty(ExtraAudioFile))
           {
              this.StartInfo.Arguments = string.Format("{0} -audiofile \"{1}\" {2} ", this.StartInfo.Arguments, ExtraAudioFile, this.InitMPlayerArgs);
           }
           else
           {
              this.StartInfo.Arguments = string.Format(" {0} {1} ", this.StartInfo.Arguments, this.InitMPlayerArgs);
           }

           if (this.SelectedChannel != null)
           {
              int aoIndex = this.StartInfo.Arguments.IndexOf("-ao ", 0, StringComparison.InvariantCultureIgnoreCase);
              if (aoIndex > 0 && aoIndex + 3 < this.StartInfo.Arguments.Length)
              {
                 string args = this.StartInfo.Arguments.Substring(0, aoIndex);
                 string restArgs = this.StartInfo.Arguments.Substring(aoIndex + 3).Trim();
                 int index2 = restArgs.IndexOf(" ");
                 string aoArg = restArgs.Substring(0, index2);
                 restArgs = restArgs.Substring(index2);

                 this.StartInfo.Arguments = string.Format(" {0} -ao {1} {2} ", args, aoArg, restArgs);
                 audioFilters.Add(string.Format("channels={0}", SelectedChannel.Value == AudioChannel.Left ? "2:2:0:0:0:1" : "2:2:1:0:1:1"));
              }
           }

           if (this.SelectedTrack != null)
           {
              this.StartInfo.Arguments = string.Format("{0} -aid {1} ", this.StartInfo.Arguments, this.SelectedTrack.Value);
           }

           if (!string.IsNullOrEmpty(this.StartInfo.Arguments) && position != 0)
           {
              this.StartInfo.Arguments = string.Format("{0} -ss {1:#.##}", this.StartInfo.Arguments, position);
           }

           if (this.IsMuted)
           {
              //this.StartInfo.Arguments += _originalAudioVolume == 0 || this.Volume == 0 ?
              //   " -volume 0 " : string.Format(" -volume {0:#.##} ", _originalAudioVolume * this.Volume / 100);
              this.StartInfo.Arguments += " -volume 0 ";
           }
           else
           {
              if (Is4OriginalAudio)
                 this.StartInfo.Arguments += this.Volume == 0 ?
                    " -volume 0 " : string.Format(" -volume {0:#.##} ", this.Volume);
              else
                 this.StartInfo.Arguments += this.Volume == 0 || _originalAudioVolume == 100 ?
                    " -volume 0 " : string.Format(" -volume {0:#.##} ", this.Volume * (1 - _originalAudioVolume / 100));
           }

           //this needs to be added at the end
           if (!string.IsNullOrEmpty(this.InitAudioFilter))
              audioFilters.Add(this.InitAudioFilter);
           if (this.VoiceRemoval)
           {
              audioFilters.Add("karaoke");
           }
           if (audioFilters.Count > 0)
           {
              StringBuilder audioFilter = new StringBuilder(" -af ");
              audioFilters.ForEach(a => audioFilter.Append(a + ","));
              this.StartInfo.Arguments += " " + audioFilter.ToString().TrimEnd(',');
           }

           this.StartInfo.Arguments += " " + this.PitchSetting;

           if (IsRunningInVM)
           {
              this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" -vo direct3d ", " -vo directx ");
           }

           if (!SettingAccessor.Setting.UseDefaultDemuxer && !string.IsNullOrEmpty(SettingAccessor.Setting.DemuxerType))
           {
              if (!this.StartInfo.Arguments.Contains(" -demuxer "))
              {
                 this.StartInfo.Arguments += string.Format(" -demuxer {0} ", SettingAccessor.Setting.DemuxerType);
              }
           }
           //else
           //{
           //   this.StartInfo.Arguments += string.Format(" -demuxer {0} ", "lavf");
           //}

           if (MediaInfo != null && MediaInfo.FrameRate.HasValue && MediaInfo.FrameRate.Value > 0)
           {
              if (!this.StartInfo.Arguments.Contains(" -fps "))
              {
                 this.StartInfo.Arguments += string.Format(" -fps {0:#.##} ", MediaInfo.FrameRate.Value);
              }
           }
           else
           {
              if (SettingAccessor.Setting.fps > 0)
              {
                 if (!this.StartInfo.Arguments.Contains(" -fps "))
                 {
                    this.StartInfo.Arguments += string.Format(" -fps {0:#.##} ", SettingAccessor.Setting.fps);
                 }
              }
           }

           if (!this.StartInfo.Arguments.Contains(" -nofontconfig "))
           {
              this.StartInfo.Arguments += " -nofontconfig ";
           }

           if (!this.StartInfo.Arguments.Contains(" -cache "))
           {
              this.StartInfo.Arguments += " -cache 8192 ";
           }

           if (SettingAccessor.Setting.DisableOSD)
           {
              this.StartInfo.Arguments += " -osdlevel 0 ";
           }

           if (SettingAccessor.Setting.EnableFrameDrop && 
              !this.StartInfo.Arguments.ToLowerInvariant().Contains("-framedrop "))
           {
              this.StartInfo.Arguments += " -framedrop ";
           }

           if (SettingAccessor.Setting.EnableMultiThread &&
              Environment.ProcessorCount > 1 &&
              !this.StartInfo.Arguments.ToLowerInvariant().Contains("-lavdopts ") &&
              (!string.IsNullOrEmpty(MediaInfo.Codec) && MediaInfo.Codec.Contains("264")))
           {
              if (SettingAccessor.Setting.DisableLoopFilter)
              {
                 this.StartInfo.Arguments += string.Format(" -lavdopts threads={0}:skiploopfilter=nonref:fast ", Environment.ProcessorCount);
              }
              else
              {
                 this.StartInfo.Arguments += string.Format(" -lavdopts threads={0} ", Environment.ProcessorCount);
              }
           }
           else if (SettingAccessor.Setting.DisableLoopFilter)
           {
              this.StartInfo.Arguments += " -lavdopts skiploopfilter=nonref:fast ";
           }

           //update vo
           try
           {
              if (!IsRunningInVM)
              {
                 string currentVOSetting = string.Empty;
                 Match match = Regex.Match(this.StartInfo.Arguments, @".*[\s]+(-vo[\s]+[^\s]+)[\s]+.*", RegexOptions.IgnoreCase);
                 if (match.Success)
                 {
                    currentVOSetting = match.Groups[1].Captures[0].Value;
                 }

                 if (!string.IsNullOrEmpty(currentVOSetting) &&
                    !currentVOSetting.ToLowerInvariant().Contains("null"))
                 {
                    bool hasComma = currentVOSetting.Contains(',');
                    string newVOSetting = string.Empty;
                    if (SettingAccessor.Setting.UseDirectX)
                    {
                       newVOSetting = " -vo directx" + (SettingAccessor.Setting.DisableAcceleration ? ":noaccel " : (hasComma ? ", " : " "));
                       if (SettingAccessor.Setting.AutoAdjustVideoAdapter &&
                          VideoAdapterID >= 0)
                       {
                          newVOSetting += string.Format("  -adapter {0}  ", VideoAdapterID);
                       }
                    }
                    else
                       newVOSetting = " -vo direct3d" + (hasComma ? ", " : " ");

                    this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(currentVOSetting, newVOSetting);
                 }
              }
           }
           catch (Exception ex)
           {
              LocalLog.WriteMessage(ex);
           }

           if (SettingAccessor.Setting.UseCoreAVC4HDVideo)
           {              
              this.StartInfo.Arguments += " -vc coreserve, ";
           }

           if (!string.IsNullOrEmpty(SettingAccessor.Setting.DeinterlaceSetting) &&
              !this.Is4OriginalAudio)
           {
              string option = string.Empty;
              switch (SettingAccessor.Setting.DeinterlaceSetting)
              {
                 case "yadif  normal":
                    option = "yadif";
                    break;
                 case "yadif double framerate":
                    option = "yadif=1";
                    break;
                 case "kerndeint":
                    option = "kerndeint=5";
                    break;
                 case "linear blend":
                    option = "pp=lb";
                    break;
                 case "lowpass5":
                    option = "pp=l5";
                    break;
            
              }
              if (!string.IsNullOrEmpty(option))
                 this.StartInfo.Arguments = this.StartInfo.Arguments.Replace("-vf-add screenshot", string.Format("-vf-add {0} -vf-add screenshot", option));
           }

           if (Is4OriginalAudio || !SettingAccessor.Setting.EnableSubtitle)
           {
              this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(SettingAccessor.SubtitleSetting, string.Empty);
           }
           else
           {
              if (SettingAccessor.Setting.UseEmbeddedFonts)
              {
                 if (!this.StartInfo.Arguments.ToLowerInvariant().Contains(" -embeddedfonts "))
                    this.StartInfo.Arguments += " -embeddedfonts ";
              }
              else
              {
                 this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" -embeddedfonts ", " ");
              }
           }

           if (SettingAccessor.Setting.UseSelectedAudioDevice)
           {
              string aoSetting = string.Format(" -ao dsound:device={0} ", SettingAccessor.Setting.SelectedAudioDevice);
              if (this.StartInfo.Arguments.Contains(" -ao dsound "))
              {
                 this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" -ao dsound ", aoSetting);
              }
              else
              {
                 this.StartInfo.Arguments += aoSetting;
              }
           }

           if (SettingAccessor.Setting.UseSoftVolume)
           {
              if (!this.StartInfo.Arguments.Contains(" -softvol "))
              {
                 string softVolMax = string.Format(" -softvol -softvol-max {0} ", SettingAccessor.Setting.SoftVolumeMax);
                 this.StartInfo.Arguments += softVolMax;
              }
           }

           if (SettingAccessor.Setting.UseMPlayer2)
           {
              this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" -nofontconfig ", " ");
           }

           //enforce , after directx or direct3d
           if (this.StartInfo.Arguments.Contains(" direct3d "))
              this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" direct3d ", " direct3d, ");
           else if (this.StartInfo.Arguments.Contains(" directx "))
              this.StartInfo.Arguments = this.StartInfo.Arguments.Replace(" directx ", " directx, ");
        }

        public void Seek(double position)
        {
           //seek <value> [type]
           //Seek to some place in the movie.
           //0 is a relative seek of +/- <value> seconds (default).
           //1 is a seek to <value> % in the movie.
           //2 is a seek to an absolute position of <value> seconds.

           if (_fileStartTime <= 0.1)
           {
              TimePositionRetrieved = DateTime.MinValue;
              if (!this.HasExited && _input != null)
              {
                 lock (_input)
                 {
                    if (SettingAccessor.Setting.DebugLevel > 0)
                       LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + string.Format("seek {0:#.###} 2 ", position));
                    Debug.WriteLine(this.GetHashCode().ToString() + ">" + string.Format("seek {0:#.###} 2 ", position));
                    if (Math.Abs(position) < 0.01)
                       _input.WriteLine("seek 0 2 ");
                    else
                       _input.WriteLine("seek {0:#.###} 2 ", position);
                 }
              }
           }
           else 
           {
              double relativePostion = position - _currentReplayPosition;
              TimePositionRetrieved = DateTime.MinValue;
              if (!this.HasExited && _input != null)
              {
                 lock (_input)
                 {
                    if (SettingAccessor.Setting.DebugLevel > 0)
                       LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + string.Format("seek {0:#.###} 0 ", relativePostion));
                    Debug.WriteLine(this.GetHashCode().ToString() + ">" + string.Format("seek {0:#.###} 0 ", relativePostion));
                    if (Math.Abs(relativePostion) < 0.01)
                       _input.WriteLine("seek 0 1 ");
                    else
                       _input.WriteLine("seek {0:#.###} 0 ", relativePostion);
                 }
              }
           }
        }

        public void SeekRelative(double offset)
        {
           //seek <value> [type]
           //Seek to some place in the movie.
           //0 is a relative seek of +/- <value> seconds (default).
           //1 is a seek to <value> % in the movie.
           //2 is a seek to an absolute position of <value> seconds.

           TimePositionRetrieved = DateTime.MinValue;
           if (!this.HasExited && _input != null)
           {
              if (offset == 0)
                 return;
              else
              {
                 lock (_input)
                 {
                    if (SettingAccessor.Setting.DebugLevel > 0)
                       LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + string.Format("seek {0:#.###}  ", offset));
                    _input.WriteLine("seek {0:#.###}  ", offset);
                 }
              }
           }
        }

        public void Pause(bool pauseOn)
        {
           Pause(pauseOn, true);
        }

        public void Pause(bool pauseOn, bool raiseEvent)
        {
           Paused = pauseOn;
           if (!this.HasExited)
           {
              lock (_input)
              {
                 if (SettingAccessor.Setting.DebugLevel > 0)
                    LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + "pause");
                 _input.WriteLine("pause ");
              }
              if (raiseEvent && OnPlayerPausedChanged != null)
              {
                 OnPlayerPausedChanged(this, pauseOn ? null : new EventArgs());
              }
           }
        }

        public void Stop()
        {
            if (!this.HasExited)
            {
                //TODO: somehow not working
               lock (_input)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + "stop");
                  _input.WriteLine("stop  ");
               }
            }
        }

        public void Quit()
        {
            if (!this.HasExited)
            {
               lock (_input)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + "quit");
                  _input.WriteLine("quit ");
               }
            }
        }

        public void Mute(bool muteOn)
        {
            if (!this.HasExited)
            {
               lock (_input)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + string.Format("mute {0}", muteOn ? 1 : 0));
                  _input.WriteLine("mute {0}", muteOn ? 1 : 0);
               }
            }
            IsMuted = muteOn;
        }

        public void SetVolume(double volume)
        {
            if (!this.HasExited)
            {
               //most likely when both are zero
               if (Volume == volume)
                  return;

               Volume = volume;
               lock (_input)
               {
                  if (SettingAccessor.Setting.DebugLevel > 0)
                     LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + string.Format("volume {0} 1\n", Convert.ToInt32(volume)));
                  _input.WriteLine("volume {0} 1\n", Convert.ToInt32(volume));
               }
               if (volume > 0)
                  IsMuted = false;
            }
        }

        public void SwitchAudioTrack()
        { }

        public void SwitchAudioChannel()
        { }

        public void SwitchAudio(AudioChannel? selectedChannel, int? selectedTrack, bool voiceRemoval)
        {
            SelectedChannel = selectedChannel;
            SelectedTrack = selectedTrack;
            VoiceRemoval = voiceRemoval;
        } 
        #endregion

       /// <summary>
       /// Flag indicate if console mplayer has raised the event of mplayer being scanning font
       /// </summary>
        private bool _scanFontWarned = false;

        private readonly TimeSpan ScreenSaverTimeInterval = TimeSpan.FromMinutes(5);
        private bool _sizeFromOutput = false;
        void ConsoleMPlayer_OutputDataReceived(object sender, DataReceivedEventArgs e)
        {
           if (string.IsNullOrEmpty(e.Data))
              return;

           //Debug.WriteLine(e.Data);
           //LocalLog.WriteMessage(e.Data);

           if (e.Data.StartsWith("ID_START_TIME="))
           {
              try
              {
                 _fileStartTime = float.Parse(e.Data.Substring(14), CultureInfo.InvariantCulture);
              }
              catch 
              {
                 Debug.WriteLine(e.Data);
              }
              return;
           }

           if (e.Data.StartsWith("ANS_TIME_POSITION="))
           {
              try
              {
                 DateTime now = DateTime.Now;

                 _currentReplayPosition = float.Parse(e.Data.Substring(18), CultureInfo.InvariantCulture) - _fileStartTime;
                 TimePositionRetrieved = now;
                 if (OnCurrentReplayPositionChanged != null)
                    OnCurrentReplayPositionChanged(this, new PositionEventArgs(_currentReplayPosition));

                 //disable screensaver
                 if (now - _lastScreenClick > ScreenSaverTimeInterval)
                 {
                    SendInputClass.Click();
                    _lastScreenClick = now;
                 }
              }
              catch (Exception ex)
              {
                 //throw (new Exception(""));
                 Debug.WriteLine(ex.Message);
                 Debug.WriteLine(ex.StackTrace);
              }

              return;
           }

           if (e.Data.Contains("Scanning file"))
           {
              if (OnPlayerScanFont != null)
                 OnPlayerScanFont(e.Data, null);
              _scanFontWarned = true;
           }

           if (_scanFontWarned &&
              !e.Data.Contains("Scanning file"))
           {
              if (OnPlayerScanFont != null)
                 OnPlayerScanFont(null, null);
              _scanFontWarned = false;
           }

            //Debug.WriteLine(string.Format("{0}.{1}>", DateTime.Now.Second, DateTime.Now.Millisecond) +
            //   this.GetHashCode().ToString() + "\tMPlayer: "+ e.Data);
            if (SettingAccessor.Setting.DebugLevel > 0)
               LocalLog.WriteMessage(this.GetHashCode().ToString() + ">" + e.Data);

            if (e.Data.StartsWith("Playing "))
            {
               bool nameMatch = true;
               if (SettingAccessor.Setting.PassLongFileNameToMPlayer)
                  nameMatch = e.Data.Contains(Path.GetFileNameWithoutExtension(MediaFile));
               else
               {
                  //try to locate file
                  string path = e.Data.Substring("Playing ".Length);
                  if (path.Contains("?"))
                  {
                     try
                     {
                        using (var file = System.IO.File.OpenRead(path))
                        { }
                     }
                     catch
                     {
                        nameMatch = false;
                     }
                  }
               }
               if (!nameMatch)
               {
                  if (OnLocaleWarning != null && !_localWarningFired)
                  {
                     _localWarningFired = true;
                     OnLocaleWarning(this, null);
                  }
               }
            }

            if (e.Data.StartsWith("Starting playback..."))
            {
               Started = true;
               if (OnPlayerStarted != null)
               {
                  OnPlayerStarted(this, null);
               }
            }
            else
            {
               if (e.Data.StartsWith("ID_VIDEO_HEIGHT="))
               {
                  if (MediaInfo.Height == null)
                  {
                     try
                     {
                        MediaInfo.Height = int.Parse(e.Data.Substring(16), CultureInfo.InvariantCulture);
                        if (OnVideSizeUpdated != null)
                        {
                           OnVideSizeUpdated(this, null);
                        }
                        _sizeFromOutput = true;
                     }
                     catch (Exception ex)
                     {
                        //throw (new Exception(""));
                        Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                     }
                  }
               }
               else if (e.Data.StartsWith("ID_VIDEO_WIDTH="))
               {
                  if (MediaInfo.Width == null)
                  {
                     try
                     {
                        MediaInfo.Width = int.Parse(e.Data.Substring(15), CultureInfo.InvariantCulture);
                        if (OnVideSizeUpdated != null)
                        {
                           OnVideSizeUpdated(this, null);
                        }
                        _sizeFromOutput = true;
                     }
                     catch (Exception ex)
                     {
                        //throw (new Exception(""));
                        Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                     }
                  }
               }
               else if (e.Data.StartsWith("VO: "))
               {
                  if (MediaInfo.Height == null || MediaInfo.Width == null || _sizeFromOutput)
                  {
                     try
                     {
                        Match match = Regex.Match(e.Data, @"=> (\d*)x(\d*) ");
                        if (match.Success && match.Groups.Count == 3)
                        {
                           MediaInfo.Width = Convert.ToInt32(match.Groups[1].Value);
                           MediaInfo.Height = Convert.ToInt32(match.Groups[2].Value);
                           if (OnVideSizeUpdated != null)
                           {
                              OnVideSizeUpdated(this, null);
                           }
                        }
                     }
                     catch (Exception ex)
                     {
                        //throw (new Exception(""));
                        Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                     }
                  }
               }
               else if (e.Data.StartsWith("ID_LENGTH="))
               {
                  try
                  {
                     if (MediaInfo.Duration == null)
                     {
                        try
                        {
                           MediaInfo.Duration = Convert.ToSingle(e.Data.Substring(10), new CultureInfo("en-US"));

                           if (OnMediaLengthUpdated != null)
                           {
                              OnMediaLengthUpdated(this, null);
                           }
                        }
                        catch (Exception ex)
                        {
                           //throw (new Exception(""));
                           Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                        }
                     }
                     //else if (PlayingMyPerformance != null && PlayingMyPerformance.Length == null)
                     //{

                     //    PlayingMyPerformance.Length = Convert.ToSingle(e.Data.Substring(10));

                     //    if (OnMediaLengthUpdated != null)
                     //    {
                     //        OnMediaLengthUpdated(this, null);
                     //    }
                     //}
                  }
                  catch (Exception ex)
                  {
                     //throw (new Exception(""));
                     Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                  }
               }
               else if (e.Data.Contains("Video: no video") &&
                  this.StartInfo.Arguments.ToLowerInvariant().Contains("direct3d") &&
                  MediaInfo.Width != null && MediaInfo.Width.Value > 0)
               {
                  //raise warning for direct3d driver failure
                  //TODO
                  //System.Windows.Forms.MessageBox.Show("Try directx driver.");
                  if (OnDirect3dFailureWarning != null)
                  {
                     OnDirect3dFailureWarning(this, null);
                  }
               }
               else if (e.Data.StartsWith("ID_AUDIO_ID="))
               {
                  try
                  {
                     int id = int.Parse(e.Data.Substring(12), CultureInfo.InvariantCulture);
                     _audioTracksFromMPlayerOutput.Add(id);

                     if (MediaInfo.AidAcc.HasValue &&
                        MediaInfo.AidOrg.HasValue &&
                        MediaInfo.AidAcc.Value >= 0 &&
                        MediaInfo.AidOrg.Value >= 0 &&
                        MediaInfo.AidAcc.Value != MediaInfo.AidOrg.Value &&
                        this.SelectedTrack.HasValue &&
                        this.SelectedTrack.Value >= 0 &&
                        _audioTracksFromMPlayerOutput.Count > 1 &&
                        !_audioTracksFromMPlayerOutput.Contains(this.SelectedTrack.Value))
                     {
                        _audioTracksFromMPlayerOutput = (from i in _audioTracksFromMPlayerOutput
                                                         orderby i
                                                         select i).ToList();

                        if (OnAudioTrackMismatchWarning != null)
                        {
                           OnAudioTrackMismatchWarning(this, 
                              new AudioTrackEventArg() 
                              {  AudioTracksFromMPlayerOutput = _audioTracksFromMPlayerOutput});
                        }
                     }
                  }
                  catch (Exception ex)
                  {
                     //throw (new Exception(""));
                     Debug.WriteLine(ex.Message + "\n" + ex.StackTrace);
                  }
               }
            }
        }

        /// <summary>
        /// Ask for the seconds of current position, value will be updated in event CurrentReplayPositionChanged
        /// </summary>
        public void TryGetCurrentTimePosition()
        {
           try
           {
              if (_input != null && !Paused && !this.HasExited)
              {
                 lock (_input)
                 {
                    //Thread thread = new Thread(() => { _input.WriteLine("get_time_pos "); });
                    //thread.SetApartmentState(ApartmentState.STA);
                    //thread.IsBackground = true;
                    //thread.Start();

                    _input.WriteLine("get_time_pos ");
                    //_input.WriteLine();
                 }
              }
           }
           catch (Exception ex)
           {
              Debug.WriteLine(ex.Message);
              Debug.WriteLine(ex.StackTrace);
           }
        }

        public void ChangePlayer()
        {
            bool isPlaying = false;
            if (!this.HasExited)
            {
                //seek to end to stop the player
                Stop();

                if (!this.HasExited)
                {
                    this.Kill();
                    this.WaitForExit();
                    isPlaying = true;
                }
            }
            this.StartInfo.FileName = SettingAccessor.Setting.MPlayerPath;

            if (isPlaying)
                this.Play(MediaFile, ExtraAudioFile, MediaInfo, 0);
        }

        public void TryToReadAllOutput(object output)
        {
           try
           {
              this.StartInfo.Domain = "";
              this.StartInfo.ErrorDialog = true;
              this.StartInfo.LoadUserProfile = false;
              this.StartInfo.Password = null;
              this.StartInfo.StandardErrorEncoding = null;
              this.StartInfo.StandardOutputEncoding = null;
              this.StartInfo.UserName = "";

              List<string> info = output as List<string>;
              this.StartInfo.Arguments = info[0];
              this.Start();

              _input = this.StandardInput;
              _input.AutoFlush = true;
              _output = this.StandardOutput;
              //_error = this.StandardError;

              Started = true;

#if DEBUG
              LocalLog.WriteMessage("try read starts");
              LocalLog.WriteMessage(this.StartInfo.FileName);
              LocalLog.WriteMessage(this.StartInfo.Arguments);
#endif

              int count = 0;
              while (true)
              {
                 count++;
                 if (count > 300)
                    break;
                 string line = _output.ReadLine();
#if DEBUG
                 LocalLog.WriteMessage(line);
#endif
                 info.Add(line);
                 Debug.WriteLine(line);
                 if (!string.IsNullOrEmpty(line) &&
                    line.StartsWith("Exiting", StringComparison.CurrentCultureIgnoreCase))
                    break;
              }

              this.Stop();
           }
           catch (Exception ex) { LocalLog.WriteMessage(ex); }

#if DEBUG
           LocalLog.WriteMessage("read end");
#endif
        }

        public string TakeScreenshot()
        {
           string fileName = string.Empty;

           List<string> shots = new List<string>(Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "shot*.png", SearchOption.TopDirectoryOnly));

           if (_input == null)
              return null;

           lock (_input)
           {
              _input.WriteLine("screenshot 0 ");
           }

           int count = 0;
           bool shotCreated = false;
           while (count < 10 && !shotCreated)
           {
              string[] shots2 = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, "shot*.png", SearchOption.TopDirectoryOnly);
              if (shots.Count < shots2.Length)
              {
                 foreach (string file in shots2)
                 {
                    if (!shots.Contains(file))
                    {
                       shotCreated = true;
                       fileName = file;
                       break;
                    }
                 }
              }
              else
              {
                 System.Threading.Thread.Sleep(100);
                 count++;
              }
           }

           return fileName;
        }

        public bool IsVMMachine()
        {
           try
           {
              Microsoft.Win32.RegistryKey hklm = Microsoft.Win32.Registry.LocalMachine;
              hklm = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Virtual Machine\Guest\Parameters");
              if (hklm != null)
              {
                 object name = hklm.GetValue("VirtualMachineName");
                 if (name != null && !string.IsNullOrEmpty(name.ToString()))
                    return true;
              }
           }
           catch (Exception ex)
           {
              Debug.WriteLine("Failed to validate if the machine is a HyperV virtual machine, error: " + ex.Message);              
           }

           try
           {
              ManagementObjectSearcher mgtObjSearcher = new ManagementObjectSearcher(@"root\CIMV2", "SELECT SerialNumber FROM Win32_BIOS");

              foreach (ManagementObject obj in mgtObjSearcher.Get())
              {
                 string serialNumber = string.Format("{0}", obj["SerialNumber"]);
                 if (serialNumber.StartsWith("vmware", StringComparison.InvariantCultureIgnoreCase))
                    return true;
                 break;
              }
           }
           catch (Exception ex)
           {
              Debug.WriteLine("Failed to validate if the machine is a VMware virtual machine, error: " + ex.Message);
           }

           return false;
        }
    }

    public class AudioTrackEventArg : EventArgs
    {
       public List<int> AudioTracksFromMPlayerOutput { get; set; }
    }
}
