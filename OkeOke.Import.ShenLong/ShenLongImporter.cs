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
    public class ShenLongImporter : ImporterBase
    {
        public override string Name { get { return "神龙"; } }

        //indexed by type
        Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

        //indexed by lowercase name
        Dictionary<string, MySinger> _mySingers = new Dictionary<string, MySinger>(StringComparer.InvariantCultureIgnoreCase);

        //indexed by lowercase file name
        Dictionary<string, MyKTV> _myKTVs = new Dictionary<string, MyKTV>(StringComparer.InvariantCultureIgnoreCase);

        //indexed by lowercase name
        Dictionary<string, Singer> _newSingers = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);

        bool _sourceFileParsed = false;

        TextWriter _twSongLog;
        TextWriter _twSingerLog;

        protected override void Initializing()
        {
           _newSingers.Clear();

           if (!_sourceFileParsed)
           {
              try
              {
                 _twSongLog = new StreamWriter(Path.Combine(PluginFolder, "songLog.txt"));
                 _twSingerLog = new StreamWriter(Path.Combine(PluginFolder, "singerLog.txt"));

                 string line = null;
                 StreamReader reader = new StreamReader(Path.Combine(PluginFolder, @"files\singer.txt"), Encoding.Unicode);
                 if (reader == null)
                 {
                    throw (new Exception("Failed to open file singer.txt"));
                 }

                 while (!reader.EndOfStream)
                 {
                    line = reader.ReadLine();

                    if (string.IsNullOrEmpty(line))
                       continue;

                    string[] info = line.Split(',');
                    if (info == null ||
                        info.Length != 5)
                    {
                       _twSingerLog.WriteLine(line);
                       continue;
                    }

                    if (_mySingers.ContainsKey(info[1].ToLowerInvariant()))
                       continue;

                    MySinger mySinger = new MySinger()
                    {
                       Name = info[1],
                       Type = Convert.ToByte(info[2]),
                       Acronym = !string.IsNullOrEmpty(info[4]) ? info[4] : OkeOke.SDK.chs2py.ConvertToAcr(info[4]).ToUpperInvariant(),
                    };
                    _mySingers.Add(mySinger.Name.ToLowerInvariant(), mySinger);
                 }

                 line = null;
                 
                 reader = new StreamReader(Path.Combine(PluginFolder, @"files\song.txt"), Encoding.Unicode);
                 if (reader == null)
                 {
                    throw (new Exception("Failed to open file song.txt"));
                 }

                 while (!reader.EndOfStream)
                 {
                    line = reader.ReadLine();

                    if (string.IsNullOrEmpty(line))
                       continue;

                    string[] info = line.Split(',');
                    if (info == null ||
                        info.Length != 10)
                    {
                       _twSongLog.WriteLine(line);
                       continue;
                    }

                    if (!_mySingers.ContainsKey(info[2].ToLowerInvariant()))
                    {                       
                       MySinger mySinger = new MySinger()
                       {
                          Name = info[2],
                          Type = 10,
                          Acronym = OkeOke.SDK.chs2py.ConvertToAcr(info[2]).ToUpperInvariant(),
                       };
                       _mySingers.Add(mySinger.Name.ToLowerInvariant(), mySinger);
                    }
                                        
                    MyKTV myktv = new MyKTV()
                    {
                       FileName = info[0],
                       SongName = info[1],
                       SingerName = info[2],
                       Type = info[3],
                       Acronym = info[4].ToUpperInvariant(),
                    };
                    _myKTVs.Add(myktv.FileName.ToLowerInvariant(), myktv);
                 }

                 AddKTVTypes();

                 _sourceFileParsed = true;
              }
              finally
              {
                 if (_twSingerLog != null)
                    _twSingerLog.Close();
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

           MyKTV myktv;
           if (!_myKTVs.TryGetValue(fileName.ToLowerInvariant(), out myktv))
              return false;

           string singerName = myktv.SingerName.ToLowerInvariant();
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
                             Name = IsTraditionalChinese ? mySinger.Name.ToTraditionalChinese() : mySinger.Name,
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
                            Name = IsTraditionalChinese ? singerName.ToTraditionalChinese() : singerName,
                            Acronym = OkeOke.SDK.chs2py.ConvertToAcr(myktv.SingerName).ToUpperInvariant(),
                            Type = 10,
                            Version = -1,
                        };
                     }
                 }
                 addedSingers.Add(singer);
                 _newSingers.Add(singerName, singer);
              }
           }

           ktv.SongName = myktv.SongName;
           ktv.SongAcronym = myktv.Acronym;
           ktv.SingerID = singer.ID;
           ktv.Language = "zh-CN"; //default
           switch (myktv.Type)
           {
              case "一般歌曲":
                 ktv.Type = _ktvTypeIDs["流行音乐"];
                 break;
              case "韩语歌曲":
                 ktv.Language = "ko-KR";
                 break;
              case "日语歌曲":
                 ktv.Language = "ja-JP";
                 break;
              case "英语歌曲":
                 ktv.Language = "en-US";
                 break;
              case "台语歌曲":
                 ktv.Language = "zh-TW";
                 break;
              default:
                 ktv.Type = _ktvTypeIDs[myktv.Type];
                 break;
           }

           if (!string.IsNullOrEmpty(myktv.Language))
              ktv.Language = myktv.Language;

           addedKTVs.Add(ktv);

           return true;
        }

        private void AddKTVTypes()
        {
            string[] types = new string[] { 
                "流行音乐",
                "各类舞曲" ,
                "民族歌曲",
                "情歌对唱",
                "革命老歌",
                "戏曲片段",
                "新歌推荐",
                "精彩片段",
                "电影欣赏"};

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
                _ktvTypeIDs[type.Name.ToSimplifiedChinese()] = type.ID;
            }

            _ktvTypeIDs["一般歌曲"] = _ktvTypeIDs["流行音乐"];
        }

        public override void StartBatchImport()
        {
           _newSingers.Clear();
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

           public string SingerName { get; set; }

           public string Type { get; set; }

           public string Acronym { get; set; }

           public string Language { get; set; }
        }
    }
}
