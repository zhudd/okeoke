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
using OkeOke.Net;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Import
{
   public class NamePatternImporter : ImporterBase
   {
      private NamePatternConfig _namePatternConfig;

      public override string Name 
      { 
         get 
         {   
            return OkeOke.Net.Properties.Resources.N_FileNamePatternMatch;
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
            List<string> singerNames;
            string songName;
            if (!_namePatternConfig.TryParse(file, out singerNames, out songName))
               return false;

            List<Singer> singers = new List<Singer>();
            
            foreach (string singerName in singerNames)
            {
               Singer singer;
               string singerNameInTrad = singerName.ToTraditionalChinese();
               string singerNameInSimplified = singerName.ToSimplifiedChinese();

               bool singerAdded = false;
               if (_newSingers.TryGetValue(singerNameInTrad, out singer))
               {
                  singerAdded = true;
               }
               else if (_newSingers.TryGetValue(singerNameInSimplified, out singer))
               {
                  singerAdded = true;
               }

               if (!singerAdded)
               {
                  singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, singerName);
                     
                  if (singer == null)
                  {
                     singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, singerName); 
                     
                     if (singer != null)
                     {
                        singer = OkeDBHelper.CloneEntity(singer) as Singer;
                        if (StaticAccessor.Configuration.IsUITraditionalChinese)
                        {
                           singer.Name = string.IsNullOrEmpty(singer.Name) ? singer.Name : singer.Name.ToTraditionalChinese();
                           singer.Alias = string.IsNullOrEmpty(singer.Alias) ? singer.Alias : singer.Alias.ToTraditionalChinese();
                        }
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
               singers.Add(singer);
            }

            ktv.SongName = songName;
            ktv.SongAcronym = OkeOke.SDK.chs2py.ConvertToAcr(songName).ToUpperInvariant();

            foreach (Singer singer in singers)
            {
               ktv.SingerID = singer.ID;
               KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
               addedKTVs.Add(k);
            }

            //add ktv tagging
            if (singers.Count > 1)
            {
               KTVTag tagging = StaticAccessor.OkeDBAccessor.CreateKTVTag(ktv.ID.Value, singers.Count);
               if (tagging != null)
                  addedKTVTaggings.Add(tagging);
            }

            return true;
         }
         catch
         {
            return false;
         }
      }

      public override void  Configure()
      {
         FileNameWindow fileNameWindow = new FileNameWindow();
         fileNameWindow.Owner = StaticAccessor.KTVRoom;
         fileNameWindow.ShowDialog();

         string sampleFileName = fileNameWindow.txtFileName.Text;
         string namePattern = string.Empty;
         bool hasSpace = false;
         bool foundSperator = false;
         char sperator = new char();
         if (!string.IsNullOrEmpty(sampleFileName.Trim()))
         {
            sampleFileName = Path.GetFileNameWithoutExtension(sampleFileName.Trim());
            
            foreach (char c in sampleFileName)
            {
               if (char.IsLetterOrDigit(c))
                  continue;

               if (c == ' ')
                  hasSpace = true;
               else
               {
                  foundSperator = true;
                  sperator = c;
                  break;
               } 
            }
         }

         if (foundSperator)
         {
            namePattern = string.Format("{0}{1}{2}", NamePatternConfig.SingerKey, sperator, NamePatternConfig.SongKey);
         }
         else if (hasSpace)
         {
            namePattern = string.Format("{0}{1}{2}", NamePatternConfig.SingerKey, ' ', NamePatternConfig.SongKey);
         }
         
         _namePatternConfig = new NamePatternConfig();
         if (!string.IsNullOrEmpty(namePattern))
         {
            _namePatternConfig.Pattern = namePattern;
         }

         NamePatternConfigWindow configWindow = new NamePatternConfigWindow(_namePatternConfig);
         configWindow.Owner = StaticAccessor.KTVRoom;
         configWindow.txtTest.Text = sampleFileName.Trim();
         configWindow.DataContext = _namePatternConfig;
         configWindow.ShowDialog();
      }

      public override void StartBatchImport()
      {
         _newSingers.Clear();
      }
   }
}
