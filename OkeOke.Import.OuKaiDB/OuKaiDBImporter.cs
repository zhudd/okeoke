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
   public class OuKaiDBImporter : ImporterBase
   {
      public override string Name { get { return "欧凯数据库(从dat文件导入)"; } }

      public override bool FolderReprocessRequired { get { return true; } }

      //indexed by type
      Dictionary<string, Guid> _ktvTypeIDs = new Dictionary<string, Guid>(StringComparer.InvariantCultureIgnoreCase);

      //indexed by type
      Dictionary<int, Guid> _ktvTypeOuKaiIDs = new Dictionary<int, Guid>();
      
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

      Dictionary<int, string> _ktvTypeMap = new Dictionary<int, string>();
      Dictionary<int, string> _languageMap = new Dictionary<int, string>();
      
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

               AddKTVTypes();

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

               _sourceFileParsed = true;

#if DEBUG
               //_twDebugLog = new StreamWriter(Path.Combine(PluginFolder, "debugLog.txt"), true);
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
         Stopwatch watch = new Stopwatch();
         watch.Start();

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
                              Acronym = mySinger.Acronym,
                              //!string.IsNullOrEmpty(mySinger.Acronym) ? mySinger.Acronym : OkeOke.SDK.chs2py.ConvertToAcr(mySinger.Name).ToUpperInvariant(),
                              //Type = mySinger.Type,
                              Version = -1,
                           };
                           switch (mySinger.Type)
                           {
                              case 0:
                              case 2:
                              case 4:
                                 singer.Type = 1;
                                 break;
                              case 1:
                              case 3:
                              case 5:
                                 singer.Type = 2;
                                 break;
                              case 6:
                                 singer.Type = 3;
                                 break;
                           }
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

            ktv.SongName = myktv.Name;
            ktv.SongAcronym = myktv.Acronym;

            switch (myktv.Language)
            {
               case 0:
                  ktv.Language = "zh-CN";
                  break;
               case 1:
                  ktv.Language = "zh-HK";
                  break;
               case 2:
                  ktv.Language = "zh-TW";
                  break;
               case 3:
                  ktv.Language = "en";
                  break;
               default:
                  ktv.Language = "en";
                  break;
            }
            
            Guid typeID;
            if (!_ktvTypeOuKaiIDs.TryGetValue(myktv.Type, out typeID))
            {
               //default to pop
               _ktvTypeOuKaiIDs.TryGetValue(0, out typeID);
            }
            ktv.Type = typeID;

            if (myktv.WaveCount == 0)
            {
               switch (myktv.WaveType)
               {
                  //原唱音轨位置	
                  //0	第一音轨/左声道
                  //1	第二音轨/右声道
                  ////changed -- this is different from above definition, as okeoke has a different logic to 
                  ////map from channel to track
                  case 0:
                     ktv.AidOrg = (int)AudioChannel.Left;
                     ktv.AidAcc = (int)AudioChannel.Right;
                     break;
                  case 1:
                     ktv.AidOrg = (int)AudioChannel.Right;
                     ktv.AidAcc = (int)AudioChannel.Left;
                     break;
                  default:
                     ktv.AidOrg = 0;
                     ktv.AidAcc = 0;
                     break;
               }
            }
            else
            {
               ktv.AidOrg = 0;
               ktv.AidAcc = 0;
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
            watch.Stop();
            Debug.WriteLine(string.Format("AddFile: {0}ms", watch.ElapsedMilliseconds));
            return true;

         }
         catch
         {
            throw;
         }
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
            _ktvTypeIDs[type.Name.ToSimplifiedChinese()] = type.ID;
         }

         for (int i = 0; i < types.Length; i++)
         {
            _ktvTypeOuKaiIDs.Add(i, _ktvTypeIDs[types[i]]);
         }
         _ktvTypeOuKaiIDs[1] = _ktvTypeIDs[types[0]];
         _ktvTypeOuKaiIDs[2] = _ktvTypeIDs[types[1]];
         _ktvTypeOuKaiIDs[4] = _ktvTypeIDs[types[2]];
         _ktvTypeOuKaiIDs[8] = _ktvTypeIDs[types[3]];
         _ktvTypeOuKaiIDs[81] = _ktvTypeIDs[types[4]];
      }
       
      public override List<string> ReprocessFolder(List<Folder> folders)
      {
         List<string> returnValue = new List<string>();

         OpenFileDialog dlg = new OpenFileDialog();
         dlg.Title = "选择欧凯数据库文件";
         dlg.DefaultExt = ".dat";
         dlg.Filter = "欧凯数据库文件 (okay.dat, okplay.dat)|*.dat|All files (*.*)|*.*";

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

      class MySinger
      {
         public string Name { get; set; }

         //类型
         //0   male (大陆）
         //1   female (大陆）
         //2   male (港台）
         //3   female (港台）
         //4   male  (欧美）
         //5   female （欧美）
         //6   group
         public int Type { get; set; }

         public string Acronym { get; set; }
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

      public override void StartBatchImport()
      {
         _newSingers.Clear();
      }

      void ParseDB()
      {
         OleDbConnection connection = null;
         try
         {
            string connString;
            string password = "l349lj9433kh328j";
            connString = string.Format("Provider=Microsoft.Jet.OLEDB.4.0;Data Source='{0}';Jet OLEDB:Database Password={1};", _dbFileName.Replace("'", "''"), password);

            try
            {
               connection = new OleDbConnection(connString);
               connection.Open();
            }
            catch (Exception ex1)
            {
               if (_twDebugLog != null)
               {
                  _twDebugLog.WriteLine(string.Format("{0}\n{1}", ex1.Message, ex1.StackTrace));
               }
            }

            if (connection == null)
            {
               //ask for password
               MessageBox.Show("打开数据库失败！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            OnNewMessage(new MessageEventArgs(string.Format("读取欧凯数据库...")));

            string sqlCmd;
            OleDbCommand cmd;
            OleDbDataReader reader;

            #region read database - ktv
            sqlCmd = @"SELECT " +
                          "Name," +    //0
                          "Singer," +
                          "Type," +
                          "Lang," +
                          "HC," +      //4
                          "PY," +      //5
                          "WavCount," +
                          "WAVTYPE," +
                          "WAVValue," +
                          "WAVSpeed," +   //9
                          "FileName" +    //10
                          " FROM Song";

            cmd = new OleDbCommand(sqlCmd);
            cmd.Connection = connection;

            bool skipWavCount = false;

            try
            {
               reader = cmd.ExecuteReader();
            }
            catch 
            {
               skipWavCount = true;

               sqlCmd = @"SELECT " +
                          "Name," +    //0
                          "Singer," +
                          "Type," +
                          "Lang," +
                          "HC," +      //4
                          "PY," +      //5
                          //"WavCount," +
                          "WAVTYPE," +
                          "WAVValue," +
                          "WAVSpeed," +   //8
                          "FileName" +    //9
                          " FROM Song";

               cmd = new OleDbCommand(sqlCmd);
               cmd.Connection = connection;
               reader = cmd.ExecuteReader();
            }

            _myKTVs = new Dictionary<string, MyKTV>();
            while (reader.Read())
            {
               try
               {
                  MyKTV myKTV;

                  if (!skipWavCount)
                  {
                     myKTV = new MyKTV()
                     {
                        Name = reader.GetString(0),
                        //SingerNames
                        Type = reader.GetInt32(2),
                        Language = reader.GetInt32(3),
                        //Acronym = reader.GetString(5),
                        WaveCount = reader.GetInt32(6),
                        WaveType = reader.GetInt32(7),
                        //WaveValue = reader.GetInt32(8),
                        //WaveSpeed = reader.GetInt32(9),
                        FileName = reader.GetString(10),
                     };
                  }
                  else
                  {
                     myKTV = new MyKTV()
                     {
                        Name = reader.GetString(0),
                        //SingerNames
                        Type = reader.GetInt32(2),
                        Language = reader.GetInt32(3),
                        //Acronym = reader.GetString(5),
                        WaveCount = 0,
                        WaveType = reader.GetInt32(6),
                        //WaveValue = reader.GetInt32(7),
                        //WaveSpeed = reader.GetInt32(8),
                        FileName = reader.GetString(9),
                     };
                  }

                  if (string.IsNullOrEmpty(myKTV.FileName))
                     continue;

                  try { myKTV.Acronym = reader.GetString(5); }
                  catch { }

                  string names = null;
                  try { names = reader.GetString(1); }
                  catch { }

                  if (!string.IsNullOrEmpty(names))
                  {
                     string[] singers = names.Split(new char[] { '_', '+', '/', '&' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     if (singers.Length == 0 && names.HasChineseChar())
                        singers = names.Split(new string[] { "vs", "VS" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

                     myKTV.SingerNames = (from s in singers select s.Trim()).ToList();
                  }
                  else
                  {
                     myKTV.SingerNames = new List<string>();
                  }

                  _myKTVs[myKTV.FileName.ToLowerInvariant()] = myKTV;
               }
               catch (Exception ex)
               {
                  if (_twDebugLog != null)
                     _twDebugLog.WriteLine("error: {0}\n{1}", ex.Message, ex.StackTrace);
               }
            }

            reader.Close();
            #endregion

            #region read database singer
            sqlCmd = @"SELECT " +
                     "Name," +
                     "PY," +
                     "Type " +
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
                     //Acronym = reader.GetString(1),
                     Type = reader.GetInt32(2)
                  };

                  try { mySinger.Acronym = reader.GetString(1); }
                  catch { }

                  _mySingers[mySinger.Name] = mySinger;
               }
               catch (Exception ex)
               { }
            }

            reader.Close();
            connection.Close();
            #endregion

         }
         catch (Exception ex)
         {
            if (_twDebugLog != null)
            {
               _twDebugLog.WriteLine(string.Format("{0}\n{1}", ex.Message, ex.StackTrace));
            }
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
   }
}