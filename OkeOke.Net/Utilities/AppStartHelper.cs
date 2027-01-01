using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Net;

namespace OkeOke.Net.Utilities
{
   class AppStartHelper
   {
      static public void UnzipMPlayer()
      {
         UnzipSFXFile("mplayer");
      }

      static public void UnzipPhotos()
      {
         UnzipSFXFile("photos");
      }

      static public void UnzipSFXFile(string file)
      {
         //try to extract data file
         try
         {
            if (!Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file)) &&
               File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format("{0}.exe", file))))
            {
               Process process = new Process();
               process.StartInfo.FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format("{0}.exe", file));
               process.StartInfo.UseShellExecute = false;
               process.StartInfo.CreateNoWindow = true;
               process.Start();
               process.WaitForExit(120 * 1000);

               if (process.HasExited &&
                  Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file)) &&
                   Directory.GetFiles(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,  file)).Length > 0)
               {
                  try
                  {
                     File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format("{0}.exe", file)));
                  }
                  catch { }
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      static public void OpenWebpage(string url)
      {
         try
         {
            //System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url));
            System.Diagnostics.Process.Start("cmd", string.Format("/c start {0}", url));
         }
         catch { }
      }

      static public void GetMPlayer2()
      {
         try
         {
            string exeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer2.exe");
            if (File.Exists(exeFile))
               File.Delete(exeFile);

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayer2");
            if (Directory.Exists(path))
            {
               LocalLog.WriteMessage("MPlayer2 already exists, download quit");
               return;
            }

            WebClient client = new WebClient();

            client.DownloadFile(@"http://okeoke.net/downloads/mplayer2.exe", exeFile);

            Process process = new Process();
            process.StartInfo.FileName = exeFile;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;
            process.Start();
            process.WaitForExit();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }
   }
}
