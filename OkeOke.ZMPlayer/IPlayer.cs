using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.ZMPlayer
{
    public interface IPlayer
    {
        event EventHandler OnPlayerStarted;
        event EventHandler OnPlayerStopped;
        event EventHandler OnPlayerPausedChanged;

        event EventHandler<PositionEventArgs> OnCurrentReplayPositionChanged;
        event EventHandler OnVideSizeUpdated;
        event EventHandler OnMediaLengthUpdated;

        AudioChannel? SelectedChannel { get; set; }

        int? SelectedTrack { get; set; }

        /// <summary>
        /// add karaoke audio filter if it's true
        /// </summary>
        bool VoiceRemoval { get; set; }

        void Play(string mediaFile);
        void Seek(double position);
        void Pause(bool pauseOn);
        void Stop();
        void Mute(bool muteOn);
        void SetVolume(double volume);
        void SwitchAudioTrack();
        void SwitchAudioChannel();
        void SwitchAudio(AudioChannel? selectedChannel, int? selectedTrack, bool voiceRemoval);
        void ChangePlayer();
    }

    public class PositionEventArgs : EventArgs
    {
       public double Position { get; set; }

       public PositionEventArgs(double position) :
          base()
       {
          Position = position;
       }
    }
}
