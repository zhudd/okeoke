using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.IO;
using System.Diagnostics;

namespace OkeOke.Net.Utilities
{
    public class CheckUpgrade
    {
        private static WebClient _client = new WebClient();

        public static bool IsUpgradeAvailable(out string error)
        {
           error = null;

           //disable upgrade in commercial mode
           if (AdminSetting.Instance.IsCommercialMode)
              return false;

            bool upgradeAvailable = false;
            try
            {
                Version curVersion = System.Reflection.Assembly.GetEntryAssembly().GetName().Version;
                string fileName = "index.html";
                if (File.Exists(fileName))
                   File.Delete(fileName);
               #region old method
               //string fileName = "index.html";
               //if (File.Exists(fileName))
               //    File.Delete(fileName);
               //_client.DownloadFile("http://okeoke.net/index.html", fileName);

               //using (StreamReader reader = new StreamReader(fileName))
               //{

               //    while (!reader.EndOfStream)
               //    {
               //        string line = reader.ReadLine();
               //        Match match = Regex.Match(line, @"^<!--version \[(.+)\]", RegexOptions.IgnoreCase);
               //        if (match.Success)
               //        {
               //            Version latestVersion = new Version(match.Groups[1].Value);
               //            upgradeAvailable = latestVersion > curVersion;
               //            break;
               //        }
               //    }
               //} 
               #endregion

                fileName = "version.txt";
                if (File.Exists(fileName))
                   File.Delete(fileName);

                fileName = "versionbin.txt";
                if (File.Exists(fileName))
                   File.Delete(fileName);
                try
                {
                   _client.DownloadFile("http://okeoke.net/downloads/versionbin.txt", fileName);
                   StaticAccessor.InternetAccess = true;
                }
                catch 
                {
                   StaticAccessor.InternetAccess = false;
                   throw;
                }

                Version minVersion_Upgrade = new Version(0, 0);
                Version minVersion_NoPlugin = new Version(99, 0);
                Version minVersion_NoPlugin_NoMasterDB = new Version(99, 0);
                Version latestVersion = new Version(0, 0);

                string md5_Upgrade = string.Empty;
                string md5_NoPlugin = string.Empty;
                string md5_NoPlugin_NoMasterDB = string.Empty;

                using (StreamReader reader = new StreamReader(fileName))
                {
                   while (!reader.EndOfStream)
                   {
                      string line = reader.ReadLine();
                      string[] parts = line.Split(',');
                      switch (parts[0])
                      {
                         case "Fullkit":
                            latestVersion = new Version(parts[1]);
                            break;
                         case "Upgrade":
                            minVersion_Upgrade = new Version(parts[1]);
                            md5_Upgrade = parts[2];
                            break;
                         case "NoPlugin":
                            minVersion_NoPlugin = new Version(parts[1]);
                            md5_NoPlugin = parts[2];
                            break;
                         case "NoPlugin_NoMasterDB":
                            minVersion_NoPlugin_NoMasterDB = new Version(parts[1]);
                            md5_NoPlugin_NoMasterDB = parts[2];
                            break;
                      }
                   }
                }

                upgradeAvailable = latestVersion > curVersion;

                File.Delete(fileName);

                if (upgradeAvailable)
                {
                   using (StreamWriter writer = new StreamWriter(@"download.txt"))
                   {
                      if(curVersion >= minVersion_NoPlugin_NoMasterDB)
                         writer.Write("Upgrade_NoPlugin_NoMasterDB," + md5_NoPlugin_NoMasterDB);
                      else if (curVersion >= minVersion_NoPlugin)
                         writer.Write("Upgrade_NoPlugin," + md5_NoPlugin);
                      else
                         writer.Write("Upgrade," + md5_Upgrade);
                   }
                }
            }
            catch(Exception ex)
            {
                //network might not be available
                error = ex.Message;
                LocalLog.WriteMessage(ex);
            }

            return upgradeAvailable;
        }

        public static bool UpgradeTried()
        {
            string upgradeLog = "Upgrade.log";
            string exeFileName = "okeoke.AutoUpdate.exe";
            List<string> otherFiles = new List<string>();
            bool result = false;

            try
            {
                if (File.Exists(upgradeLog))
                {
                    string autoUpdateExe = null;
                    using (StreamReader reader = new StreamReader(upgradeLog))
                    {
                        long ticks;
                        if (long.TryParse(reader.ReadLine(), out ticks))
                        {
                            TimeSpan timePassed = new TimeSpan(DateTime.Now.Ticks - ticks);
                            result = timePassed < new TimeSpan(0, 0, 10);
                        }
                        if (!reader.EndOfStream)
                        {
                            string exe = reader.ReadLine();
                            //TODO more validation
                            if (File.Exists(exe) && string.Equals(Path.GetFileName(exe), exeFileName, StringComparison.InvariantCultureIgnoreCase))
                            {
                                autoUpdateExe = exe; 
                            }

                            while (!reader.EndOfStream)
                            {
                               otherFiles.Add(reader.ReadLine());
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(autoUpdateExe))
                    {
                        if (File.Exists(exeFileName))
                            File.Delete(exeFileName);

                        File.Copy(autoUpdateExe, exeFileName);

                        foreach (string file in otherFiles)
                        {
                           string targetFile = Path.GetFileName(file);
                           if (File.Exists(targetFile))
                           {
                              File.Delete(targetFile);
                           }

                           File.Copy(file, targetFile);
                        }
                    }

                    File.Delete(upgradeLog);
                }
            }
            catch (Exception ex)
            {
                result = false;
                System.Diagnostics.Debug.WriteLine(string.Format("{0} {1}", ex.Message, ex.StackTrace));
                LocalLog.WriteMessage(ex);
            }

            return result;
        }

    }
}
