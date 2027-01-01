using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Data;
using System.Data.SqlServerCe;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.IO;
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Diagnostics;
using System.Data.Linq.SqlClient;
namespace OkeOke.Import
{
   public class JFlashImporter : ImporterBase
   {
      public override string Name
      {
         get
         {
            return "JFlash";
         }
      }

      public override bool FolderReprocessRequired { get { return false; } }

      //indexed by name
      public Dictionary<string, Singer> NewSingers { get { return _newSingers; } }
      Dictionary<string, Singer> _newSingers = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);

      protected override void Initializing()
      {
      }

      public override bool AddFile(string file, KTV ktv, out List<KTV> addedKTVs, out List<Singer> addedSingers, out List<KTVTag> addedKTVTaggings)
      {
         addedKTVs = new List<KTV>();
         addedSingers = new List<Singer>();
         addedKTVTaggings = new List<KTVTag>();

         try
         {
            string singerName;
            string songName;

            string file_name = System.IO.Path.GetFileNameWithoutExtension(file);
            string[] parts = file_name.Split(new string[] {" - "}, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 2)
            {
               singerName = parts[0];
               songName = parts[1];
            }
            else if (parts.Length == 3)
            {
               int singerPartIndex = 0;
               if (parts[0].Count(Char.IsDigit) > parts[2].Count(Char.IsDigit))
                  singerPartIndex = 1;
               singerName = parts[singerPartIndex];
               songName = parts[singerPartIndex + 1];
            }
            else
               return false;

            singerName = singerName.Replace('_', ' ');
            songName = songName.Replace('_', ' ');

            Singer singer;

            bool singerAdded = false;
            if (_newSingers.TryGetValue(singerName, out singer))
            {
               singerAdded = true;
            }

            if (!singerAdded)
            {
               singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.Database, singerName);

               if (singer == null)
               {
                  singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.MasterDatabase, singerName);

                  if (singer != null)
                  {
                     singer = OkeDBHelper.CloneEntity(singer) as Singer;
                  }
                  else
                  {
                     singer = new Singer()
                     {
                        ID = Guid.NewGuid(),
                        Name = singerName,
                        Acronym = OkeOke.SDK.chs2py.ConvertToAcr(singerName).ToUpperInvariant(),
                        Type = 10,
                        Version = -1,
                     };
                  }
                  addedSingers.Add(singer);
                  _newSingers.Add(singerName, singer);
               }
            }

            ktv.SongName = songName;
            ktv.SongAcronym = OkeOke.SDK.chs2py.ConvertToAcr(songName).ToUpperInvariant();

            ktv.SingerID = singer.ID;
            KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
            addedKTVs.Add(k);

            return true;
         }
         catch
         {
            return false;
         }
      }

      public override void StartBatchImport()
      {
         _newSingers.Clear();
      }
   }
}

