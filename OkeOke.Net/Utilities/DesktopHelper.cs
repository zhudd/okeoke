using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.Net.Utilities
{
   class DesktopHelper
   {
      public static void AddShortcutToDesktop(string linkName)
      {
         throw new NotImplementedException();
         //string deskDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

         //using (StreamWriter writer = new StreamWriter(Path.Combine(deskDir, linkName + ".url")))
         //{
         //   string app = System.Reflection.Assembly.GetExecutingAssembly().Location;
         //   writer.WriteLine("[InternetShortcut]");
         //   writer.WriteLine("URL=file:///" + app);
         //   writer.WriteLine("IconIndex=0");
         //   string icon = app.Replace('\\', '/');
         //   writer.WriteLine("IconFile=" + icon);
         //   writer.Flush();
         //}
      }
   }
}
