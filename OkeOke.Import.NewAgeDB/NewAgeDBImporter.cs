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
using System.Runtime.Serialization;
using System.Xml;
using Microsoft.Win32;
using System.Data.OleDb;
using System.Windows;

namespace OkeOke.Import
{
   public class NewAgeDBImporter : ImporterBase
   {
      public override string Name { get { return "礼光数据库(从mdb文件导入)"; } }

      public override bool FolderReprocessRequired { get { return true; } }

      public override bool FileSearchNotRequired { get { return true; } }

      //indexed by type
      Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by type
      Dictionary<int, Guid> _ktvTypeNewAgeIDs = new Dictionary<int, Guid>();

      //new age type string
      List<string> _ktvTypeNewAgeNames = new List<string>();

      //indexed by lowercase name
      Dictionary<string, MySinger> _mySingers = new Dictionary<string, MySinger>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by lowercase file name
      Dictionary<string, MyKTV> _myKTVs = new Dictionary<string, MyKTV>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by lowercase name
      Dictionary<string, Singer> _newSingers = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);

      bool _sourceFileParsed = false;

      TextWriter _twSongLog;
      TextWriter _twSingerLog;
      TextWriter _twDebugLog;

      Dictionary<int, string> _languageMap = new Dictionary<int, string>();
      Dictionary<string, string> _languageNameMap = new Dictionary<string, string>();

      string _dbFileName = null;

      protected override void Initializing()
      {
         IgnoreFileExistedCheck = true;

         _newSingers.Clear();

         if (!_sourceFileParsed)
         {
            try
            {
               _twSongLog = new StreamWriter(Path.Combine(PluginFolder, "songLog.txt"));
               _twSingerLog = new StreamWriter(Path.Combine(PluginFolder, "singerLog.txt"));

               //string line = null;
               //StreamReader reader = new StreamReader(Path.Combine(PluginFolder, @"files\singer.txt"), Encoding.Unicode);
               //if (reader == null)
               //{
               //    throw (new Exception("Failed to open file singer.txt"));
               //}

               //while (!reader.EndOfStream)
               //{
               //    line = reader.ReadLine();

               //    if (string.IsNullOrEmpty(line))
               //        continue;

               //    //556,齐秦,,QQ,齐秦.JPG,0,0,0
               //    string[] info = line.Split(',');
               //    if (info == null ||
               //        info.Length != 8)
               //    {
               //        _twSingerLog.WriteLine(line);
               //        continue;
               //    }

               //    if (_mySingers.ContainsKey(info[1].ToLowerInvariant()))
               //        continue;

               //    MySinger mySinger = new MySinger()
               //    {
               //        Name = info[1],
               //        //Type = Convert.ToByte(info[6]),
               //        Acronym = !string.IsNullOrEmpty(info[3]) ? info[3].ToUpper() : OkeOke.SDK.chs2py.ConvertToAcr(info[3]).ToUpper(),
               //    };
               //    byte type = Convert.ToByte(info[6]);
               //    switch (type)
               //    {
               //        case 0:
               //            mySinger.Type = Convert.ToByte(SingerType.Male);
               //            break;
               //        case 1:
               //            mySinger.Type = Convert.ToByte(SingerType.Female);
               //            break;
               //        case 2:
               //        case 3:
               //            mySinger.Type = Convert.ToByte(SingerType.Group);
               //            break;
               //    }
               //    _mySingers.Add(mySinger.Name.ToLowerInvariant(), mySinger);
               //}

               //line = null;

               //reader = new StreamReader(Path.Combine(PluginFolder, @"files\song.txt"), Encoding.Unicode);
               //if (reader == null)
               //{
               //    throw (new Exception("Failed to open file song.txt"));
               //}

               //while (!reader.EndOfStream)
               //{
               //    line = reader.ReadLine();

               //    if (string.IsNullOrEmpty(line))
               //        continue;

               //    //strSongName	strSongPinYin	bytSongType	bytSongMedia	bytLanguage	bytChorus	strSignFile	strPath	strSingerName bytChannel
               //    //三个心愿	SGXY	0	10	0	0	F.I.R--三个心愿[瑞影].KSC	\\BRUIN\JXIONG\NEWAGE\SONG\67\	R 1

               //    string[] info = line.Split('{');
               //    if (info == null ||
               //        info.Length != 10)
               //    {
               //        _twSongLog.WriteLine(line);
               //        continue;
               //    }

               //    string kscFile = Path.Combine(info[7], info[6]);
               //    if (_myKTVs.ContainsKey(Path.GetFileNameWithoutExtension(kscFile).ToLowerInvariant()))
               //    {
               //        _twSongLog.WriteLine(line);
               //        continue;
               //    }

               //    if (!_mySingers.ContainsKey(info[8].ToLowerInvariant()))
               //    {
               //        MySinger mySinger = new MySinger()
               //        {
               //            Name = info[8],
               //            Type = Convert.ToByte(SingerType.Unknown),
               //            Acronym = OkeOke.SDK.chs2py.ConvertToAcr(info[8]).ToUpper(),
               //        };
               //        _mySingers.Add(mySinger.Name.ToLowerInvariant(), mySinger);
               //    }

               //    MyKTV myktv = new MyKTV()
               //    {
               //        FileName = kscFile, //this might not tbe the media file
               //        SongName = info[0],

               //        Type = Math.Max(Convert.ToInt32(info[3]), 0),
               //        Acronym = info[1].ToUpper(),
               //        Channel = Convert.ToInt32(info[9]),
               //    };

               //    string[] singers = info[8].Split('_');
               //    myktv.SingerNames = singers.ToList();

               //    int languageID = Convert.ToInt32(info[4]);
               //    string language;
               //    if (_languageMap.TryGetValue(languageID, out language))
               //    {
               //        myktv.Language = language;
               //    }

               //    //info[5] //TODO: add tag of multiple singers

               //    _myKTVs.Add(Path.GetFileNameWithoutExtension(kscFile).ToLowerInvariant(), myktv);
               //}

               AddKTVTypes();

               _sourceFileParsed = true;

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

         if (!_sourceFileParsed)
            throw new Exception("Parsing file failed!");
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
            if (Path.GetExtension(file).ToLowerInvariant() == ".ksc")
            {
               #region get ktv from ksc
               string kscFileName = file;

               if (!string.IsNullOrEmpty(kscFileName) &&
                  _kscRecords.ContainsKey(kscFileName))
               {
                  _myKTVs.TryGetValue(kscFileName.ToLowerInvariant(), out myktv);
               }
               #endregion
            }
            else
            {
               _myKTVs.TryGetValue(file.ToLowerInvariant(), out myktv);
            }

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

            ktv.Language = myktv.Language != null ? myktv.Language : "zh-CN"; //default
            Guid typeID;
            if (!_ktvTypeNewAgeIDs.TryGetValue(myktv.Type, out typeID))
            {
               //default to pop
               _ktvTypeNewAgeIDs.TryGetValue(0, out typeID);
            }
            ktv.Type = typeID;

            switch (myktv.Channel)
            {
               case 0:
                  ktv.AidOrg = (int)AudioChannel.Left;
                  ktv.AidAcc = (int)AudioChannel.Right;
                  break;
               case 1:
                  ktv.AidOrg = (int)AudioChannel.Right;
                  ktv.AidAcc = (int)AudioChannel.Left;
                  break;
               case 2:
                  ktv.AidOrg = (int)AudioChannel.Left;
                  ktv.AidAcc = (int)AudioChannel.Right;
                  break;
               case 3:
                  if (ktv.AudioTrackNum == null || ktv.AudioTrackNum == 1)
                  {
                     ktv.AidOrg = 0;
                     ktv.AidAcc = 1;
                  }
                  //else use default, since newage does not diff tracks
                  break;
               case 12:
                  ktv.AidOrg = 1;
                  ktv.AidAcc = 0;
                  break;
               case 21:
                  ktv.AidOrg = 0;
                  ktv.AidAcc = 1;
                  break;
               //unknown state 22
               //case 22:
               //     break;
            }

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

      private void AddKTVTypes()
      {
         string[] types = new string[] { 
                "流行音乐",  //0
                "各类舞曲" , //1
                "戏曲片段",  //2
                "民族歌曲",  //3
                "儿童歌曲", //4
                "生日歌曲",   //5
                "革命老歌",  //6
                "怀旧老歌" ,  //7
                "迪斯科",   //8
                "情歌对唱", //9
                "影视插曲", //10
                "快歌串烧", //11
           };

         string[] newAgeTypes = new string[] { 
                "流行",  //0
                "舞曲" , //1
                "戏曲",  //2
                "民歌",  //3
                 "儿歌",     //4
                 "生日歌",   //5
                "革命歌",  //6
                 "怀旧歌" ,  //7
                 "迪斯科",   //8
                 "情歌对唱", //9
                 "影视插曲", //10
                 "快歌串烧", //11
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
            _ktvTypeIDs[type.Name.ToSimplifiedChinese()] = type.ID;
         }

         for (int i = 0; i < types.Length; i++)
         {
            _ktvTypeNewAgeIDs.Add(i, _ktvTypeIDs[types[i]]);
         }

         _ktvTypeNewAgeNames = newAgeTypes.ToList();

         _languageMap.Add(0, "zh-CN");
         _languageMap.Add(1, "zh-HK");
         _languageMap.Add(2, "zh-TW");
         _languageMap.Add(3, "en-US");
         _languageMap.Add(4, "ja-JP");
         _languageMap.Add(5, "ko-KR");

         _languageNameMap.Add("国语", "zh-CN");
         _languageNameMap.Add("粤语", "zh-HK");
         _languageNameMap.Add("台语", "zh-TW");
         _languageNameMap.Add("英语", "en-US");
         _languageNameMap.Add("日语", "ja-JP");
         _languageNameMap.Add("韩语", "ko-KR");
      }

      /// <summary>
      /// file, ksc file name indexed by media file name (lowercase, full path)
      /// </summary>
      Dictionary<string, string> _kscRecords = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);

      /// <summary>
      /// file, myktv indexed by media file name (lowercase, full path)
      /// </summary>
      Dictionary<string, MyKTV> _mediaFileRecords = new Dictionary<string, MyKTV>(StringComparer.InvariantCultureIgnoreCase);

      public override List<string> ReprocessFolder(List<Folder> folders)
      {
         List<string> returnValue = new List<string>();

         _kscRecords.Clear();
         _mediaFileRecords.Clear();

         OpenFileDialog dlg = new OpenFileDialog();
         dlg.Title = "选择礼光数据库文件";
         dlg.DefaultExt = ".mdb";
         dlg.Filter = "礼光数据库文件 (song.mdb, newage.mdb)|*.mdb";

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

      [DataContract]
      class MySinger
      {
         [DataMember]
         public string Name { get; set; }

         [DataMember]
         public byte Type { get; set; }

         [DataMember]
         public string Acronym { get; set; }
      }

      [DataContract]
      class MyKTV
      {
         public MyKTV()
         {
            SingerNames = new List<string>();
         }

         [DataMember]
         public string FileName { get; set; }

         [DataMember]
         public string SongName { get; set; }

         [DataMember]
         public List<string> SingerNames { get; set; }

         [DataMember]
         public int Type { get; set; }

         [DataMember]
         public string Acronym { get; set; }

         [DataMember]
         public string Language { get; set; }

         [DataMember]
         /// <summary>
         /// 0,1: right, 2: left, 3: stereo
         /// </summary>
         public int Channel { get; set; }

         [DataMember]
         public string Path { get; set; }

         [DataMember]
         public int VolumeCompensate { get; set; }

         [DataMember]
         public int Topic { get; set; }
      }

      [DataContract]
      class CachedKSCData
      {
         [DataMember]
         public Dictionary<string, KeyValuePair<MyKTV, DateTime>> MyKTVs = new Dictionary<string, KeyValuePair<MyKTV, DateTime>>(StringComparer.InvariantCultureIgnoreCase);
      }

      private CachedKSCData LoadCachedKSCData()
      {
         try
         {
            CachedKSCData cache = null;

            string cacheFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"data", "CachedKSCData.zip"));
            Uri uri = System.IO.Packaging.PackUriHelper.CreatePartUri(new Uri("CachedKSCData.xml", UriKind.Relative));
            using (System.IO.Packaging.Package package = System.IO.Packaging.Package.Open(cacheFile, FileMode.Open, FileAccess.Read))
            {
               System.IO.Packaging.PackagePart part = package.GetPart(uri);
               DataContractSerializer ser = new DataContractSerializer(typeof(CachedKSCData));
               cache = ser.ReadObject(part.GetStream()) as CachedKSCData;
            }

            return cache;
         }
         catch { }
         return new CachedKSCData();
      }

      private void SaveCachedKSCData(CachedKSCData cache)
      {
         try
         {
            string cacheFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"data", "CachedKSCData.zip"));
            Uri uri = System.IO.Packaging.PackUriHelper.CreatePartUri(new Uri("CachedKSCData.xml", UriKind.Relative));
            XmlWriterSettings XML_WRITER_SETTINGS = new XmlWriterSettings() { Indent = true, CloseOutput = true };
            using (System.IO.Packaging.Package package = System.IO.Packaging.Package.Open(cacheFile, FileMode.Create, FileAccess.ReadWrite))
            {
               System.IO.Packaging.PackagePart part = package.CreatePart(uri, System.Net.Mime.MediaTypeNames.Text.Xml, System.IO.Packaging.CompressionOption.Normal);
               DataContractSerializer ser = new DataContractSerializer(typeof(CachedKSCData));

               using (XmlWriter xmlWriter = XmlWriter.Create(part.GetStream(), XML_WRITER_SETTINGS))
               {
                  ser.WriteObject(xmlWriter, cache);
               }
            }
         }
         catch { }
      }

      public override void StartBatchImport()
      {
         _newSingers.Clear();
      }

      private MyKTV ParseFromLines(string[] lines, string file)
      {
         try
         {
            MyKTV myktv = new MyKTV();
            foreach (string line in lines)
            {
               if (string.IsNullOrEmpty(line))
                  continue;

               if (string.IsNullOrEmpty(line.Trim()))
                  continue;

               if (_twDebugLog != null)
               {
                  _twDebugLog.WriteLine(line);
               }

               //while (!reader.EndOfStream)
               //{
               //    string line = reader.ReadLine();

               //karaoke.tag('歌名', '小镇姑娘');
               //karaoke.tag('缩写', 'XZGN');
               //karaoke.tag('歌手', '陶喆');
               //karaoke.tag('语种', '国语');
               //karaoke.tag('歌类', '男人');
               //karaoke.tag('风格', '流行');
               //karaoke.tag('声道', '2');
               //karaoke.CommonVideo := '陶喆-小镇姑娘.rmvb';

               //karaoke.tag('歌名', '爱过以后');
               //karaoke.tag('缩写', 'AGYH');
               //karaoke.tag('歌手', '毛宁_杨钰莹');
               //karaoke.tag('语种', '国语');
               //karaoke.tag('歌类', '乐队');
               //karaoke.tag('风格', '情歌对唱');
               //karaoke.tag('声道', '2');
               //karaoke.CommonVideo := '毛宁_杨钰莹-爱过以后[新时代].rmvb';

               Match matchKey = Regex.Match(line, @"tag\('([^']+)'.*");
               Match matchValue = Regex.Match(line, @",[^']*'(.+)'\);");
               if (matchKey.Success && matchValue.Success)
               {
                  string key = matchKey.Groups[1].Value.ToSimplifiedChinese();
                  string value = matchValue.Groups[1].Value;
                  switch (key)
                  {
                     case "歌名":
                        myktv.SongName = value;
                        break;
                     case "缩写":
                        myktv.Acronym = value.ToUpperInvariant();
                        break;
                     case "歌手":
                        string[] singers = value.Split(new char[] { '_', '+', '/' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                        if (singers.Length == 0 && value.HasChineseChar())
                           singers = value.Split(new string[] { "vs", "VS" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                        myktv.SingerNames = singers.ToList();

                        break;
                     case "语种":
                        string language;
                        if (_languageNameMap.TryGetValue(value, out language))
                        {
                           myktv.Language = language;
                        }
                        break;
                     case "歌类":
                        break;
                     case "风格":
                        myktv.Type = _ktvTypeNewAgeNames.IndexOf(value);

                        break;
                     case "声道":
                        myktv.Channel = Convert.ToInt32(value);
                        break;
                  }
               }
               else if (line.ToLowerInvariant().Contains("karaoke.commonvideo"))
               {
                  matchValue = Regex.Match(line, @"'(.*)'.*;.*");
                  myktv.FileName = matchValue.Success ? Path.Combine(Path.GetDirectoryName(file), matchValue.Groups[1].Value) : string.Empty;
               }
            }
            return myktv;
         }
         catch (Exception ex)
         {
            if (_twDebugLog != null)
            {
               _twDebugLog.WriteLine(ex.Message + ex.StackTrace);
            }
            return null;
         }
      }

      void ParseDB()
      {
         OleDbConnection connection = null;
         try
         {
            string connString;
            string password = "song1234";
            bool isOldVersion = false;
            connString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0;Data Source='{0}';Jet OLEDB:Database Password={1};", _dbFileName.Replace("'", "''"), password);

            try
            {
               connection = new OleDbConnection(connString);
               connection.Open();

            }
            catch
            {
               password = "20030701light";
               connString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0;Data Source='{0}';Jet OLEDB:Database Password={1};", _dbFileName.Replace("'", "''"), password);

               try
               {
                  connection = new OleDbConnection(connString);
                  connection.Open();
                  isOldVersion = true;
               }
               catch
               {
               }
            }

            if (connection == null)
            {
               //ask for password
               MessageBox.Show("打开数据库失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            OnNewMessage(new MessageEventArgs(string.Format("读取礼光数据库...")));

            string sqlCmd;
            OleDbCommand cmd;
            OleDbDataReader reader;

            if (isOldVersion)
            {
               #region old version
               sqlCmd = @"SELECT " +
                              "strSongName," +
                              "strSongPinYin," +
                              "bytSongType," +
                              "bytLanguage," +
                              "strPath," +
                              "strSingerName," +
                              "bytChannel," +
                              "lngVolumeCompensate," +
                              "strSignFile" +
                              " FROM Song";

               cmd = new OleDbCommand(sqlCmd);
               cmd.Connection = connection;

               reader = cmd.ExecuteReader();

               _myKTVs = new Dictionary<string, MyKTV>();
               while (reader.Read())
               {
                  try
                  {
                     MyKTV myKTV = new MyKTV()
                     {
                        SongName = reader.GetString(0),
                        Acronym = reader.GetString(1),
                        Type = Convert.ToInt32(reader.GetByte(2)),
                        //Language = reader.GetInt32(3),
                        Path = Path.Combine(reader.GetString(4), reader.GetString(8)),
                        //SingerNames
                        //Channel = Convert.ToInt32(reader.GetString(6)),
                        VolumeCompensate = reader.GetInt32(7),
                     };

                     if (string.IsNullOrEmpty(myKTV.Path))
                        continue;

                     int channel;
                     if (int.TryParse(reader.GetString(6), out channel))
                        myKTV.Channel = channel;

                     int langID = Convert.ToInt32(reader.GetByte(3));
                     if (_languageMap.ContainsKey(langID))
                        myKTV.Language = _languageMap[langID];
                     else
                        myKTV.Language = "zh-CN";

                     string names = reader.GetString(5);
                     string[] singers = names.Split(new char[] { '_', '+', '/' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     if (singers.Length == 0 && names.HasChineseChar())
                        singers = names.Split(new string[] { "vs", "VS" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     myKTV.SingerNames = (from s in singers select s.Trim()).ToList();

                     _myKTVs[myKTV.Path.ToLowerInvariant()] = myKTV;
                  }
                  catch (Exception ex)
                  {
                     if (_twDebugLog != null)
                        _twDebugLog.WriteLine("error: {0}\n{1}", ex.Message, ex.StackTrace);
                  }
               }
               reader.Close();

               CachedKSCData cache = LoadCachedKSCData();
               bool cacheChanged = false;

               //read ksc
               int totalKSCCount = _myKTVs.Count;
               OnNewMessage(new MessageEventArgs(string.Format("读取{0}个KSC文件...", totalKSCCount)));
               int counter = 0;
               List<string> ktvFiles = new List<string>();
               foreach (string file in _myKTVs.Keys)
               {
                  #region read ksc file
                  try
                  {
                     MyKTV myktv = null;
                     string mediaFile;
                     FileInfo info = new FileInfo(file);
                     DateTime lastModified = info.LastWriteTimeUtc;

                     KeyValuePair<MyKTV, DateTime> pair;

                     if (cache.MyKTVs.TryGetValue(file, out pair))
                     {
                        if (lastModified == pair.Value &&
                           !string.IsNullOrEmpty(pair.Key.SongName))
                        {
                           myktv = pair.Key;

                           mediaFile = Path.Combine(Path.GetDirectoryName(file), myktv.FileName).ToUpperInvariant();

                           ktvFiles.Add(mediaFile);

                           if (!_kscRecords.ContainsKey(mediaFile))
                              _kscRecords.Add(mediaFile, file.ToUpperInvariant());

                           if (!_mediaFileRecords.ContainsKey(mediaFile))
                              _mediaFileRecords.Add(mediaFile, myktv);
                        
                           _myKTVs[file.ToLowerInvariant()] = myktv;
                           continue;
                        }
                        else
                        {
                           cache.MyKTVs.Remove(file);
                        }
                     }

                     cacheChanged = true;

                     if (!File.Exists(file))
                     {
                        if (_twDebugLog != null)
                           _twDebugLog.WriteLine(string.Format("File not found: {0}", file));
                        continue;
                     }

                     //_twDebugLog.WriteLine("Start processing ksc: {0}", file);
                     myktv = new MyKTV();

                     string[] lines;
                     byte[] bytes;
                     using (BinaryReader breader = new BinaryReader(File.OpenRead(file)))
                     {
                        bytes = breader.ReadBytes(Convert.ToInt32(breader.BaseStream.Length));
                     }

                     #region try differnt encoding
                     try
                     {
                        Encoding enc = System.Text.Encoding.GetEncoding("gb2312");
                        string s = enc.GetString(bytes);
                        lines = s.Split(new string[] { "\r\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                     }
                     catch
                     {
                        Encoding enc = System.Text.Encoding.Unicode;
                        string s = enc.GetString(bytes);
                        lines = s.Split(new string[] { "\r\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                     }

                     #endregion

                     myktv = ParseFromLines(lines, file);

                     if (_twDebugLog != null && myktv != null)
                     {
                        _twDebugLog.WriteLine(string.Format("SongName: {0}; SingerName: {1}, Type: {2}, Path: {3}{4}",
                           myktv.SongName,
                           myktv.SingerNames == null || myktv.SingerNames.Count == 0 ? "" : myktv.SingerNames[0],
                           myktv.Type,
                           myktv.FileName,
                           File.Exists(myktv.FileName) ? "[exist]" : "[NOT exist]"));
                        _twDebugLog.WriteLine("==================================");
                     }

                     if (myktv == null || string.IsNullOrEmpty(myktv.SongName))
                     {
                        try
                        {
                           Encoding enc = System.Text.Encoding.GetEncoding("BIG5");
                           string s = enc.GetString(bytes);
                           lines = s.Split(new string[] { "\r\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                        }
                        catch
                        {
                           Encoding enc = System.Text.Encoding.Unicode;
                           string s = enc.GetString(bytes);
                           lines = s.Split(new string[] { "\r\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                        }

                        myktv = ParseFromLines(lines, file);

                        if (_twDebugLog != null && myktv != null)
                        {
                           _twDebugLog.WriteLine("===============BIG5================");
                           _twDebugLog.WriteLine(string.Format("SongName: {0}; SingerName: {1}, Type: {2}, Path: {3}{4}",
                              myktv.SongName,
                              myktv.SingerNames == null || myktv.SingerNames.Count == 0 ? "" : myktv.SingerNames[0],
                              myktv.Type,
                              myktv.FileName,
                              File.Exists(myktv.FileName) ? "[exist]" : "[NOT exist]"));
                           _twDebugLog.WriteLine("==================================");
                        }
                     }

                     if (string.IsNullOrEmpty(myktv.FileName))
                        continue;

                     mediaFile = Path.Combine(Path.GetDirectoryName(file), myktv.FileName).ToUpperInvariant();
                     if (!_kscRecords.ContainsKey(mediaFile))
                        _kscRecords.Add(mediaFile, file.ToUpperInvariant());

                     if (!_mediaFileRecords.ContainsKey(mediaFile))
                        _mediaFileRecords.Add(mediaFile, myktv);

                     if (myktv != null)
                     {
                        _myKTVs[file.ToLowerInvariant()].Path = mediaFile;
                        _myKTVs[file.ToLowerInvariant()].Channel = myktv.Channel;
                     }

                     //too slow, do a distinct at end
                     //if (!ktvFiles.Contains(mediaFile))
                     ktvFiles.Add(mediaFile);

                     if (myktv.Channel != 0 && myktv.Channel != 1 && myktv.Channel != 2 && myktv.Channel != 3 && myktv.Channel != 12 && myktv.Channel != 21)
                     {
                        Debug.WriteLine(myktv.FileName + "\t" + myktv.Channel.ToString());
                        if (_twDebugLog != null)
                           _twDebugLog.WriteLine(myktv.FileName + "\t" + myktv.Channel.ToString());
                     }
                     //_twDebugLog.WriteLine("Finished processing ksc: {0} mediafile: {1} singer: {2}", file, mediaFile,
                     //   myktv.SingerNames != null && myktv.SingerNames.Count > 0 ? myktv.SingerNames[0] : string.Empty);

                     cache.MyKTVs.Add(file, new KeyValuePair<MyKTV, DateTime>(myktv, lastModified));
                  }
                  catch (Exception ex)
                  {
                     if (_twDebugLog != null)
                        _twDebugLog.WriteLine(ex.Message + ex.StackTrace);
                     Debug.WriteLine(ex.Message + ex.StackTrace);
                  }

                  counter++;
                  if (counter % 100 == 0)
                  {
                     OnNewMessage(new MessageEventArgs(string.Format("已处理 {0} / {1} KSC文件", counter, totalKSCCount)));
                  }
                  #endregion
               }

               if (cacheChanged)
                  SaveCachedKSCData(cache);
               #endregion
            }
            else
            {
               #region new version
               sqlCmd = @"SELECT " +
                             "strSongName," +
                             "strSongPinYin," +
                             "bytSongType," +
                             "bytLanguage," +
                             "strMediaFilePath," +
                             "strSingerName," +
                             "bytChannel," +
                             "lngVolumeCompensate," +
                             "strTopic" +
                             " FROM Song";

               cmd = new OleDbCommand(sqlCmd);
               cmd.Connection = connection;

               reader = cmd.ExecuteReader();

               _myKTVs = new Dictionary<string, MyKTV>();
               while (reader.Read())
               {
                  try
                  {
                     MyKTV myKTV = new MyKTV()
                     {
                        SongName = reader.GetString(0),
                        Acronym = reader.GetString(1),
                        Type = Convert.ToInt32(reader.GetByte(2)),
                        //Language = reader.GetInt32(3),
                        Path = reader.GetString(4),
                        //SingerNames
                        //Channel = Convert.ToInt32(reader.GetString(6)),
                        VolumeCompensate = reader.GetInt32(7),
                        
                     };
                     string topicString = reader.GetString(8);
                     myKTV.Topic = GetTopic(topicString);
//Topic
//1 0000 0000 0010 0 fj
//0 1000 0000 0000 0 舞曲
//0 0001 0000 0000 0 儿歌
//1 0000 0000 0010 0 快歌串烧
//主题(0=流行,1=摇滚,2=戏曲,3=民歌,4=儿歌,5=生日歌,6=革命歌,7=怀旧歌,8=迪斯科,9=情歌对唱,10=影视插曲,11=快歌串烧)，
//电影类型（喜剧片＝0，枪战片＝1，恐怖片＝2，科幻片＝3，爱情片＝4，革命片＝5，动画片＝6，相声小品＝7，戏曲片＝8，其他＝9）

                     if (string.IsNullOrEmpty(myKTV.Path))
                        continue;

                     if (myKTV.Type == 0 && myKTV.Topic != 0)
                     {
                        myKTV.Type = myKTV.Topic;
                     }

                     int channel;
                     if (int.TryParse(reader.GetString(6), out channel))
                        myKTV.Channel = channel;

                     int langID = Convert.ToInt32(reader.GetByte(3));
                     if (_languageMap.ContainsKey(langID))
                        myKTV.Language = _languageMap[langID];
                     else
                        myKTV.Language = "zh-CN";

                     string names = reader.GetString(5);
                     string[] singers = names.Split(new char[] { '_', '+', '/' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     if (singers.Length == 0 && names.HasChineseChar())
                        singers = names.Split(new string[] { "vs", "VS" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     myKTV.SingerNames = (from s in singers select s.Trim()).ToList();

                     _myKTVs[myKTV.Path.ToLowerInvariant()] = myKTV;
                  }
                  catch (Exception ex)
                  {
                     if (_twDebugLog != null)
                        _twDebugLog.WriteLine("error: {0}\n{1}", ex.Message, ex.StackTrace);
                  }
               }

               reader.Close();
               #endregion
            }

            #region singer
            sqlCmd = @"SELECT " +
                     "strSingerName," +
                     "strSingerPinYin," +
                     "bytSex " +
                     " FROM Singer";

            cmd = new OleDbCommand(sqlCmd);
            cmd.Connection = connection;

            reader = cmd.ExecuteReader();

            _mySingers = new Dictionary<string, MySinger>();
            while (reader.Read())
            {
               try
               {
                  MySinger mySinger = new MySinger()
                  {
                     Name = reader.GetString(0),
                     Acronym = reader.GetString(1),
                     Type = reader.GetByte(2)
                  };

                  _mySingers[mySinger.Name] = mySinger;
               }
               catch (Exception ex)
               { }
            }

            reader.Close();
            connection.Close();
            #endregion

            if (isOldVersion)
            {
               #region read ksc file

               #endregion
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
         }
         finally
         {
            if (connection != null)
            {
               try { connection.Close(); }
               catch { }
            }
         }
      }

      /// <summary>
      /// Get the index of 1 in topicString[1:]
      /// </summary>
      /// <param name="topicString"></param>
      /// <returns></returns>
      int GetTopic(string topicString)
      {         
         int topic = topicString.IndexOf('1');
         return  Math.Max(0, topic);
      }
   }
}