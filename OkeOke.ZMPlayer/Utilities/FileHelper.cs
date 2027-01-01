using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Ionic.Zip;

namespace OkeOke.ZMPlayer
{
   class FileHelper
   {
      /// <summary>
      /// copy a kar file to temp folder and rename to .mid
      /// </summary>
      /// <param name="karFile"></param>
      /// <returns></returns>
      static public string CopyKarToMid(string karFile)
      {
         string targetFileName = null;
         try
         {
            GuaranteeTempFolder();
            targetFileName = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp"),
               Path.GetFileNameWithoutExtension(karFile) + ".MID");
            if (File.Exists(targetFileName))
            {
               FileInfo info1 = new FileInfo(karFile);
               FileInfo info2 = new FileInfo(targetFileName);
               if (info1.Length != info2.Length)
               {
                  try
                  {
                     File.Delete(targetFileName);
                  }
                  catch
                  {
                     return null;
                  }
               }
            }
            else
            {
               File.Copy(karFile, targetFileName);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return targetFileName;
      }

      /// <summary>
      /// make sure the temp folder exists in app folder
      /// </summary>
      /// <returns>full path of temp folder</returns>
      static public string GuaranteeTempFolder()
      {
         string tempFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp");
         if (!Directory.Exists(tempFolder))
         {
            Directory.CreateDirectory(tempFolder);
         }
         return tempFolder;
      }
      
      /// <summary>
      /// extract mp3g zip file to temp folder
      /// </summary>
      /// <param name="zipFilename"></param>
      /// <param name="mp3File"></param>
      /// <param name="cdgFile"></param>
      /// <returns></returns>
      public static bool TryUnzipMP3GFiles(string zipFilename, out string mp3File, out string cdgFile, out string error)
      {
         error = null;
         mp3File = null;
         cdgFile = null;
         string tempFolder = GuaranteeTempFolder();
         string outputPath = Path.Combine(tempFolder, Path.GetFileNameWithoutExtension(zipFilename));
         if (Directory.Exists(outputPath))
         {
            string[] files = Directory.GetFiles(outputPath);
            if (files.Length == 2 &&
               (files[0].ToUpperInvariant().EndsWith(".CDG") || files[1].ToUpperInvariant().EndsWith(".CDG")))
            {
               if (files[0].ToUpperInvariant().EndsWith(".CDG"))
               {
                  mp3File = files[1];
                  cdgFile = files[0];
               }
               else
               {
                  mp3File = files[0];
                  cdgFile = files[1];
               }

               return true;
            }
            else
            {
               Directory.Delete(outputPath);
            }
         }
         try
         {
            using (ZipFile zip = new ZipFile(zipFilename))
            {
               zip.ExtractAll(outputPath);
            }
         }
         catch (Exception ex)
         {
            error = ex.Message;
            if (!(error != null && error.Contains("uses an unsupported compression method")))
               LocalLog.WriteMessage(ex);

            try
            {
               SevenZip.SevenZipExtractor r = new SevenZip.SevenZipExtractor(zipFilename);
               r.ExtractArchive(outputPath);
               error = null;
            }
            catch (Exception ex2)
            {
               error = ex2.Message;
               LocalLog.WriteMessage(ex);
               LocalLog.WriteMessage(ex2);
               return false;
            }
         }

         try
         {
            DirectoryInfo myDirInfo = new DirectoryInfo(outputPath);
            FileInfo[] myFileInfo = myDirInfo.GetFiles("*.cdg", SearchOption.AllDirectories);
            if (myFileInfo.Length > 0)
            {
               cdgFile = myFileInfo[0].FullName;
            }
            myFileInfo = myDirInfo.GetFiles("*.mp3", SearchOption.AllDirectories);
            if (myFileInfo.Length > 0)
            {
               mp3File = myFileInfo[0].FullName;
            }
            return true;
         }
         catch (Exception ex)
         {
            error = ex.Message;
            LocalLog.WriteMessage(ex);
         }

         return false;
      }
   }
}
