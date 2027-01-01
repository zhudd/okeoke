using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Linq;
using System.IO;

namespace OkeOke.ZMPlayer
{
   public class MediaFileHelper
   {
      private static bool GetVideoInfoUsingMPlayer(ref MediaInfo mediaInfo)
      {
         ConsoleMPlayer player = new ConsoleMPlayer(SettingAccessor.GetMPlayerPath(), AppDomain.CurrentDomain.BaseDirectory);

         string shortName = mediaInfo.Path;
         if (!SettingAccessor.Setting.PassLongFileNameToMPlayer)
         {
            try
            {
               string path = System.IO.Path.GetFullPath(mediaInfo.Path);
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

         //"-endpos 0.00001" is used to make it exit asap
         player.StartInfo.Arguments = SettingAccessor.Setting.UseMPlayer2 ?
            string.Format("  -identify -vo null -ao null -endpos 0.00001 \"{0}\" ", shortName) :
            string.Format("  -identify -vo null -ao null -endpos 0.00001 \"{0}\" -nofontconfig ", shortName);

         
         System.Threading.Thread thread = new System.Threading.Thread(player.TryToReadAllOutput);
         thread.IsBackground = true;

         List<string> info = new List<string>();
         info.Add(player.StartInfo.Arguments);
         thread.Start(info);

         player.Quit();

         int counter = 0;
         while (thread.IsAlive)
         {
            if (counter > 200)
            {
               thread.Abort();
               break;
            }
            System.Threading.Thread.Sleep(10);
            counter++;
         }

         try
         {
            if (player.Started && thread.IsAlive)
            {
               player.Kill();
            }
         }
         catch (Exception ex)
         {
            System.Diagnostics.Debug.WriteLine(ex.Message + ex.StackTrace);
            LocalLog.WriteMessage(ex);
         }

         try
         {
            MediaInfo newRecord = new MediaInfo();
            bool started = false;

            if (info.Count == 0)
               return false;

            //Codec, Length, Width, Height, AudioTrackNum, AidOrg, AidAcc
            for (int i = 0; i < info.Count; i++)
            {
               if (info[i].StartsWith("ID_AUDIO_ID="))
               {
                  newRecord.AudioTracks.Add(Convert.ToInt32(info[i].Substring(12)));
               }
               else if (info[i].StartsWith("ID_VIDEO_CODEC="))//("ID_DEMUXER="))
               {
                  newRecord.Codec = info[i].Substring(15);
               }
               else if (info[i].StartsWith("ID_VIDEO_HEIGHT="))
               {
                  newRecord.Height = Convert.ToInt32(info[i].Substring(16));
               }
               else if (info[i].StartsWith("ID_VIDEO_WIDTH="))
               {
                  newRecord.Width = Convert.ToInt32(info[i].Substring(15));
               }
               else if (info[i].StartsWith("ID_LENGTH="))
               {
                  newRecord.Duration = Convert.ToSingle(info[i].Substring(10), new CultureInfo("en-US"));
               }
               else if (info[i].StartsWith("Starting playback..."))
               {
                  started = true;
               }
               else if (started && info[i].StartsWith("VO: "))
               {
                  //Starting playback...
                  //VDec: vo config request - 480 x 480 (preferred colorspace: Mpeg PES)
                  //VDec: using Mpeg PES as output csp (no 0)
                  //Movie-Aspect is 1.33:1 - prescaling to correct movie aspect.
                  //ID_VIDEO_ASPECT=1.3333
                  //VO: [null] 480x480 => 640x480 Mpeg PES
                  Match match = Regex.Match(info[i], @"=> (\d*)x(\d*) ");
                  if (match.Success && match.Groups.Count == 3)
                  {
                     newRecord.Width = Convert.ToInt32(match.Groups[1].Value);
                     newRecord.Height = Convert.ToInt32(match.Groups[2].Value);
                  }
               }
               else if (info[i].StartsWith("ID_AUDIO_NCH="))
               {
                  int count = 0;
                  if (int.TryParse(info[i].Substring(13), NumberStyles.Integer, CultureInfo.InvariantCulture, out count))
                     newRecord.ChannelCount = count;

                  //if (info[i].Contains(" 1 ch"))
                  //   newRecord.ChannelCount = 1;
                  //else
                  //   newRecord.ChannelCount = 2;
               }
               else
               {
                  System.Diagnostics.Debug.WriteLine(info[i]);
               }
            }

            if ((newRecord.AudioTracks.Count == 0 ||
                newRecord.Duration == null ||
                newRecord.Duration.Value == 0) && (newRecord.Codec == null || !newRecord.Codec.Contains("264")))
               return false;

            mediaInfo.Codec = newRecord.Codec;
            mediaInfo.Duration = newRecord.Duration;
            mediaInfo.Width = newRecord.Width;
            mediaInfo.Height = newRecord.Height;
            mediaInfo.AudioTracks = newRecord.AudioTracks;
            mediaInfo.ChannelCount = newRecord.ChannelCount;

            //defaultly, set original track to 2nd AID or right channel, and accompany track to 1st AID or left channel.
            if (mediaInfo.AudioTracks.Count > 1)
            {
               mediaInfo.AudioTracks = (from i in mediaInfo.AudioTracks
                                        orderby i
                                        select i).ToList();

               mediaInfo.AidOrg = mediaInfo.AudioTracks[0];
               mediaInfo.AidAcc = mediaInfo.AudioTracks[1];
            }
            else
            {
               if (mediaInfo.ChannelCount == 1)
               {
                  mediaInfo.AidOrg = (int)AudioChannel.Left;
                  mediaInfo.AidAcc = (int)AudioChannel.Left;
               }
               else
               {
                  mediaInfo.AidOrg = (int)AudioChannel.Left;
                  mediaInfo.AidAcc = (int)AudioChannel.Right;
               }
            }
            return true;
         }
         catch
         {
            return false;
         }
      }

      public static bool GetAudioDevicesUsingMPlayer(string sampleMedia, out Dictionary<int, string> devices)
      {
         devices = new Dictionary<int, string>();
         ConsoleMPlayer player = new ConsoleMPlayer(SettingAccessor.GetMPlayerPath(), AppDomain.CurrentDomain.BaseDirectory);

         string shortName = sampleMedia;
         if (!SettingAccessor.Setting.PassLongFileNameToMPlayer)
         {
            try
            {
               string path = System.IO.Path.GetFullPath(sampleMedia);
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

         //"-endpos 0.00001" is used to make it exit asap
         player.StartInfo.Arguments = string.Format("    -vo null -v -endpos 0.00001 \"{0}\" -nofontconfig -volume 0 ", shortName);

         System.Threading.Thread thread = new System.Threading.Thread(player.TryToReadAllOutput);
         thread.IsBackground = true;

         List<string> info = new List<string>();
         info.Add(player.StartInfo.Arguments);
         thread.Start(info);

         player.Quit();

         int counter = 0;
         while (thread.IsAlive)
         {
            if (counter > 200)
            {
               thread.Abort();
               break;
            }
            System.Threading.Thread.Sleep(10);
            counter++;
         }

         try
         {
            if (player.Started && thread.IsAlive)
            {
               player.Kill();
            }
         }
         catch (Exception ex)
         {
            System.Diagnostics.Debug.WriteLine(ex.Message + ex.StackTrace);
         }

         try
         {
            bool listDeviceStarted = false;

            if (info.Count == 0)
               return false;

            //Codec, Length, Width, Height, AudioTrackNum, AidOrg, AidAcc
            for (int i = 0; i < info.Count; i++)
            {
               if (!listDeviceStarted &&
                  info[i].StartsWith("ao_dsound: Output Devices:", StringComparison.InvariantCultureIgnoreCase))
               {
                  listDeviceStarted = true;
               }
               else if (listDeviceStarted)
               {
                  string[] parts = info[i].Split(' ');
                  int id;
                  if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                  {
                     string device = info[i].Substring(parts[0].Length).Trim();
                     devices[id] = device;
                  }
                  else
                     break;
               }
            }

            return devices.Count > 0;
         }
         catch
         {
            return false;
         }
      }

      public static bool GetVideoInfo(ref MediaInfo mediaInfo)
      {
         LRCFile lrc;
         return GetVideoInfo(ref mediaInfo, out lrc);
      }

      public static bool GetVideoInfo(ref MediaInfo mediaInfo, out LRCFile lrc)
      {
         lrc = null;
         try
         {
            string ext = Path.GetExtension(mediaInfo.Path).ToUpperInvariant().TrimStart('.');

            if (ext == "MID" || ext == "KAR")
            {
               GetVideoInfoUsingMIDIFileReader(ref mediaInfo, out lrc);
            }
            else if (ext == "ZIP")
            { 
               //do nothing
            }
            else
            {
               GetVideoInfoUsingMPlayer(ref mediaInfo);
            }

            return true;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return false;
         } 
      }

      public static void GetVideoInfoUsingMIDIFileReader(ref MediaInfo mediaInfo, out LRCFile lrc)
      {
         string report;
         TimeSpan mediaDuration = TimeSpan.FromSeconds(0);
         MidiFileReader.ReadFile(mediaInfo.Path, out report, out lrc, out mediaDuration);
         if (mediaDuration != TimeSpan.FromSeconds(0))
         {
            mediaInfo.Duration = Convert.ToSingle(mediaDuration.TotalSeconds);
         }
      }
   }
}
