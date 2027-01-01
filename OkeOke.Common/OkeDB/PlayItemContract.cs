using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using OkeOke.Common;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Windows.Threading;
using System.Threading;
using System.Windows;

namespace OkeOke.Net
{
   [DataContract]
   public class PlayItemContract : INotifyPropertyChanged
   {
      /// <summary>
      /// Song recrod of the video/audio
      /// </summary>  
      [DataMember]
      public KTVContract KTV
      {
         get
         {
            return _ktv;
         }
         set
         {
            _ktv = value;
         }
      }
      private KTVContract _ktv { get; set; }

      [DataMember]
      public Guid ID { get; set; }

      public Guid MediaID
      {
         get 
         {
            if (_myPerformance != null)
               return _myPerformance.ID;
            else if (_ktv != null)
               return _ktv.ID.Value;
            else if (_mediaClip != null)
               return _mediaClip.ID.Value;

            return Guid.Empty;
         }
      }
 
      /// <summary>
      /// The user selects the song
      /// </summary>
      [DataMember]
      public OkerContract Oker
      {
         get
         {
            return _oker;
         }
         set
         {
            _oker = value;
         }
      }
      private OkerContract _oker;
 
      /// <summary>
      /// MyPerformance that contains the extra sound track
      /// </summary>
      [DataMember]
      public MyPerformanceContract MyPerformance
      {
         get
         {
            return _myPerformance;
         }
         set
         {
            _myPerformance = value;
         }
      }
      private MyPerformanceContract _myPerformance;
       
      /// <summary>
      /// The user selects the media file
      /// </summary>
      [DataMember]
      public MediaClipContract MediaClip
      {
         get
         {
            return _mediaClip;
         }
         set
         {
            _mediaClip = value;
         }
      }
      private MediaClipContract _mediaClip { get; set; }

      [DataMember]
      public double StartPosition { get; set; }

      /// <summary>
      /// ID of audio track for playback
      /// </summary>
      [DataMember]
      public int? SelectedAudioTrack
      {
         get { return _selectedAudioTrack; }
         set
         {
            _selectedAudioTrack = value;

         }
      }
      private int? _selectedAudioTrack { get; set; }

      /// <summary>
      /// only 1 channel
      /// </summary>
      public bool OnlyOneChannel
      {
         get
         {
            if (this.KTV != null)
               return this.KTV.AudioTrackNum == -1;
            else if (this.MediaClip != null)
               return this.MediaClip.AudioTracks == "-1";
            else
               return false;
         }
      }

      /// <summary>
      /// IDs of available audio tracks for playback
      /// </summary>
      [DataMember]
      public List<int> AudioTracks { get; set; }

      [DataMember]
      public AudioChannel? SelectedAudioChannel { get; set; }

      /// <summary>
      /// used for air remote
      /// </summary>
      public bool ReloadPending = false;

      [DataMember]
      public string Name
      {
         get
         {
            if (MyPerformance != null)
            {
               return Path.GetFileNameWithoutExtension(MyPerformance.Path);
            }
            else if (KTV != null)
            {
               return KTV.SongName;
            }
            else if (MediaClip != null)
            {
               return MediaClip.Name;
            }

            return string.Empty;
         }
         set 
         {
            //shouldn't get here
            _name = value;
         }
      }
      private string _name;

      /// <summary>
      /// remove vocal using software (mplayer)
      /// </summary>
      [DataMember]
      public bool VoiceRemoval { get; set; }

      [DataMember]
      public double Duration
      {
         get
         {
            try
            {
               if (MyPerformance != null)
                  return MyPerformance.Length.Value;

               if (this.KTV != null)
                  return this.KTV.Length.Value;

               if (MediaClip != null)
                  return MediaClip.Length.Value;
            }
            catch { }
            return 0;
         }
         set 
         {
            //shouldn't get here
            _duration = value;
         }
      }
      private double _duration;

      [DataMember]
      public bool IsPlaying
      {
         get { return _isPlaying; }
         set
         {
            if (_isPlaying != value)
            {
               _isPlaying = value;
               OnPropertyChanged("IsPlaying");
            }
         }
      }
      private bool _isPlaying;

      /// <summary>
      /// Is current playing
      /// </summary>
      [DataMember]
      public bool IsCurrent {get; set;}

      public PlayItemContract()
      { }

      public PlayItemContract(OkerContract oker, KTVContract ktv)
         : this(oker, ktv, null, null)
      {
         if (ktv.AidAcc != null)
         {
            if (ktv.AidAcc.Value >= 0)
            {
               AudioTracks.Add(ktv.AidAcc.Value);

               SelectedAudioTrack = ktv.AidAcc.Value;
            }
         }

         if (ktv.AidOrg != null)
         {
            if (ktv.AidOrg.Value >= 0)
               AudioTracks.Add(ktv.AidOrg.Value);
         }

         if (ktv.AidAcc != null && ktv.AidAcc < 0)
         {
            if (ktv.AidAcc == -3)
            {
               if (ktv.AidOrg.HasValue && ktv.AidOrg.Value > 0)
                  SelectedAudioTrack = ktv.AidOrg.Value;
               else
                  SelectedAudioTrack = 0;
               VoiceRemoval = true;
            }
            else
               SelectedAudioChannel = (AudioChannel)(ktv.AidAcc.Value);
         }
      }

      public PlayItemContract(OkerContract oker, MediaClipContract mediaClip)
         : this(oker, null, null, mediaClip)
      {
         AudioTracks = new List<int>();
         if (!string.IsNullOrEmpty(mediaClip.AudioTracks) &&
            mediaClip.AudioTracks != "-1")
         {
            string[] tracks = mediaClip.AudioTracks.Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string track in tracks)
            {
               AudioTracks.Add(Convert.ToInt32(track));
            }
         }
      }

      public PlayItemContract(OkerContract oker, KTVContract ktv, MyPerformanceContract myPerformance)
         : this(oker, ktv, myPerformance, null)
      {
      }

      public PlayItemContract(OkerContract oker, KTVContract ktv, MyPerformanceContract myPerformance, MediaClipContract mediaClip)
      {
         ID = Guid.NewGuid();

         this.KTV = ktv;
         this.Oker = oker;
         this.MyPerformance = myPerformance;
         this.MediaClip = mediaClip;

         AudioTracks = new List<int>();
         SelectedAudioTrack = null;
         SelectedAudioChannel = null;
         VoiceRemoval = false;

         StartPosition = 0;
      }

      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      protected void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
            handler(this, new PropertyChangedEventArgs(name));
         }
      }

      #endregion

      public object Clone()
      {
         PlayItemContract clone = new PlayItemContract(this.Oker, this.KTV, this.MyPerformance, this.MediaClip);

         clone._selectedAudioTrack = _selectedAudioTrack;
         clone.AudioTracks = (from k in AudioTracks select k).ToList();
         clone.ID = ID;
         clone.SelectedAudioChannel = SelectedAudioChannel;
         clone.SelectedAudioTrack = SelectedAudioTrack;
         clone.StartPosition = StartPosition;
         clone.VoiceRemoval = VoiceRemoval;

         return clone;
      }
   }
}
