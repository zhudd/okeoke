using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Ionic.Zip;

namespace OkeOke.Net.Utilities
{
   class PhotoUpdateHelper
   {
      static Dictionary<string, string> processedFile = new Dictionary<string, string>();

      public static string GetUpdates()
      {
         string fileName = string.Format("Photo_{0:MMddyy}_{1:#}.zip",
                 DateTime.UtcNow, DateTime.UtcNow.TimeOfDay.TotalSeconds);

         string file = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, fileName);

         List<string> newPhotos = new List<string>();
         Dictionary<string, string> newPhotoFiles = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
         try
         {
            //get new ones
            string[] photos = Directory.GetFiles(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "photos"));
            foreach (string photo in photos)
            {
               string ext = Path.GetExtension(photo).ToUpperInvariant();
               if (ext != ".JPG" &&
                  ext != ".PNG" &&
                  ext != ".BMP")
                  continue;

               if (!PhotoNamesCache.Instance.Exists(photo))
               {
                  string name = Path.GetFileNameWithoutExtension(photo);
                  newPhotoFiles[name] = photo;
               }
            }

            if (newPhotoFiles.Count == 0)
               return null;
            
            //zip
            using (ZipFile zip = new ZipFile(file))
            {
               zip.UseUnicodeAsNecessary = true;
               //zip.CompressionLevel = Ionic.Zlib.CompressionLevel.None; 
               foreach (string f in newPhotoFiles.Values)
               {
                  zip.AddFile(f, "");
               }
               zip.Save();
            }

            //update cache
            PhotoNamesCache.Instance.Add(newPhotoFiles.Values.ToList());
            PhotoNamesCache.Instance.Save();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         if (File.Exists(file))
            return file;
         else
            return null;
      }
   }
}
