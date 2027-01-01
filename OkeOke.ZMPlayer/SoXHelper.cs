using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;

namespace OkeOke.ZMPlayer
{
   public class SoXHelper
   {
      //static private StreamReader _output;

      static public bool ConvertToMP3(string wavFile, string mp3File, string tempFolder, out string error)
      {
         error = null;
         bool success = false;
         string tempFile = Path.GetRandomFileName() + ".mp3";
         string tempFilePath = Path.Combine(tempFolder, tempFile);
         try
         {
            if (File.Exists(mp3File))
               File.Delete(mp3File);

            Process process = new Process();
            process.StartInfo.FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sox.exe"); ;//@"c:\program files\mplayer\mplayer.exe";
            process.StartInfo.WorkingDirectory = tempFolder;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;

            process.StartInfo.Arguments = string.Format(" \"{0}\" {1}", wavFile, tempFile);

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
               File.Move(tempFilePath, mp3File);

               if (File.Exists(mp3File))
               {
                  FileInfo fi = new FileInfo(mp3File);
                  success = fi.Length > 0;
               }
            }
            return success;
         }
         catch (Exception ex)
         {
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

      static public bool SoXCommand(string cmdArgs, string tempFolder, out string error)
      {
         error = null;
         bool success = false;
         try
         {            
            Process process = new Process();
            process.StartInfo.FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sox.exe"); ;//@"c:\program files\mplayer\mplayer.exe";
            process.StartInfo.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;
            //process.StartInfo.RedirectStandardOutput = true;
            //process.OutputDataReceived += new DataReceivedEventHandler(process_OutputDataReceived);
            
            process.StartInfo.Arguments = cmdArgs;

            if (SettingAccessor.Setting.DebugLevel > 0)
            {
               LocalLog.WriteMessage(cmdArgs);
            }

            process.Start();
            //process.BeginOutputReadLine();
                        
            process.WaitForExit(2 * 60 * 1000);

            if (!process.HasExited)
            {
               success = false;
               error = "Method is timed out after 2 minute.";
               process.Kill();
            }

            

            success = true;
            return success;
         }
         catch (Exception ex)
         {
            success = false;
            error = ex.Message;
         }
         finally 
         {            
         }

         return success;
      }

      static void process_OutputDataReceived(object sender, DataReceivedEventArgs e)
      {
         if (SettingAccessor.Setting.DebugLevel > 0 && !string.IsNullOrEmpty(e.Data))
         {
            LocalLog.WriteMessage(e.Data);
         }
      }
   }
}
