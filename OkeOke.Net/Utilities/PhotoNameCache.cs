using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.Xml;
using System.IO;

namespace OkeOke.Net.Utilities
{
   [DataContract]
   public class PhotoNamesCache
   {
      [DataMember]
      private Dictionary<string, long> Names;

      static public PhotoNamesCache Instance { get; set; }

      static PhotoNamesCache()
      {
         Instance = Read();
         if (Instance == null)
            Instance = new PhotoNamesCache();

         if (Instance.Names.Count == 0)
         {
            try
            {
               //rebuild cache
               Instance.Clear();
               string photoFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos");
               if (!Directory.Exists(photoFolder))
                  Directory.CreateDirectory(photoFolder);
               string[] files = Directory.GetFiles(photoFolder);
               Instance.Add(new List<string>(files));
               Instance.Save();
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }
      }

      public PhotoNamesCache()
      {
         Names = new Dictionary<string, long>(StringComparer.InvariantCultureIgnoreCase);
      }

      public void Add(List<string> newFiles)
      {
         lock (this)
         {
            foreach (string file in newFiles)
            {
               string name = Path.GetFileNameWithoutExtension(file);
               long length = (new FileInfo(file)).Length;
               Names[name] = length;
            }
            Save();
         }
      }

      public void Clear()
      {
         lock (this)
         {
            Names.Clear();
         }
      }

      public bool Exists(string file)
      {
         lock (this)
         {
            try
            {
               string name = Path.GetFileNameWithoutExtension(file);
               long length = (new FileInfo(file)).Length;
               if (!Names.ContainsKey(name))
                  return false;

               if (Names[name] != length)
                  return false;

               return true;
            }
            catch 
            {
               return false;
            }

         }
      }

      public void Save()
      {
         string fileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "PhotoNamesCache.xml"));
         DataContractSerializer serializer = new DataContractSerializer(typeof(PhotoNamesCache));
         using (XmlTextWriter writer = new XmlTextWriter(fileName, Encoding.UTF8))
         {
            serializer.WriteObject(writer, this);
         }
      }

      public static PhotoNamesCache Read()
      {
         PhotoNamesCache cache = null;
         try
         {
            string fileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "PhotoNamesCache.xml"));
            if (!File.Exists(fileName))
               return cache;
            DataContractSerializer serializer = new DataContractSerializer(typeof(PhotoNamesCache));
            using (XmlTextReader reader = new XmlTextReader(fileName))
            {
               cache = serializer.ReadObject(reader) as PhotoNamesCache;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return cache;
      }
   }
}
