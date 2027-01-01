using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.IO;

namespace OkeOke.Net.Utilities
{
   class MyPerformanceHelper
   {
      static public string GetSongName(MyPerformance myPerform)
      {
         string songName;
         if (!StaticAccessor.MyPerformKTVMappingCache.ContainsKey(myPerform.KTVID))
         {
            KTV ktv = null;

            try
            {
               ktv = StaticAccessor.OkeDBAccessor.GetKTVofMyPerform(myPerform);
            }
            catch { }

            if (ktv != null)
            {
               StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
               songName = ktv.SongName;
            }
            else
            {
               songName = Path.GetFileNameWithoutExtension(myPerform.Path);
            }
         }
         else
         {
            songName = StaticAccessor.MyPerformKTVMappingCache[myPerform.KTVID].SongName;
         }

         return songName;
      }
   }
}
