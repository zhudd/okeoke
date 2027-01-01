using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.IO;

namespace OkeOke.ZMPlayer
{
   public class AudioSaver
   {
      static public bool SaveAudio(string ktv, int audioID, string savedFile, string tempFolder, out string error)
      {
         error = null;
         bool success = false;
         string tempFile = Path.GetRandomFileName() + ".wav";
         string tempFilePath = Path.Combine(tempFolder, tempFile);
         try
         {
            if (File.Exists(savedFile))
               File.Delete(savedFile);

            Process process = new Process();
            process.StartInfo.FileName = Path.GetFullPath(SettingAccessor.Setting.MPlayerPath); ;//@"c:\program files\mplayer\mplayer.exe";
            process.StartInfo.WorkingDirectory = tempFolder;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;

            string args = string.Format("  -vo null  -ao pcm:file={0}:fast ", tempFile);

            if (audioID >= 0)
               args += string.Format(" -aid {0} ", audioID);
            else if (audioID == -3)
            {
               args += " -af karaoke ";
            }
            else
               args += string.Format(" -af channels={0} ", audioID == (int)AudioChannel.Left ? "2:2:0:0:0:1" : "2:2:1:0:1:1");

            process.StartInfo.Arguments = string.Format(" \"{0}\" {1}  -nofontconfig  ", ktv, args);

            process.Start();

            process.WaitForExit(60 * 1000);

            if (!process.HasExited)
            {
               success = false;
               error = "Method is timed out after 1 minute.";
               process.Kill();               
            }
            else
            {
               if (File.Exists(tempFilePath))
               {
                  FileInfo fi = new FileInfo(tempFilePath);
                  success = fi.Length > 0;
               }
               else
                  success = false;

               if (success)
               {
                  if (savedFile.EndsWith(".mp3", StringComparison.InvariantCultureIgnoreCase))
                     success = SoXHelper.ConvertToMP3(tempFile, savedFile, tempFolder, out error);
                  else
                  {
                     //44100 change media duration
                     //string cmdArgs = string.Format(" -r 44100 \"{0}\" \"{1}\" ", tempFilePath, savedFile);
                     //success = SoXHelper.SoXCommand(cmdArgs, tempFolder, out error);
                     System.IO.File.Move(tempFilePath, savedFile);
                  }
               }
            }

            return success;
         }
         catch (Exception ex)
         {
            success = false;
            error = ex.Message;
         }
         finally
         {
            try 
            {
               if (File.Exists(tempFilePath))
                  File.Delete(tempFilePath);
            }
            catch { }
         }

         return success;
      }
   }
}
