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
   public class HuaXinImporter : ImporterBase
   {
      public override string Name { get { return "华信"; } }

      //indexed by type
      Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by singer ID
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

                  string[] info = line.Split('\t');
                  if (info == null ||
                      info.Length != 5)
                  {
                     _twSingerLog.WriteLine(line);
                     continue;
                  }

                   string singerID = info[0];

                   if (_mySingers.ContainsKey(singerID))
                     continue;

                  MySinger mySinger = new MySinger()
                  {
                      ID = singerID,
                     Name = info[1],
                     Type = Convert.ToByte(info[2]),
                     Region = Convert.ToInt32(info[3]),
                     Acronym = !string.IsNullOrEmpty(info[4]) ? info[4] : OkeOke.SDK.chs2py.ConvertToAcr(info[4]).ToUpperInvariant(),
                  };
                  _mySingers.Add(singerID, mySinger);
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

                  string[] info = line.Split('\t');
                  if (info == null ||
                      info.Length != 7)
                  {
                     _twSongLog.WriteLine(line);
                     continue;
                  }

                  if (!_mySingers.ContainsKey(info[2]))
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
                     
                     SongName = info[0],
                     Acronym = info[1].ToUpperInvariant(),
                     
                     //Language = Convert.ToInt32(info[3]),
                     Type = info[4],
                     Channel = Convert.ToInt32(info[5]),
                     FileName = Path.GetFileName(info[6]),
                  };

                  myktv.SingerIDs.Add(info[2]);

//0001	国语
//0002	韩语
//0003	日语
//0004	台语
//0005	英语
//0006	粤语
//0007	潮语
//0008	越南语
//0009	菲律宾语

                  int langCode = Convert.ToInt32(info[3]);
                  switch (langCode)
                  {
                      case 1:
                          myktv.Language = "zh-CN";
                          break;
                          case 2:
                          myktv.Language = "ko-KR";
                          break;
                          case 3:
                          myktv.Language = "ja-JP";
                          break;
                          case 4:
                          myktv.Language = "zh-TW";
                          break;
                          case 5:
                          myktv.Language = "en-US";
                          break;
                          case 6:
                          myktv.Language = "zh-HK";
                          break;
                  }
                  if (_myKTVs.ContainsKey(myktv.FileName))
                  {
                      _myKTVs[myktv.FileName.ToLowerInvariant()].SingerIDs.Add(myktv.SingerIDs[0]);
                  }
                  else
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

         string fileName = Path.GetFileName(file);

         MyKTV myktv;
         if (!_myKTVs.TryGetValue(fileName.ToLowerInvariant(), out myktv))
            return false;

         List<Singer> singers = new List<Singer>();

         foreach (string singerID in myktv.SingerIDs)
         {
             MySinger mySinger;
             if (!_mySingers.TryGetValue(singerID, out mySinger))
                 return false;

             string singerNameLower = mySinger.Name.ToLowerInvariant();
             Singer singer = null;

             string singerNameInTrad = mySinger.Name.ToTraditionalChinese();
             string singerNameInSimplified = mySinger.Name.ToSimplifiedChinese();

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
                 singer = OkeDBAccessor.FindSingerByName(OkeDBAccessor.Database, singerNameLower);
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
                             Name = IsTraditionalChinese? mySinger.Name.ToTraditionalChinese() : mySinger.Name,
                             Acronym = OkeOke.SDK.chs2py.ConvertToAcr(mySinger.Name).ToUpperInvariant(),
                             Type = mySinger.Type,
                             Version = -1,
                         };
                     }
                     addedSingers.Add(singer);
                     _newSingers.Add(mySinger.Name, singer);
                 }
             }
             singers.Add(singer);
         }

         ktv.SongName = myktv.SongName;
         ktv.SongAcronym = myktv.Acronym;
         ktv.Language = myktv.Language;
         ktv.AidAcc = myktv.Channel == 1 ? (int)AudioChannel.Left : (int)AudioChannel.Right;
         ktv.AidOrg = myktv.Channel == 1 ? (int)AudioChannel.Right : (int)AudioChannel.Left;

         ktv.Type = _ktvTypeIDs[_myTypes[Convert.ToInt32(myktv.Type)]];

         foreach (Singer singer in singers)
         {
             ktv.SingerID = singer.ID;

             addedKTVs.Add(OkeDBHelper.CloneEntity(ktv) as KTV);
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

      Dictionary<int, string> _myTypes = new Dictionary<int, string>();

      private void AddKTVTypes()
      {
          _myTypes.Add(1, "合唱歌曲");
          _myTypes.Add(2, "怀旧金曲");
          _myTypes.Add(3, "DISC精选");
          _myTypes.Add(4, "各类舞曲");
          _myTypes.Add(5, "戏曲片段");
          _myTypes.Add(6, "儿童歌曲");
          _myTypes.Add(7, "生日歌曲");
          _myTypes.Add(8, "革命老歌");
          _myTypes.Add(9, "相声小品");
          _myTypes.Add(10, "喜庆歌曲");
          _myTypes.Add(13, "流行音乐");

         //for such small set, it's faster to grab all than query individually
         List<Guid> oldTypeIDs = (from t in OkeDBAccessor.Database.KTVType select t.ID).ToList();
         List<KTVType> newTypes = new List<KTVType>();
         foreach (string type in _myTypes.Values)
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

      class MySinger
      {
//SINGERNO	SINGERNAME	SINGERTYPE	PLACE	PYCODE
//0001	BEYOND	3	2	B

          public string ID { get; set; }

         public string Name { get; set; }

         public byte Type { get; set; }

//0001	大陆
//0002	港台
//0003	国外
         public int Region { get; set; }

         public string Acronym { get; set; }
      }

      class MyKTV
      {
          public MyKTV()
          {
              SingerIDs = new List<string>(); 
          }
//SONGNAME	FIRSTCHAR	SINGERNO	LANGUAGENO	SONGTYPE	CHANNELLEFT	FILEPATH
//我拿什么爱你	WNSMAN	0084	1	13	1	00001.wmv

         public string FileName { get; set; }

         public string SongName { get; set; }

         public List<string> SingerIDs { get; set; }

         public string Type { get; set; }

         public string Acronym { get; set; }

         public string Language { get; set; }

         public int Channel { get; set; }
      }
   }
}
