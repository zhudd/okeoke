using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Diagnostics;

namespace OkeOke.ZMPlayer
{
   public class MPlayerHelper
   {
      public static void ScanFont(string mplayerPath, string mediaFileFolder)
      {
         Process process = new Process();
         process.StartInfo.FileName = mplayerPath;
         process.StartInfo.WorkingDirectory = mediaFileFolder;
         process.StartInfo.Arguments = " -vo null v.dat -volume 0  -ss 100 ";
         process.Start();
         process.WaitForExit();
      }
   }
}
