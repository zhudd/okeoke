using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
using Microsoft.Win32;

namespace OkeOke.Import
{
//流行歌曲||1||1|1
//1是语种 1原唱 0伴唱 
//1代表国语 2代表粤语 3台语 4英语 5日语 6韩语 7其它语种

   public class EhanTextImporter : ImporterBase
   {
      public override string Name { get { return "易翰(文本)"; } }

      public override bool FolderReprocessRequired { get { return true; } }

      public override bool FileSearchNotRequired { get { return true; } }


      Dictionary<string, MyKTV> _myKTVs = new Dictionary<string, MyKTV>();

      //indexed by type
      Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by lowercase name
      Dictionary<string, MySinger> _mySingers = new Dictionary<string, MySinger>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by lowercase name
      Dictionary<string, Singer> _newSingers = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);

      bool _sourceFileParsed = false;

      TextWriter _twSongLog;
      TextWriter _twSingerLog;
      TextWriter _twDebugLog;

      Dictionary<int, string> _languageMap = new Dictionary<int, string>();

      Dictionary<string, KTVType> _ktvTypeMap = new Dictionary<string, KTVType>();

      string _dbFileName = null;

      protected override void Initializing()
      {
         IgnoreFileExistedCheck = true;

         _newSingers.Clear();
         _myKTVs.Clear();

         try
         {
            //1代表国语 2代表粤语 3台语 4英语 5日语 6韩语 7其它语种
            _languageMap.Add(1, "zh-CN");
            _languageMap.Add(2, "zh-HK");
            _languageMap.Add(3, "zh-TW");
            _languageMap.Add(4, "en-US");
            _languageMap.Add(5, "ja-JP");
            _languageMap.Add(6, "ko-KR");

            _twSongLog = new StreamWriter(Path.Combine(PluginFolder, "songLog.txt"));
            _twSingerLog = new StreamWriter(Path.Combine(PluginFolder, "singerLog.txt"));

#if DEBUG
            _twDebugLog = new StreamWriter(Path.Combine(PluginFolder, "debugLog.txt"), true);
#endif
         }
         finally
         {
            if (_twSingerLog != null)
               _twSingerLog.Close();
            if (_twSongLog != null)
               _twSongLog.Close();
         }
      }

      public override void StartBatchImport()
      {
         _newSingers.Clear();
      }

      public override bool AddFile(string file, KTV ktv, out List<KTV> addedKTVs, out List<Singer> addedSingers, out List<KTVTag> addedKTVTaggings)
      {
         addedKTVs = new List<KTV>();
         addedSingers = new List<Singer>();
         addedKTVTaggings = new List<KTVTag>();
         MyKTV myktv = null;

         try
         {
            if (_twDebugLog != null)
               _twDebugLog.WriteLine("Adding file {0}", file);
             
            _myKTVs.TryGetValue(file.ToLowerInvariant(), out myktv);

            if (myktv == null)
               return false;

            #region create KTV, Singer objects
            List<Singer> singers = new List<Singer>();
            Dictionary<string, Singer> tempSingerDict = new Dictionary<string, Singer>();

            foreach (string singerName in myktv.SingerNames)
            {
               string singerNameInTrad = singerName.ToTraditionalChinese();
               string singerNameInSimplified = singerName.ToSimplifiedChinese();

               Singer singer;

               if (tempSingerDict.TryGetValue(singerNameInTrad, out singer) ||
                  tempSingerDict.TryGetValue(singerNameInSimplified, out singer))
                  continue;

               if (//!_newSingers.TryGetValue(singerName, out singer) &&
                  !_newSingers.TryGetValue(singerNameInTrad, out singer) &&
                  !_newSingers.TryGetValue(singerNameInSimplified, out singer))
               {
                  singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.Database, singerName);
                  if (singer == null)
                  {
                     singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.MasterDatabase, singerNameInSimplified);

                     if (singer != null)
                     {
                        singer = OkeDBHelper.CloneEntity(singer) as Singer;
                     }
                     else
                     {
                        MySinger mySinger = null;
                        if (_mySingers.TryGetValue(singerName, out mySinger))
                        {
                           singer = new Singer()
                           {
                              ID = Guid.NewGuid(),
                              Name = IsTraditionalChinese ? mySinger.Name.ToTraditionalChinese() : mySinger.Name.ToSimplifiedChinese(),
                              Acronym = !string.IsNullOrEmpty(mySinger.Acronym) ? mySinger.Acronym : OkeOke.SDK.chs2py.ConvertToAcr(mySinger.Name).ToUpperInvariant(),
                              Type = mySinger.Type,
                              Version = -1,
                           };
                        }
                        else
                        {
                           singer = new Singer()
                           {
                              ID = Guid.NewGuid(),
                              Name = IsTraditionalChinese ? singerNameInTrad : singerNameInSimplified,
                              Acronym = OkeOke.SDK.chs2py.ConvertToAcr(singerName).ToUpperInvariant(),
                              Type = 10,
                              Version = -1,
                           };
                        }
                     }
                     addedSingers.Add(singer);
                     tempSingerDict.Add(singer.Name, singer);
                  }
               }
               singers.Add(singer);
            }

            ktv.SongName = myktv.SongName;
            ktv.SongAcronym = myktv.Acronym;

            string language;
            if (_languageMap.TryGetValue(myktv.Language, out language))
               ktv.Language = language;
            else
               ktv.Language = null;
                        
            ktv.Type = _ktvTypeMap[myktv.Type].ID;

            ktv.AidOrg = myktv.Original;
            ktv.AidAcc = myktv.Accompaniment;

            //validate ktv
            if (string.IsNullOrEmpty(ktv.SongName))
            {
               return false;
            }

            if (singers.Count == 0)
            {
               ktv.SingerID = OkeDBHelper.UnknowSingerID;
               KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
               addedKTVs.Add(k);
            }
            else
            {
               foreach (Singer singer in singers)
               {
                  ktv.SingerID = singer.ID;
                  KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
                  addedKTVs.Add(k);
               }
            }

            //add ktv tagging
            if (singers.Count > 1)
            {
               KTVTag tagging = OkeDBAccessor.CreateKTVTag(ktv.ID.Value, singers.Count);
               if (tagging != null)
                  addedKTVTaggings.Add(tagging);
            }
            if (_twDebugLog != null)
               _twDebugLog.WriteLine("Added file {0}", file);

            foreach (Singer singer in addedSingers)
            {
               if (!_newSingers.ContainsKey(singer.Name))
               {
                  _newSingers.Add(singer.Name, singer);
               }
               else
               { }
            }
            #endregion
            return true;
         }
         catch
         {
            throw;
         }
      }

      public override List<string> ReprocessFolder(List<Folder> folders)
      {
         List<string> returnValue = new List<string>();

         OpenFileDialog dlg = new OpenFileDialog();
         dlg.Title = "选择易翰数据库导出文本文件";
         dlg.DefaultExt = ".txt";
         dlg.Filter = "易翰数据库导出文本文件|*.txt";

         // Display OpenFileDialog by calling ShowDialog method 
         Nullable<bool> result = dlg.ShowDialog();

         // Get the selected file name and display in a TextBox 
         if (result == true)
         {
            // Open document 
            string filename = dlg.FileName;
            _dbFileName = filename;
         }

         if (string.IsNullOrEmpty(_dbFileName))
            return returnValue;

         //parse db
         ParseDB();

         returnValue = _myKTVs.Keys.ToList();

         return returnValue;
      }

      private void ParseDB()
      {
         _myKTVs = new Dictionary<string, MyKTV>();

         using (StreamReader reader = new StreamReader(_dbFileName, System.Text.Encoding.GetEncoding("gb2312")))
         {
            while (!reader.EndOfStream)
            {
               //00110005||0.5英里||李宇春||LWYL||1312||5||流行歌曲||1||1||0||60||60||110005.mpg||F:\djsong||0||2||0||0||0||0||0||0||0
               string line = reader.ReadLine();
               if (string.IsNullOrEmpty(line))
                  continue;

               //try{
               string[] sections = line.Split(new string[] { "||" }, StringSplitOptions.RemoveEmptyEntries);
               if (sections.Length < 14)
                  continue;
               MyKTV ktv = new MyKTV()
               {
                  SongName = sections[1],
                  SingerNames = sections[2].Split(',').ToList(),
                  Acronym = sections[3],
                  Type = sections[6].Trim(),
                  Language = Convert.ToInt32(sections[7]),
                  Original = Convert.ToInt32(sections[8]),
                  Accompaniment = Convert.ToInt32(sections[9]),
                  Path = System.IO.Path.Combine(sections[13], sections[12]),
               };
               if (ktv.Path == null)
               {
                  if (_twDebugLog != null)
                  {
                     _twDebugLog.WriteLine("Fail to parse: " + line);
                  }
                  continue;
               }
               _myKTVs[ktv.Path.ToLowerInvariant()] = ktv;
            }
         }

         List<string> ktvTypes = (from k in _myKTVs.Values
                                  select k.Type).Distinct().ToList();
         Dictionary<string, KTVType> existingTypes = new Dictionary<string, KTVType>();
         foreach (KTVType t in OkeDBAccessor.Database.KTVType)
         {
            existingTypes[t.Name] = t;
         }
         Dictionary<string, KTVType> masterTypes = new Dictionary<string, KTVType>();
         foreach (KTVType t in OkeDBAccessor.MasterDatabase.KTVType)
         {
            masterTypes[t.Name] = t;
         }
         List<KTVType> newTypes = new List<KTVType>();
         foreach (string type in ktvTypes)
         {
            if (existingTypes.ContainsKey(type))
            {
               _ktvTypeMap[type] = existingTypes[type];
            }
            else
            {
               KTVType newType = null;
               if (masterTypes.ContainsKey(type))
               {
                  newType = OkeDBHelper.CloneEntity(masterTypes[type]) as KTVType;

               }
               else
               {
                  newType = new KTVType() { ID = Guid.NewGuid(), Name = type };
               }
               _ktvTypeMap[type] = newType;
               newTypes.Add(newType);
            }
         }
         if (newTypes.Count > 0)
         {
            OkeDBAccessor.Database.KTVType.InsertAllOnSubmit(newTypes);
            OkeDBAccessor.Database.SubmitChanges();
         }
      }

      class MySinger
      {
         public string Name { get; set; }

         public byte Type { get; set; }

         public string Acronym { get; set; }
      }

      class MyKTV
      {
         public string Path { get; set; }

         public string SongName { get; set; }

         public List<string> SingerNames { get; set; }

         public string Type { get; set; }

         public string Acronym { get; set; }

         public int Language { get; set; }

         public int Original { get; set; }

         public int Accompaniment { get; set; }
      }
   }
}

