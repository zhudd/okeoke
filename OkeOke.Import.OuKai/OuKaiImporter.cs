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

namespace OkeOke.Import
{
    public class OuKaiImporter : ImporterBase
    {
        public override string Name { get { return "欧凯"; } }

        //indexed by type
        Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

        //indexed by lowercase file name
        Dictionary<string, MyKTV> _myKTVs = new Dictionary<string, MyKTV>(StringComparer.InvariantCultureIgnoreCase);

        //indexed by lowercase name
        Dictionary<string, Singer> _newSingers = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);

        bool _sourceFileParsed = false;

        TextWriter _twSongLog;

        Dictionary<int, string> _ktvTypeMap = new Dictionary<int, string>();

        Dictionary<int, string> _languageMap = new Dictionary<int, string>();

        protected override void Initializing()
        {
           _newSingers.Clear();

           if (!_sourceFileParsed)
           {
               try
               {
                   _ktvTypeMap.Add(1, "流行音乐");
                   _ktvTypeMap.Add(2, "革命老歌");
                   _ktvTypeMap.Add(4, "卡通");
                   _ktvTypeMap.Add(8, "戏曲片段");
                   _ktvTypeMap.Add(81, "舞曲");
                   //_ktvTypeMap.Add(999, null);

                   _languageMap.Add(0, "zh-CN");
                   _languageMap.Add(1, "zh-HK");
                   _languageMap.Add(2, "zh-TW");
                   _languageMap.Add(3, "en");

                   _twSongLog = new StreamWriter(Path.Combine(PluginFolder, "songLog.txt"));

                   string line = null;
                   StreamReader reader = new StreamReader(Path.Combine(PluginFolder, @"files\song.txt"), Encoding.Unicode);
                   if (reader == null)
                   {
                       throw (new Exception("Failed to open file song.txt"));
                   }

                   while (!reader.EndOfStream)
                   {
                       line = reader.ReadLine();

                       if (string.IsNullOrEmpty(line))
                           continue;

                       string[] info = line.Split('{');
                       if (info == null ||
                           info.Length != 14)
                       {
                           _twSongLog.WriteLine(line);
                           continue;
                       }

                       MyKTV myktv = new MyKTV()
                       {
                           FileName = Path.GetFileNameWithoutExtension(info[13]),
                           Name = info[1],
                           //SingerName = info[2],
                           Type = Convert.ToInt32(info[3]),
                           Language = Convert.ToInt32(info[4]),
                           IsGroup = info[5] == "1",
                           WaveCount = Convert.ToInt32(info[9]),
                           WaveType = Convert.ToInt32(info[10]),
                           Acronym = info[7].ToUpperInvariant(),
                       };

                       string[] delimiters = new string[] { "vs", "VS", "/", "&" };

                       foreach (string s in delimiters)
                       {
                           if (info[2].Contains(s))
                           {
                               string[] singers = info[2].Replace(s, "&").Split('&');
                               myktv.SingerNames.AddRange(singers);
                               break;
                           }
                       }
                       if (myktv.SingerNames.Count == 0)
                           myktv.SingerNames.Add(info[2]);

                       if (!_myKTVs.ContainsKey(myktv.FileName.ToLowerInvariant()))
                           _myKTVs.Add(myktv.FileName.ToLowerInvariant(), myktv);
                       else
                           _twSongLog.WriteLine(line);
                   }

                   AddKTVTypes();

                   _sourceFileParsed = true;
               }
               catch 
               {
                   throw;
               }
              finally
              {
                 if (_twSongLog != null)
                    _twSongLog.Close();
              }
           }

           if (!_sourceFileParsed)
              throw new Exception("Parsing file failed!");
        }

        public override bool AddFile(string file, KTV ktv, out List<KTV> addedKTVs, out List<Singer> addedSingers, out List<KTVTag> addedKTVTaggings)
        {
           addedKTVs = new List<KTV>();
           addedSingers = new List<Singer>();
           addedKTVTaggings = new List<KTVTag>();

           string fileName = Path.GetFileNameWithoutExtension(file);

           List<Singer> singers = new List<Singer>();

           MyKTV myktv;
           if (!_myKTVs.TryGetValue(fileName.ToLowerInvariant(), out myktv))
              return false;

           foreach (string singerName in myktv.SingerNames)
           {
              string lowerSingerName = singerName;
              Singer singer = null;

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
                 singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.Database, lowerSingerName);
                 if (singer == null)
                 {
                    singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.MasterDatabase, singerNameInSimplified);

                    if (singer != null)
                    {
                       singer = OkeDBHelper.CloneEntity(singer) as Singer;
                    }
                    else
                    {
                       singer = new Singer()
                       {
                          ID = Guid.NewGuid(),
                          Name = IsTraditionalChinese ? singerName.ToTraditionalChinese() : singerName,
                          Acronym = OkeOke.SDK.chs2py.ConvertToAcr(singerName).ToUpperInvariant(),
                          Type = 10,
                          Version = -1,
                       };
                    }
                    addedSingers.Add(singer);
                    _newSingers.Add(lowerSingerName, singer);
                 }
              }
              singers.Add(singer);
           }

           ktv.SongName = myktv.Name;
           ktv.SongAcronym = myktv.Acronym;
           if(_ktvTypeMap.ContainsKey(myktv.Type))
               ktv.Type = _ktvTypeIDs[_ktvTypeMap[myktv.Type]];

           ktv.Language = _languageMap[myktv.Language];

            //in case get video info failed
           if (ktv.AudioTrackNum == null || ktv.AudioTrackNum == 1)
           {
              switch (myktv.WaveCount)
              {
                 case 0:
                    ktv.AidOrg = (int)(myktv.WaveType == 0 ? AudioChannel.Left : AudioChannel.Right);
                    ktv.AidAcc = (int)(myktv.WaveType == 0 ? AudioChannel.Right : AudioChannel.Left);
                    break;
                 case 1:
                    ktv.AidOrg = (int)(myktv.WaveType == 0 ? AudioChannel.Left : AudioChannel.Right);
                    ktv.AidAcc = ktv.AidOrg;
                    break;
                 case 2:
                    ktv.AidAcc = (int)(myktv.WaveType == 0 ? AudioChannel.Right : AudioChannel.Left);
                    ktv.AidOrg = ktv.AidAcc;
                    break;
              }
           }
           else if (ktv.AudioTrackNum == 2)
           {
              int aid0 = ktv.AidAcc.Value>ktv.AidOrg.Value?ktv.AidOrg.Value: ktv.AidAcc.Value;
              int aid1 = ktv.AidAcc.Value>ktv.AidOrg.Value?ktv.AidAcc.Value: ktv.AidOrg.Value;

              switch (myktv.WaveCount)
              {
                 case 0:
                    ktv.AidOrg = myktv.WaveType == 0 ? aid0 : aid1;
                    ktv.AidAcc = myktv.WaveType == 0 ? aid1 : aid0;
                    break;
                 case 1:
                    ktv.AidOrg = myktv.WaveType == 0 ? aid0 : aid1;
                    ktv.AidAcc = ktv.AidOrg;
                    break;
                 case 2:
                    ktv.AidAcc = myktv.WaveType != 0 ? aid0 : aid1;
                    ktv.AidOrg = ktv.AidAcc;
                    break;
              }
           }

           ktv.Language = "zh-CN"; //default

           foreach (Singer s in singers)
           {
              ktv.SingerID = s.ID;
              KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
              addedKTVs.Add(k);
           }

           //add ktv tagging
           if (singers.Count > 1)
           {
              KTVTag tagging = OkeDBAccessor.CreateKTVTag(ktv.ID.Value, singers.Count);
              if (tagging != null)
                 addedKTVTaggings.Add(tagging);
           }

           return true;
        }

        private void AddKTVTypes()
        {
           string[] types = new string[] 
           { 
            "流行音乐",
            "革命老歌",
            "儿童歌曲",  //"卡通",
            "戏曲片段",
            "各类舞曲",  //"舞曲"
           };

           //for such small set, it's faster to grab all than query individually
           List<Guid> oldTypeIDs = (from t in OkeDBAccessor.Database.KTVType select t.ID).ToList();
           List<KTVType> newTypes = new List<KTVType>();
           foreach (string type in types)
           {
              Guid guid = new Guid(MediaFileIdentifier.GetMd5Sum(type.ToSimplifiedChinese()));
              if (!oldTypeIDs.Contains(guid))
              {
                 newTypes.Add(new KTVType()
                 {
                    ID = guid,
                    Name = IsTraditionalChinese ? type.ToTraditionalChinese() : type,
                 });
              }
           }

           if (newTypes.Count > 0)
           {
              OkeDBAccessor.Database.KTVType.InsertAllOnSubmit(newTypes);
              OkeDBAccessor.Database.SubmitChanges();
           }

           var allTypes = OkeDBAccessor.Database.KTVType.ToList();
           foreach (KTVType type in allTypes)
           {
              _ktvTypeIDs[type.Name] = type.ID;
           }
        }

        public override void StartBatchImport()
        {
           _newSingers.Clear();
        }

        class MyKTV
        {
           public MyKTV()
           {
              SingerNames = new List<string>();
           }

           public string Name { get; set; }

           //use VS or / to delimit each singer
           public List<string> SingerNames { get; set; }

            //类型	
            //1	流行音乐
            //2	革命老歌
            //4	卡通
            //8	戏曲片段
            //81	舞曲
            //999	未知
           public int Type { get; set; }

            //语言	
            //0	普通话
            //1	粤语
            //2	闽南语
            //3	英语
           public int Language { get; set; }

           //是否合唱	
           public bool IsGroup { get; set; }

           public string Acronym { get; set; }

            //0	原唱+伴唱
            //1	只有原唱
            //2	只有伴唱
           public int WaveCount { get; set; }

            //原唱音轨位置	
            //0	第一音轨/左声道
            //1	第二音轨/右声道
           public int WaveType { get; set; }

           public string FileName { get; set; }
        }
    }
}
