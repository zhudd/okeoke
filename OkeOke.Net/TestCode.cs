using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   public partial class MainWindow
   {
      void CheckFailedKTV()
      {
         var ktvs = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.Width == null);

         int twoTrackKTV = StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.AudioTrackNum != null && k.AudioTrackNum.Value > 1).Count();

         using(StreamWriter writer = new StreamWriter("failedktv.txt"))
         {
            foreach (KTV k in ktvs)
            {
               writer.WriteLine(k.Path);
            }
         }
      }
   }
}
