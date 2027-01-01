using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Diagnostics;

namespace OkeOke.Net.Utilities
{
    public class BackupHelper
    {
        public static void BackupMyOkeDB()
        {
            try
            {
                string sourceFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("data", "myokedb.sdf"));
                if (!File.Exists(sourceFile))
                    return;

                string backupFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Backup", string.Format(@"MyOkeDB_{0}.sdf", DateTime.Now.ToString("MMddyy"))));
                if (File.Exists(backupFile))
                    return;

                string backupFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backup");
                if (!Directory.Exists(backupFolder))
                    Directory.CreateDirectory(backupFolder);

                File.Copy(sourceFile, backupFile);

                string[] files = Directory.GetFiles(backupFolder, "MyOkeDB_*.sdf", SearchOption.TopDirectoryOnly);
                if (files.Length > 5)
                {
                    var sortedFiles = (from f in files
                                       orderby File.GetCreationTime(f)
                                       select f);

                    foreach (string file in sortedFiles.Take(files.Length - 5))
                    {
                       try
                       {
                          File.Delete(file);
                       }
                       catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(string.Format("{0} {1}", ex.Message, ex.StackTrace));
                LocalLog.WriteMessage(ex);
            }
        }

        public static void BackupMasterOkeDB()
        {
           try
           {
              string sourceFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("data", "masterokedb.sdf"));
              if (!File.Exists(sourceFile))
                 return;

              string backupFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Backup", string.Format(@"MasterOkeDB{0}.sdf", DateTime.Now.ToString("MMddyy"))));
              if (File.Exists(backupFile))
                 return;

              string backupFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backup");
              if (!Directory.Exists(backupFolder))
                 Directory.CreateDirectory(backupFolder);

              File.Copy(sourceFile, backupFile);

              string[] files = Directory.GetFiles(backupFolder, "MasterOkeDB_*.sdf", SearchOption.TopDirectoryOnly);
              //if (files.Length > 5)
              //{
              //   var sortedFiles = (from f in files
              //                      orderby File.GetCreationTime(f)
              //                      select f);

              //   foreach (string file in sortedFiles.Take(files.Length - 10))
              //      File.Delete(file);
              //}
           }
           catch (Exception ex)
           {
              System.Diagnostics.Debug.WriteLine(string.Format("{0} {1}", ex.Message, ex.StackTrace));
              LocalLog.WriteMessage(ex);
           }
        }
    }
}
