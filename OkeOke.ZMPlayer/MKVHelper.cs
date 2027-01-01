using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;

namespace OkeOke.ZMPlayer
{
   public class MKVHelper
   {
      //static private StreamReader _output;

      static public bool MergeFiles(string videoFile, string audioFile, string outputFile, out string error)
      {
         error = null;
         bool success = false;
         bool isTempVideoFile = false;

         try
         {
            if (File.Exists(outputFile))
               File.Delete(outputFile);

            if (!File.Exists(System.IO.Path.Combine("mplayer", "mkvmerge.exe")))
            {
               success = false;
               error = "Failed to locate mkvmerge.exe";
               return false;
            }

            //move mpg file due to following mkvmerge feature
             //mkvmerge, mmg: new feature: If a MPEG-2 program stream file is added to mkvmerge whose base name
            //ends in a number then mkvmerge will automatically read and process all other files in the same 
            //directory with the same base name, same extension and different numbers. Those files are treated
            //as if they were a single big file. This applies e.g. to VOB files from DVD images that are named
            //   VTS_01_1.VOB, VTS_01_2.VOB, VTS_01_3.VOB etc. mmg will output an error message if the user tries
            //to add or append one of the other files that mkvmerge will process automatically (e.g. if the user
            //   has added VTS_01_1.VOB already and tries to append VTS_01_2.VOB).
            string fileName = Path.GetFileNameWithoutExtension(videoFile);
            string extention = Path.GetExtension(videoFile);
            if (string.Equals(extention, ".mpg", StringComparison.InvariantCultureIgnoreCase) ||
               string.Equals(extention, ".mepg", StringComparison.InvariantCultureIgnoreCase) ||
               string.Equals(extention, ".vob", StringComparison.InvariantCultureIgnoreCase))
            {
               if (char.IsDigit(fileName[fileName.Length - 1]))
               {
                  //copy file to a temp folder
                  string tempVideoFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.GetRandomFileName().Replace('.', 'A') + "A" + extention);
                  File.Copy(videoFile, tempVideoFile);
                  videoFile = tempVideoFile;
                  isTempVideoFile = true;
               }
            }

            Process process = new Process();
            process.StartInfo.FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"mplayer", "mkvmerge.exe")); ;//@"c:\program files\mplayer\mplayer.exe";
            process.StartInfo.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;
            //process.StartInfo.RedirectStandardOutput = true;
            //process.StartInfo.RedirectStandardError = true; 

            //process.EnableRaisingEvents = true;
            //process.OutputDataReceived += new DataReceivedEventHandler(process_OutputDataReceived);
            //process.ErrorDataReceived += new DataReceivedEventHandler(process_ErrorDataReceived);

            //process.StartInfo.Arguments = string.Format(" \"{0}\" -ovc lavc -lavcopts vcodec=mpeg4:mbd=2:trell -oac copy -audiofile \"{1}\" -o \"{2}\"",
            //   videoFile, audioFile, outputFile);

            process.StartInfo.Arguments = string.Format(" -o \"{0}\" -A \"{1}\" \"{2}\"",
               outputFile, videoFile, audioFile);

            process.Start();

            process.WaitForExit(300 * 1000);

            if (!process.HasExited)
            {
               success = false;
               error = "Method is timed out after 5 minutes.";
               process.Kill();
            }
            else
            {
               if (File.Exists(outputFile))
               {
                  FileInfo fi = new FileInfo(outputFile);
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
            if (isTempVideoFile)
               File.Delete(videoFile);
         }

         return success;
      }

      static void process_ErrorDataReceived(object sender, DataReceivedEventArgs e)
      {
         if (string.IsNullOrEmpty(e.Data))
            return;

         LocalLog.WriteMessage(e.Data);
      }

      static void process_OutputDataReceived(object sender, DataReceivedEventArgs e)
      {
         if (string.IsNullOrEmpty(e.Data))
            return;

         LocalLog.WriteMessage(e.Data);
      }
   }
}
