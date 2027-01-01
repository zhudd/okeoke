using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace OkeOke.Net
{
   class FirewallToolExecuter
   {
      public static bool Run()
      {
         try
         {
            string exeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("SetupTool", "SetupTool.exe"));
            if (!File.Exists(exeFile))
            {
               MessageBox.Show(string.Format(Properties.Resources.P_FileNotFound, exeFile),
                  Properties.Resources.N_FileNotFound, MessageBoxButton.OK, MessageBoxImage.Error);
               return false;
            }
            
            Process process = new Process();
            process.StartInfo.FileName = exeFile;
            process.StartInfo.WorkingDirectory = Path.GetDirectoryName(exeFile); ;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;

            process.Start();
            process.WaitForExit(30 * 1000);
            try
            {
               if (!process.HasExited)
                  process.Kill();
            }
            catch { }

            List<string> output = new List<string>();
            try 
            {
               string[] allOutput = process.StandardOutput.ReadToEnd().Split(new string[]{"\r\n"}, int.MaxValue, StringSplitOptions.RemoveEmptyEntries );
               foreach (string s in allOutput)
                  output.Add(s);
            }
            catch { }

            //timed out
            if (output.Count == 0)
            {
               return false;
            }

            bool success = true;
            StringBuilder errorMessage = new StringBuilder();
            foreach (string s in output)
            {
               if (s.StartsWith("AuthorizeApplication", StringComparison.InvariantCultureIgnoreCase))
               {
                  if (s.EndsWith("failed", StringComparison.InvariantCultureIgnoreCase))
                  {
                     success = false;
                     break;
                  }
               }
            }

            if (!success)
            {
               output.ForEach(o => errorMessage.AppendLine(o));
               MessageBox.Show(string.Format(Properties.Resources.P_FailedToAuthorizeApplication, errorMessage),
                  Properties.Resources.N_Error,
                  MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return success;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return false;
         }
      }

      public static void OpenPort(int port)
      {
         try
         {
            if (StaticAccessor.Configuration.OpennedPorts.Contains(port))
               return;

            string exeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("SetupTool", "SetupTool.exe"));
            if (!File.Exists(exeFile))
            {
               MessageBox.Show(string.Format(Properties.Resources.P_FileNotFound, exeFile),
                  Properties.Resources.N_FileNotFound, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            Process process = new Process();
            process.StartInfo.FileName = exeFile;
            process.StartInfo.Arguments = port.ToString();
            process.StartInfo.WorkingDirectory = Path.GetDirectoryName(exeFile); ;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = true;

            process.Start();
            process.WaitForExit(10 * 1000);
            try
            {
               if (!process.HasExited)
                  process.Kill();
            }
            catch { }

            StaticAccessor.Configuration.OpennedPorts.Add(port);
            StaticAccessor.Configuration.Save();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      public static void ApplyDefault()
      {
         try
         {
            string exeFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("SetupTool", "SetupTool.exe"));
            if (!File.Exists(exeFile))
            {
               MessageBox.Show(string.Format(Properties.Resources.P_FileNotFound, exeFile),
                  Properties.Resources.N_FileNotFound, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            Process process = new Process();
            process.StartInfo.FileName = exeFile;
            process.StartInfo.Arguments = "default";
            process.StartInfo.WorkingDirectory = Path.GetDirectoryName(exeFile); ;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.UseShellExecute = true;

            process.Start();
            process.WaitForExit(10 * 1000);
            try
            {
               if (!process.HasExited)
                  process.Kill();
            }
            catch { }

            StaticAccessor.Configuration.OpennedPorts.Add(8080);
            StaticAccessor.Configuration.OpennedPorts.Add(8090);
            StaticAccessor.Configuration.OpennedPorts.Add(33578);
            StaticAccessor.Configuration.OpennedPorts.Add(33579);
            StaticAccessor.Configuration.OpennedPorts.Add(33515);
            StaticAccessor.Configuration.Save();

         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }
   }
}
