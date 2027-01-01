using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.IO;

namespace OkeOke.Net.Utilities
{
   public class AudioHelper
   {
      public static void GetAudioTrack(string mediaFile, int? targetAid, bool? targetLeftChannel, out string audioFile)
      {
         audioFile = Guid.NewGuid().ToString() + ".wav";

         Process process = new Process();
         process.StartInfo.FileName = Path.GetFullPath(StaticAccessor.Configuration.SelectedPlayer); ;//@"c:\program files\mplayer\mplayer.exe";
         process.StartInfo.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
         process.StartInfo.CreateNoWindow = true;
         process.StartInfo.UseShellExecute = false;

         string audioFilter = null;

         if (targetAid != null)
         {
            audioFilter = string.Format("-aid {0}", targetAid.Value);
         }
         else
         {
            audioFilter = string.Format("-af channels={0} ",
               (targetLeftChannel ?? true) ? "2:2:0:0:0:1" : "2:2:1:0:1:1");
         }

         process.StartInfo.Arguments = string.Format(" -vc dummy -vo null pcm:file={0} {1} \"{2}\"  -nofontconfig  ",
            audioFile, audioFilter, mediaFile);

         process.Start();

         //timeout in a min
         process.WaitForExit(60000);
      }

      public static void MixAudio(string myPerfAudio, string accAudio, out string mixedAudio)
      {
         mixedAudio = Path.GetFileNameWithoutExtension(myPerfAudio) + "_mixed.mp3";

         //get sox
         string mplayerFolder = Path.GetFileName(StaticAccessor.Configuration.SelectedPlayer);
         string sox = Path.Combine(mplayerFolder, "sox.exe");

         Process process = new Process();
         process.StartInfo.FileName = sox;
         process.StartInfo.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
         process.StartInfo.CreateNoWindow = true;
         process.StartInfo.UseShellExecute = false;

         process.StartInfo.Arguments = string.Format(" -vc dummy -vo null pcm:file={0} {1} \"{2}\"  -nofontconfig  ",
            myPerfAudio, accAudio, mixedAudio);

         process.Start();

         //timeout in a min
         process.WaitForExit(60000);
      }
   }
}