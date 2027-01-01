using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.IO;
using System.Linq;
using System.Xml;
using OkeOke.Net.Utilities;
using OkeOke.Net.Converters;
using System.Windows.Threading;
using System.Timers;
using System.Threading;
using System.Windows;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   [DataContract]
   public class PlayItem : INotifyPropertyChanged, ICloneable
   {
      /// <summary>
      /// Song recrod of the video/audio
      /// </summary>       
      public KTV KTV
      {
         get
         {
            if (_ktv == null && _ktvID != null)
            {
               _ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == _ktvID);
               if (_ktv == null)
                  ReloadPending = true;
            }

            return _ktv;
         }
         set
         {
            _ktv = value;
            if (value != null)
               _ktvID = value.ID;
            else
               _ktvID = null;
         }
      }private KTV _ktv;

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

      [DataMember]
      private Guid? _ktvID;
      //{
      //   get { return KTV != null ? KTV.ID : null; }
      //   set
      //   {
      //      if (value != null)
      //      {
      //         try
      //         {
      //            KTV = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == value);
      //            //.FindKTVByID(StaticAccessor.OkeDBAccessor.Database, value).FirstOrDefault(); 
      //         }
      //         catch { }

      //         if (KTV == null)
      //            ReloadPending = true;
      //      }
      //   }
      //}

      /// <summary>
      /// The user selects the song
      /// </summary>
      public Oker Oker
      {
         get
         {
            if (_oker == null && _okerID != null)
            {
               _oker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(u => u.ID == _okerID);
            }

            return _oker;
         }
         set
         {
            _oker = value;
            if (value != null)
               _okerID = value.ID;
            else
               _okerID = null;
         }
      }
      private Oker _oker;

      [DataMember]
      private Guid? _okerID;
      //{
      //   get
      //   {
      //      if (Oker != null)
      //         return Oker.ID;
      //      else
      //         throw new Exception(Properties.Resources.N_UserNotFound);
      //   }
      //   set
      //   {
      //      if (value != null)
      //      {
      //         Oker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(u => u.ID == value);
      //      }
      //   }
      //}

      /// <summary>
      /// MyPerformance that contains the extra sound track
      /// </summary>
      public MyPerformance MyPerformance
      {
         get
         {
            if (_myPerformance == null && _myPerformanceID != null)
            {
               _myPerformance = StaticAccessor.OkeDBAccessor.Database.MyPerformance.FirstOrDefault(p => p.ID == _myPerformanceID);
               if (_myPerformance == null)
                  ReloadPending = true;
            }

            return _myPerformance;
         }
         set
         {
            _myPerformance = value;
            if (value != null)
               _myPerformanceID = value.ID;
            else
               _myPerformanceID = null;
         }
      }private MyPerformance _myPerformance;

      [DataMember]
      private Guid? _myPerformanceID;
      //{
      //   get
      //   {
      //      if (MyPerformance != null)
      //         return MyPerformance.ID;
      //      else
      //         return null;
      //   }
      //   set
      //   {
      //      if (value != null)
      //      {
      //         MyPerformance = StaticAccessor.OkeDBAccessor.Database.MyPerformance.FirstOrDefault(p => p.ID == value);

      //         if (MyPerformance == null)
      //            ReloadPending = true;
      //      }
      //   }
      //}

      /// <summary>
      /// The user selects the media file
      /// </summary>
      public MediaClip MediaClip
      {
         get
         {
            if (_mediaClip == null && _mediaClipSID != null)
            {
               _mediaClip = StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(m => m.SID == _mediaClipSID);
               if (_mediaClip == null)
                  ReloadPending = true;
            }

            return _mediaClip;
         }
         set
         {
            _mediaClip = value;
            if (value != null)
            {
               _mediaClipSID = value.SID;
               _mediaClipID = value.ID;
            }
            else
            {
               _mediaClipSID = null;
               _mediaClipID = null;
            }
         }
      }private MediaClip _mediaClip;

      //no more use, keep for backwards compatible
      [DataMember]
      private int? _mediaClipSID;
      //{
      //   get
      //   {
      //      if (MediaClip != null)
      //         return MediaClip.SID;
      //      else
      //         return null;
      //   }
      //   set
      //   {
      //      if (value != null)
      //      {
      //         MediaClip = StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(p => p.SID == value);
      //      }
      //   }
      //}

      [DataMember]
      private Guid? _mediaClipID;
      //{
      //   get { return MediaClip != null ? MediaClip.ID : null; }
      //   set
      //   {
      //      if (value != null)
      //      {
      //         MediaClip = StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(m => m.ID == value);
      //      }
      //   }
      //}

      [DataMember]
      public double StartPosition { get; set; }

      /// <summary>
      /// ID of audio track for playback
      /// </summary>
      public int? SelectedAudioTrack
      {
         get { return _selectedAudioTrack; }
         set
         {
            _selectedAudioTrack = value;

         }
      }
      [DataMember]
      private int? _selectedAudioTrack;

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
      public OkeOke.ZMPlayer.AudioChannel? SelectedAudioChannel { get; set; }

      /// <summary>
      /// used for air remote
      /// </summary>
      public bool ReloadPending = false;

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
      }

      /// <summary>
      /// remove vocal using software (mplayer)
      /// </summary>
      [DataMember]
      public bool VoiceRemoval { get; set; }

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
      }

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

      public bool IsRandomSelected = false;

      public PlayItem()
      { }

      public PlayItem(PlayItemContract contract)
      {
         ID = contract.ID;

         this.KTV = contract.KTV == null ? null : StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == contract.KTV.ID);
         this.Oker = contract.Oker == null ? null : StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(k => k.ID == contract.Oker.ID); ;
         this.MyPerformance = contract.MyPerformance == null ? null : StaticAccessor.OkeDBAccessor.Database.MyPerformance.FirstOrDefault(k => k.ID == contract.MyPerformance.ID); ;
         this.MediaClip = contract.MediaClip == null ? null : StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(k => k.ID == contract.MediaClip.ID); ;

         AudioTracks = new List<int>();
         SelectedAudioTrack = contract.SelectedAudioTrack;
         if (contract.SelectedAudioChannel == null)
            SelectedAudioChannel = null;
         else
            SelectedAudioChannel = (ZMPlayer.AudioChannel)(Enum.Parse(typeof(ZMPlayer.AudioChannel), contract.SelectedAudioChannel.ToString()));
         VoiceRemoval = contract.VoiceRemoval;

         StartPosition = 0;
      }

      public PlayItem(Oker oker, KTV ktv)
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
               SelectedAudioChannel = (OkeOke.ZMPlayer.AudioChannel)(ktv.AidAcc.Value);
         }
      }

      public PlayItem(Oker oker, MediaClip mediaClip)
         : this(oker, null, null, mediaClip)
      {
         AudioTracks = new List<int>();
         if (!string.IsNullOrEmpty(mediaClip.AudioTracks) &&
            mediaClip.AudioTracks != "-1")
         {
            string[] tracks = mediaClip.AudioTracks.Split(new char[] { ',' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
            foreach (string track in tracks)
            {
               AudioTracks.Add(Convert.ToInt32(track));
            }
         }
      }

      public PlayItem(Oker oker, KTV ktv, MyPerformance myPerformance)
         : this(oker, ktv, myPerformance, null)
      {
      }

      public PlayItem(Oker oker, KTV ktv, MyPerformance myPerformance, MediaClip mediaClip)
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

      public void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
            //dispatcher only works for wpf, not winform
            Dispatcher currentDispatcher = null;
            DispatcherObject dispatcherInvoker = handler.Target as DispatcherObject;

            if (dispatcherInvoker != null)
            {
               currentDispatcher = dispatcherInvoker.Dispatcher;

               if (currentDispatcher.Thread.ManagedThreadId != System.Threading.Thread.CurrentThread.ManagedThreadId)
               {
                  currentDispatcher.Invoke(handler, this, new PropertyChangedEventArgs(name));
                  return;
               }
            }

            handler(this, new PropertyChangedEventArgs(name));
         }
      }

      #endregion

      public object Clone()
      {
         PlayItem clone = new PlayItem(this.Oker, this.KTV, this.MyPerformance, this.MediaClip);

         clone._ktvID = _ktvID;
         clone._mediaClipID = _mediaClipID;
         clone._mediaClipSID = _mediaClipSID;
         clone._myPerformanceID = _myPerformanceID;
         clone._okerID = _okerID;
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
