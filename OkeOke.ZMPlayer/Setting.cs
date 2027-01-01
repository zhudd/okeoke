using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.ZMPlayer
{
    [DataContract]
    public class Setting
    {
        [DataMember]
        public string MPlayerArgs { get; set; }

        [DataMember]
        public string WinXPMPlayerArgs { get; set; }

        [DataMember]
        public string VistaMPlayerArgs { get; set; }

        [DataMember]
        public string MPlayerPath { get; set; }

        [DataMember]
        public bool IsKaraokeMode { get; set; }

        [DataMember]
        public int DebugLevel { get; set; }

        [DataMember]
        public bool StretchFullScreen { get; set; }

        [DataMember]
        public double Volume { get; set; }

        [DataMember]
        public bool UseDefaultDemuxer { get; set; }

        [DataMember]
        public string DemuxerType { get; set; }

        [DataMember]
        public double fps { get; set; }

        [DataMember]
        public bool EnableMultiThread { get; set; }

        [DataMember]
        public int FontSize { get; set; }

        [DataMember]
        public string FontName { get; set; }

        [DataMember]
        public bool FontBold { get; set; }

        [DataMember]
        public string FontColor
        {
           get
           {
              return _fontColor;
           }
           set 
           {
              _fontColor = value;
              _drawingFontColor = null;
              _mediaFontColor = null;
              
           }
        }private string _fontColor;

       /// <summary>
       /// 0 upperleft, 1 lower left
       /// </summary>
        [DataMember]
        public int MessageLocation { get; set; }

        [DataMember]
        public int MessageDuration { get; set; }

        [DataMember]
        public int ShortMessageDuration { get; set; }

        [DataMember]
        public bool UseDirectX { get; set; }

        /// <summary>
        /// -vo directx:noaccel, used when UseDirectX==true only
        /// </summary>
        [DataMember]
        public bool DisableAcceleration { get; set; }

        [DataMember]
        public bool PassLongFileNameToMPlayer { get; set; }

        [DataMember]
        public bool DisableLoopFilter { get; set; }

        [DataMember]
        public bool UseCoreAVC4HDVideo { get; set; }

        [DataMember]
        public bool IntegratePlayerInMainUI { get; set; }

        [DataMember]
        public bool IsPreferPerformance { get; set; }


        #region DeinterlaceSetting
        //yadif  normal
//-vf-add yadif 
//Yet another deinterlacing filter
 

//yadif double framerate
//-vf-add yadif=1
//Yet another deinterlacing filter (double framerate)

//kerndeint
//-vf-add kerndeint=5 
// Donald Graft’s adaptive kernel deinterlacer. Deinterlaces parts of a video if a configurable threshold is exceeded.


//linear blend
//-vf-add pp=lb 
//Linear blend deinterlacing filter that deinterlaces the given block by filtering all lines with a (1 2 1) filter.


//lowpass5
//-vf-add pp=l5
        //Vertically applied FIR lowpass deinterlacing filter that deinterlaces the given block by filtering all lines with a (-1 2 6 2 -1) filter.
        #endregion
        [DataMember]
        public string DeinterlaceSetting { get; set; }

        [DataMember]
        public bool UseEmbeddedFonts { get; set; }

        [DataMember]
        public bool EnableSubtitle { get; set; }

 //      −osdlevel <0−3> (MPlayer only)
 //Specifies which mode the OSD should start in.
 //0  subtitles only
 //1  volume + seek (default)
 //2  volume + seek + timer + percentage
 //3  volume + seek + timer + percentage + total time

        [DataMember]
        public bool DisableOSD { get; set; }

        [DataMember]
        public bool EnableFrameDrop { get; set; }

        [DataMember]
        public bool UseMPlayer2 { get; set; }

        public System.Drawing.Color DrawingFontColor
        {
           get
           {
              if (_drawingFontColor == null)
              {
                 if (FontColor.StartsWith("#"))
                    _drawingFontColor = System.Drawing.Color.FromArgb(Convert.ToInt32(SettingAccessor.Setting.FontColor.Substring(1), 16));
                 else
                    _drawingFontColor = System.Drawing.Color.FromName(SettingAccessor.Setting.FontColor);
              }
              return _drawingFontColor.Value;
           }
        }private System.Drawing.Color? _drawingFontColor = null;

        public System.Windows.Media.Color MediaFontColor
        {
           get
           {
              if (_mediaFontColor == null)
              {
                 System.Drawing.Color color1;
                 if (FontColor.StartsWith("#"))
                    color1 = System.Drawing.Color.FromArgb(Convert.ToInt32(SettingAccessor.Setting.FontColor.Substring(1), 16));
                 else
                    color1 = System.Drawing.Color.FromName(SettingAccessor.Setting.FontColor);

                 _mediaFontColor = System.Windows.Media.Color.FromArgb(color1.A, color1.R, color1.G, color1.B);
              }
              return _mediaFontColor.Value;
           }
           set
           {
              _mediaFontColor = value;
           }
        }private System.Windows.Media.Color? _mediaFontColor = null;

        public System.Windows.Media.Color? LRCMediaFontColor
        {
           get
           {
              if (_lrcMmediaFontColor == null)
              {
                 System.Drawing.Color color1;
                 if (string.IsNullOrEmpty(LRCFontColor))
                    LRCFontColor = "Gold";

                 if (LRCFontColor.StartsWith("#"))
                    color1 = System.Drawing.Color.FromArgb(Convert.ToInt32(SettingAccessor.Setting.LRCFontColor.Substring(1), 16));
                 else
                    color1 = System.Drawing.Color.FromName(SettingAccessor.Setting.LRCFontColor);

                 _lrcMmediaFontColor = System.Windows.Media.Color.FromArgb(color1.A, color1.R, color1.G, color1.B);
              }
              return _lrcMmediaFontColor.Value;
           }
           set
           {
              _lrcMmediaFontColor = value;
           }
        }private System.Windows.Media.Color? _lrcMmediaFontColor = null;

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
        public bool UseSelectedAudioDevice { get; set; }

        [DataMember]
        public int SelectedAudioDevice { get; set; }

        [DataMember]
        public bool UseSoftVolume { get; set; }

        [DataMember]
        public int SoftVolumeMax { get; set; }

        [DataMember]
        public bool AutoNormVolume { get; set; }

       /// <summary>
       /// do not move mplayer to given wid
       /// </summary>
        [DataMember]
        public bool UseConsolePlayer { get; set; }

        public bool IsCommercialMode { get; set; }

        [DataMember]
        public bool AutoHideMouse { get; set; }

        [DataMember]
        public bool AutoAdjustVideoAdapter { get; set; }

        [DataMember]
        public bool FlipVideoAdapterID { get; set; }

        [DataMember]
        public bool DisableVolumeFadeIn { get; set; }
    }
}
