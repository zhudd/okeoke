using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using OkeOke.Common.Data;
using System.IO;
using Ionic.Zip;

namespace OkeOke.Common
{
   [DataContract]
   public class KTVPickHistory
   {
      public static KTVPickHistory Instance = new KTVPickHistory();

      [DataMember]
      public Dictionary<Guid, KTVPickCounter> Picks { get; set; }

      static KTVPickHistory()
      {
         Instance = new KTVPickHistory();
      }

      public KTVPickHistory()
      {
         Picks = new Dictionary<Guid, KTVPickCounter>();
      }

      public void Add(KTV ktv, int count)
      {
         if(ktv.ID == null)
            return;

         KTVPickCounter pick = null;
         if (!Picks.TryGetValue(ktv.ID.Value, out pick))
         {
            pick = new KTVPickCounter(ktv, 0);
            Picks.Add(ktv.ID.Value, pick);
         }
         pick.Count += count;
      }

      public string Save()
      {
         try
         {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DBUpdate");
            if (!System.IO.Directory.Exists(folder))
               Directory.CreateDirectory(folder);

            string fileName = string.Format("KTVPickHistory_{0:MMddyy}_{1:#}.xml",
                  DateTime.UtcNow, DateTime.UtcNow.TimeOfDay.TotalSeconds);
            string file = Path.Combine(folder, fileName);
            using (FileStream fstream = new FileStream(file, FileMode.Create, FileAccess.Write))
            {
               List<Type> knowTypes = new List<Type>();
               knowTypes.Add(typeof(KTVPickCounter));
               DataContractSerializer serializer = new DataContractSerializer(typeof(KTVPickHistory), knowTypes);
               serializer.WriteObject(fstream, this);
            }

            string zipFileFullPath = Path.Combine(folder, Path.GetFileNameWithoutExtension(file) + ".zip");
            using (ZipFile zip = new ZipFile(zipFileFullPath))
            {
               zip.UseUnicodeAsNecessary = true;
               zip.CompressionLevel = Ionic.Zlib.CompressionLevel.BestCompression;
               zip.AddDirectoryWillTraverseReparsePoints = false;

               zip.AddFile(file, string.Empty);
               zip.Save();
            }

            File.Delete(file);

            return zipFileFullPath;
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
            return null;
         }
      }
   }

   [DataContract]
   public class KTVPickCounter
   {
      [DataMember]
      public Guid KTVID { get; set; }

      [DataMember]
      public string SongName { get; set; }

      [DataMember]
      public Guid SingerID { get; set; }

      [DataMember]
      public string SingerName { get; set; }

      [DataMember]
      public int Count { get; set; }

      public KTVPickCounter(KTV ktv, int count)
      {
         if(ktv.ID.HasValue)
            KTVID = ktv.ID.Value;

         SongName = ktv.SongName;
         SingerID = ktv.SingerID.GetValueOrDefault();
         if(ktv.SingerID.HasValue)
            SingerName = ktv.Singer.Name;

         Count = count;
      }
   }
}
