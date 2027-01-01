using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.Net.Utilities
{
   class TempFileRemover
   {
      static public void RemvoeAsync()
      {
         Action action = Remove;
         action.BeginInvoke(null, null);
      }

      static private void Remove()
      {
         try
         {
            string upgradeFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "upgrade");
            if (Directory.Exists(upgradeFolder))
            {
               if (Directory.GetFiles(upgradeFolder).Length > 0 ||
                  Directory.GetDirectories(upgradeFolder).Length > 0)
               {
                  Directory.Delete(upgradeFolder, true);
                  Directory.CreateDirectory(upgradeFolder);
               }
            }
            else
            {
               Directory.CreateDirectory(upgradeFolder);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }
   }
}
