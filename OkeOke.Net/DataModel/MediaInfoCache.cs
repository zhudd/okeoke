using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using OkeOke.ZMPlayer;
using System.IO;
using System.Xml;

namespace OkeOke.Net
{
   [DataContract]
   class MediaInfoCache
   {
      public static MediaInfoCache Instance
      {
         get 
         {
            if (_instance == null)
            {
               _instance = Load();
            }

            return _instance;
         }
      }
      private static MediaInfoCache _instance = null;

      [DataMember]
      public Dictionary<string, MediaInfo> Data { get; set; }

      public MediaInfoCache()
      {
         Data = new Dictionary<string, MediaInfo>(StringComparer.InvariantCultureIgnoreCase);
      }

      private static MediaInfoCache Load()
      {
         try
         {
            MediaInfoCache cache = null;

            string cacheFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"data", "MediaInfoCache.zip"));
            Uri uri = System.IO.Packaging.PackUriHelper.CreatePartUri(new Uri("MediaInfoCache.xml", UriKind.Relative));
            using (System.IO.Packaging.Package package = System.IO.Packaging.Package.Open(cacheFile, FileMode.Open, FileAccess.Read))
            {
               System.IO.Packaging.PackagePart part = package.GetPart(uri);
               DataContractSerializer ser = new DataContractSerializer(typeof(MediaInfoCache));
               cache = ser.ReadObject(part.GetStream()) as MediaInfoCache;
            }

            return cache;
         }
         catch { }
         return new MediaInfoCache();
      }

      public void Save()
      {
         try
         {
            string cacheFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"data", "MediaInfoCache.zip"));
            Uri uri = System.IO.Packaging.PackUriHelper.CreatePartUri(new Uri("MediaInfoCache.xml", UriKind.Relative));
            XmlWriterSettings XML_WRITER_SETTINGS = new XmlWriterSettings() { Indent = true, CloseOutput = true };
            using (System.IO.Packaging.Package package = System.IO.Packaging.Package.Open(cacheFile, FileMode.Create, FileAccess.ReadWrite))
            {
               System.IO.Packaging.PackagePart part = package.CreatePart(uri, System.Net.Mime.MediaTypeNames.Text.Xml, System.IO.Packaging.CompressionOption.Normal);
               DataContractSerializer ser = new DataContractSerializer(typeof(MediaInfoCache));

               using (XmlWriter xmlWriter = XmlWriter.Create(part.GetStream(), XML_WRITER_SETTINGS))
               {
                  ser.WriteObject(xmlWriter, this);
               }
            }
         }
         catch { }
      }
   }
}
