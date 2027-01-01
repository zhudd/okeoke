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
   public class ShiChuangTextImporter : ImporterBase
   {
      public override string Name { get { return "视窗3D(文本)"; } }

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
            //http://www.microsoft.com/resources/msdn/goglobal/default.mspx
            //-1	zh-hks
            //0	zh-hans
            //1	zh-hks
            //2	闽南话
            //3	en
            //4	jp
            //5	kr
            //6	bo-CN
            //7	other(French)

            _languageMap.Add(-1, "zh-HK");
            _languageMap.Add(0, "zh-CN");
            _languageMap.Add(1, "zh-HK");
            _languageMap.Add(2, "zh-TW");
            _languageMap.Add(3, "en-US");
            _languageMap.Add(4, "ja-JP");
            _languageMap.Add(5, "ko-KR");
            _languageMap.Add(6, "bo-CN");
            
            _twSongLog = new StreamWriter(Path.Combine(PluginFolder, "songLog.txt"));
            _twSingerLog = new StreamWriter(Path.Combine(PluginFolder, "singerLog.txt"));

//#if DEBUG
            _twDebugLog = new StreamWriter(Path.Combine(PluginFolder, "debugLog.txt"), true);
//#endif
         }
         finally
         {
            if (_twSingerLog != null)
               _twSingerLog.Close();
            //if (_twSongLog != null)
            //   _twSongLog.Close();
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

            _myKTVs.TryGetValue(System.IO.Path.GetFileName(file).ToLowerInvariant(), out myktv);

            if (myktv == null)
            {
               if (_twDebugLog != null)
                  _twDebugLog.WriteLine("Adding file {0} failed, ktv record not found. {1}", file, System.IO.Path.GetFileName(file).ToLowerInvariant());
               return false;
            }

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
                      
            if (_ktvTypeMap.ContainsKey(myktv.Type))
               ktv.Type = _ktvTypeMap[myktv.Type].ID;

            ktv.AidOrg = myktv.Original;
            ktv.AidAcc = myktv.Accompaniment;

            //validate ktv
            if (string.IsNullOrEmpty(ktv.SongName))
            {
               if (_twDebugLog != null)
                  _twDebugLog.WriteLine("Adding file {0} failed, SongName is empty!", file);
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
         catch(Exception ex)
         {
            if (_twDebugLog != null)
               _twDebugLog.WriteLine("Adding file {0} failed: {1}\n{2}", file, ex.Message, ex.StackTrace);
            throw;
         }
      }

      public override List<string> ReprocessFolder(List<Folder> folders)
      {
         List<string> returnValue = new List<string>();

         OpenFileDialog dlg = new OpenFileDialog();
         dlg.Title = "选择视窗3D数据库导出文本文件";
         dlg.DefaultExt = ".txt";
         dlg.Filter = "视窗3D数据库导出文本文件|*.txt";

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

         // get list of files in folders
         returnValue = FileSystemHelper.GetFiles(folders, null);

         _twSongLog.WriteLine(string.Format("Total number of files: {0}", returnValue.Count));
         foreach (string file in returnValue)
         {
            _twSongLog.WriteLine(file);
         }
         _twSongLog.Close();

         return returnValue;
      }

      private void ParseDB()
      {

         //0	流行音乐
         //1	民族歌曲
         //2	情歌对唱
         //3	革命老歌
         //4	生日快乐
         //5	戏曲片段
         //6	儿歌
         //7	各类舞曲
         //8	各类舞曲
         //9	流行经典
         //A	流行音乐
         //Z	流行音乐

         Dictionary<string, string> typeMap = new Dictionary<string, string>();
         typeMap.Add("0", "流行音乐");
         typeMap.Add("1", "民族歌曲");
         typeMap.Add("2", "情歌对唱");
         typeMap.Add("3", "革命老歌");
         typeMap.Add("4", "生日快乐");
         typeMap.Add("5", "戏曲片段");
         typeMap.Add("6", "儿歌");
         typeMap.Add("7", "各类舞曲");
         typeMap.Add("8", "各类舞曲");
         typeMap.Add("9", "经典歌曲");
         typeMap.Add("A", "流行音乐");
         typeMap.Add("Z", "流行音乐");

         _myKTVs = new Dictionary<string, MyKTV>();

         using (StreamReader reader = new StreamReader(_dbFileName))
         {
            while (!reader.EndOfStream)
            {
               //0    1        2     3         4          5    6         7     8     9                   12          13       14    15    16
               //歌名||歌手   ||语种||歌曲类型1||歌曲类型2||字数||歌曲拼音||原唱||伴音||日期               ||文件名    ||视频分类||新歌  ||公播 ||状态||
               //过火||张信哲 ||0   ||0        ||Z       ||2   ||GH     ||1   ||0   ||67||65||2009-09-02||809406.MKV||0      ||False||False||False||
               string line = reader.ReadLine();
               if (string.IsNullOrEmpty(line))
                  continue;

               ////龙飘飘-洋洋得意在今朝[国语][L][流行]
               //if (line.Contains("洋洋得意在今朝"))
               //{
               //   string s = line;
               //}

               //try{
               string[] sections = line.Split(new string[] { "||" }, StringSplitOptions.None);
               if (sections.Length < 17)
                  continue;
               MyKTV ktv = new MyKTV()
               {
                  SongName = sections[0],
                  //SingerNames = sections[1].Split(',').ToList(),
                  Acronym = sections[6],
                  Type = sections[3],
                  Language = Convert.ToInt32(sections[2]),
                  Original = Convert.ToInt32(sections[7]),
                  Accompaniment = Convert.ToInt32(sections[8]),
                  FileName = sections[12],
               };

               //public enum AudioChannel : int { Left = -1, Right = -2 };
               ktv.Original = ktv.Original == 0 ? -2 : -1;
               ktv.Accompaniment = ktv.Accompaniment == 0 ? -2 : -1;

               //singer ' ', 'vs', '+'
               ktv.SingerNames = new List<string>();
               string names = sections[1];
               if (!names.HasChineseChar())
               {
                  ktv.SingerNames.Add(names);
               }
               else
               {
                  ktv.SingerNames.AddRange(names.Split(new string[]{" ", "vs", "+"}, 100, StringSplitOptions.RemoveEmptyEntries));
               }

               if (ktv.FileName == null)
               {
                  if (_twDebugLog != null)
                  {
                     _twDebugLog.WriteLine("Fail to parse: " + line);
                  }
                  continue;
               }
               _myKTVs[ktv.FileName.ToLowerInvariant()] = ktv;

               if (_twDebugLog != null)
                  _twDebugLog.WriteLine("KTV record: {0}", ktv.FileName.ToLowerInvariant());
            }
         }

         if (_twDebugLog != null)
            _twDebugLog.WriteLine("--------------------- KTV records total: {0}", _myKTVs.Count);

         List<string> ktvTypes = new List<string>();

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
         foreach (var pair in typeMap)
         {
            List<string> mappedTypes = (from t in _ktvTypeMap.Values select t.Name).ToList();
            if (mappedTypes.Contains(pair.Value))
            {
               _ktvTypeMap[pair.Key] = (from t in _ktvTypeMap.Values where t.Name == pair.Value select t).First();
               continue;
            }

            if (existingTypes.ContainsKey(pair.Value))
            {
               _ktvTypeMap[pair.Key] = existingTypes[pair.Value];
            }
            else
            {
               KTVType newType = null;
               if (masterTypes.ContainsKey(pair.Value))
               {
                  newType = OkeDBHelper.CloneEntity(masterTypes[pair.Value]) as KTVType;
               }
               else
               {
                  newType = new KTVType() { ID = Guid.NewGuid(), Name = pair.Value };
               }
               _ktvTypeMap[pair.Key] = newType;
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
         public string FileName { get; set; }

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

