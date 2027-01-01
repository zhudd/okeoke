using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
using System.IO;
using System.Data;
using System.Data.SqlServerCe;
using System.Reflection;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Windows.Threading;
using System.Data.Linq.SqlClient;

namespace OkeOke.Common
{
    public enum TagType { Any = 0, KTV = 1, Singer = 2, MediaClip = 3, MyPerformance = 4 }

    public class OkeDBHelper
    {
        public static HashSet<int> SingerWithNumberName = new HashSet<int>(new int[] {5566, 1983 });

        public static Guid UnknowSingerID = new Guid("{1E72138E-9C9C-488f-AAB4-DCAC3F5DACA8}");

        public static event EventHandler SingerTypesNameChanged;

        //1: KTV tag, 2. Singer, 3: Media Clip 4: My performance
        
        /// <summary>
        /// constant string for my fav ktv tag for each user
        /// </summary>
        public const string N_MyFavorite = "$My Favorite";

        /// <summary>
        /// Dictionary of Tag type <display name, int saved in db>
        /// </summary>
        public static Dictionary<string, int> TagTypes = new Dictionary<string, int>();

        /// <summary>
        /// Dictionary of singer type <display name, int saved in db>
        /// </summary>
        public static Dictionary<string, int> SingerTypesWithAll = new Dictionary<string, int>();

        /// <summary>
        /// Dictionary of singer type <display name, int saved in db>
        /// </summary>
        public static Dictionary<string, Byte> SingerTypes = new Dictionary<string, Byte>();

        /// <summary>
        /// Dictionary of audio channel map <int saved in db, display name>, e.g., 1, Track 1
        /// </summary>
        public static Dictionary<int, string> AudioChannelMap = new Dictionary<int, string>();

        /// <summary>
        /// Dictionary of audio channel map <int saved in db, display name>, e.g., 1, Track 1
        /// </summary>
        public static Dictionary<int, string> AudioChannelMapNoVocalRemoval = new Dictionary<int, string>();

        /// <summary>
        /// key value pair of singer type of "all", string updated after culture change
        /// </summary>
        public static KeyValuePair<string, int> AllSingerType = new KeyValuePair<string, int>();

        /// <summary>
        /// key: culture key, e.g., zh-cn, value: localized language name, e.g. Chinese or guo yu in simplified chinese 
        /// </summary>
        public static Dictionary<string, string> KTVLanguageMap = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);

        /// <summary>
        /// key: culture key, e.g., zh-cn, value: native name + english name 
        /// </summary>
        public static Dictionary<string, string> KnownCultures = new Dictionary<string, string>();

        public static KTVType AllKTVType = new KTVType();
        public static LanguageNameMapping AllLanguage = new LanguageNameMapping();
        public static Tag AllTag = new Tag();

        public static OkeDBAccessor CreateNewDatabase(string dbName)
        {
           return CreateNewDatabase(dbName, true);
        }

        public static OkeDBAccessor CreateNewDatabase(string dbName, bool addDefaultData)
        {
           OkeDBAccessor accessor = null;
           AppDomain.CurrentDomain.SetData("DataDirectory", Path.GetDirectoryName(dbName));
           string connectionStr = string.Format(@"Data Source=|DataDirectory|\{0}; LCID=1033; Encrypt = false;", Path.GetFileName(dbName));//.Replace("'", "''"));

           if (File.Exists(dbName))
           {
              try { File.Delete(dbName); }
              catch { }
           }

           if (!File.Exists(dbName))
           {
              string folder = Path.GetDirectoryName(dbName);
              if (!Directory.Exists(folder))
                 Directory.CreateDirectory(folder);

              try
              {
                 //create db by
                 //How to: Dynamically Create a Database (LINQ to SQL)
                 //http://msdn.microsoft.com/en-us/library/bb399420.aspx
                 OkeDB db = new OkeDB(connectionStr);
                 db.DeferredLoadingEnabled = false;
                 db.CreateDatabase();
                 db.Connection.Close();
                 db.Dispose();
              }
              catch (SqlCeException ex1)
              {
                 if (ex1.NativeError == 25114)
                 {
                    if (!File.Exists(dbName))
                    {
                       //http://social.msdn.microsoft.com/Forums/en/adonetefx/thread/808df2cc-1177-47d9-b333-304701520cc8
                       connectionStr = string.Format(@"Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
                       OkeDB db = new OkeDB(connectionStr);
                       db.DeferredLoadingEnabled = false;
                       db.CreateDatabase();
                       db.Connection.Close();
                       db.Dispose();
                    }
                 }
                 else
                    throw ex1;
              }

              //Create a new DB
              //SqlCeEngine engine = new SqlCeEngine();
              //engine.LocalConnectionString = connectionStr;
              //engine.CreateDatabase();
              //CreateTables(accessor.Database);
              //engine.Dispose();

              accessor = new OkeDBAccessor(ConnectOKDB(connectionStr));
              //accessor = new OkeDBAccessor(connectionStr);

              if (addDefaultData)
                 AddDefaultData(accessor.Database);
           }
           else
           {
              accessor = new OkeDBAccessor(ConnectOKDB(connectionStr));
           }

           if (accessor == null)
              throw (new Exception("DB not connected"));

           if (addDefaultData)
              OkeDBHelper.CreatePredefinedData(accessor.Database);

           return accessor;

        }

        private static SqlCeConnection ConnectOKDB(string connectionStr)
        {
            SqlCeConnection conn = new SqlCeConnection(connectionStr);

            if (conn.State != ConnectionState.Open)
            {
                conn.Open();
            }

            return conn;
        }

        /// <summary>
        /// create tables in an empty OKOK database
        /// </summary>
        private static void CreateTables(OkeDB okedb)
        {            
            Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

            #region Stored data for media info and user
            ///KTV Type: the list is obsoleted
            /// 0: pop
            /// 1: 各类舞曲
            /// 2: 民族歌曲
            /// 3: 情歌对唱
            /// 4: 革命老歌
            /// 5: 韩语歌曲
            /// 6: 戏曲片段
            /// 7: 日语歌曲
            /// 8: English
            /// 9: 台语歌曲
            /// 10: 新歌推荐
            /// 11: 精彩片段
            /// 12: 电影欣赏
            sqlCmds.Add("KTVType",
                "create table KTVType ("
              + "ID uniqueidentifier PRIMARY KEY, "     //type ID, a Guid 93367B8A-4C9E-441d-93EC-EB5D9A2081F5
              + "Name nvarchar (32) not null )");        //name of the type 

            //0004,杜德伟,1,1,DDW
            sqlCmds.Add("Singer",
                "create table Singer ("
              + "ID uniqueidentifier PRIMARY KEY, "
              + "Name nvarchar (50) not null, "
              + "Alias nvarchar (50), "        //e.g., translated name
              + "Type tinyint, "
              + "Acronym nvarchar (50) not null, "
              + "Note nvarchar (500), "
              + "Modified bit, "
              + "Version int "                 //version of the record, start with 0
              + " )");

            sqlCmds.Add("Singer_index_Name",
               "CREATE INDEX IDX_Singer_NAME on Singer(Name)");

            sqlCmds.Add("Singer_index_NAMEAcornym",
                "CREATE INDEX IDX_Singer_NAMEAcornym on Singer(Acronym)");

            ///Singer Type
            /// 1: 男歌手 Male
            /// 2: 女歌手 Female
            /// 3: 组合 Band
            /// 4: 其他 (unknown type) other

            sqlCmds.Add("KTV",
                "create table KTV ("
              + "sID int IDENTITY(0,1) PRIMARY KEY, " //used as identity key for actual ID be editable
              + "ID uniqueidentifier, "             //local ID (pseudo MD5) of the song
              + "GUID uniqueidentifier, "          //global ID (MD5) of the song
              + "SongName nvarchar (128) not null, "
              + "SongAcronym nvarchar (128), "
              + "SingerID uniqueidentifier references Singer(ID), "
                //+ "SingerName nvarchar (128), "   //singer names seperated by semi-column
                //+ "SingerAcronym nvarchar (128), "
              + "Type uniqueidentifier references KTVType(ID), "  //user defined song type (in user's own language), list of types stored in table KTVType, dm5 of the type name
              + "Language nvarchar (32), "      //language code based on CultureInfo or user defined (in user's own language)
                //+ "WordCount int, "
              + "Codec nvarchar (10), "
              + "Length real, "                 //length in seconds
              + "Width int, "
              + "Height int, "
              + "AudioTrackNum int, "           //number of sound tracks
              + "AidOrg int, "                  //id of sound tracks for original singing
              + "AidAcc int, "                  //id of accompany sound track
              + "VolumeAdjust real, "           //increase or decrease the volume when the media start MPlayer: volume[=v[:sc]]
              + "AudioDelay real, "             //seconds that audio should be delayed MPlayer: -delay <sec>             
              + "Path nvarchar (500), "         //locatoin of media file
              + "Note nvarchar (500), "
              + "Modified bit, "
              + "Rating tinyint, "              //rating, 0-10
              + "Version int, "                  //version of the record, start with 0
              + "HitCount int, "                 //total picked count
              + "DateCreated datetime,"              //date created
              + "DateLastHit datetime,"              //date last hit
              + "FPS real, "                    //fps
              + "AudioTracks nvarchar (50) "    //sound tracks, e.g "0,1,2"
              + " )");

            sqlCmds.Add("KTV_index_SongName",
                "CREATE INDEX IDX_KTV_SongName on KTV(SongName)");

            sqlCmds.Add("KTV_index__SongAcronym",
                "CREATE INDEX IDX_KTV_SongAcronym on KTV(SongAcronym)");

            sqlCmds.Add("KTV_index_ID",
                 "CREATE INDEX IDX_KTV_ID on KTV(ID)");

            sqlCmds.Add("KTVHitCountIndex",
                "Create index IDX_HitCount on KTV (HitCount)");

            sqlCmds.Add("KTVDateCreatedIndex",
                "Create index IDX_DateCreated on KTV (DateCreated)");

            sqlCmds.Add("KTVLanguageIndex",
                "Create index IDX_KTVLanguage on KTV (Language)");

            sqlCmds.Add("KTVTypeIndex",
                "Create index IDX_KTVType on KTV (Type)");

            sqlCmds.Add("Oker",
                "create table Oker ("
              + "ID uniqueidentifier PRIMARY KEY, "   //user ID, a Guid 93367B8A-4C9E-441d-93EC-EB5D9A2081F5
              + "Name nvarchar (100) not null, "//name of the user 
              + "Email nvarchar (100), "        //email of the user 
              + "Image nvarchar (100000), "     //Image of this user, max size 100k
              + "Active bit default 1 not null, "                  //if this user is still active (show in user list)
              + "Deleted bit default 0 not null, "                 //if this user has been deleted (clean DB pending after delete user)
              + "Disabled bit default 0 not null, "                //if this user has been disabled (clean DB is not needed)
              + "Note nvarchar (500), "         //comment about the user
              + "IsOnline bit default 0 not null, "                //if this account is online
              + "DateCreated datetime not null, "                //when this account is created
              + "Token uniqueidentifier, "      //token used for online access
              + "Salt nvarchar (4), "           //salt for password hash 6 bytes
              + "PasswordHash nvarchar (34) "   //password hash (SHA-256 64byte)
              + " )");

            sqlCmds.Add("MyPerformance",
                "create table MyPerformance ("
              + "ID uniqueidentifier PRIMARY KEY, "    //ID of KTV's audio file that recorded by user
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "KTVID uniqueidentifier not null, "       //ID of song's video file
              + "Length real, "                         //length in seconds
              + "Path nvarchar (500)  not null, "       //path of recorded file
              + "DateRecorded datetime not null, "      //when the song is recorded
              + "Uploaded bit default 0 not null, "     //if the song is uploaded to web
              + "Url nvarchar (100), "                  //link to the song on web
              + "Rating tinyint, "                      //rating, 0-10
              + "Note nvarchar (500), "
              + "HitCount int, "                 //total picked count
              + "DateLastHit datetime"              //date last hit
              + "VideoPath nvarchar (200)  not null, "       //path of recorded video file
              + " )");


            sqlCmds.Add("MediaClip",
                "create table MediaClip ("
              + "sID int IDENTITY(0,1) PRIMARY KEY, " //used as identity key for actual ID be editable
              + "ID uniqueidentifier , "   //local ID (pseudo MD5) of the media file
              + "GUID uniqueidentifier, "          //global ID (MD5) of the media file
              + "Name nvarchar (100) not null, "
              + "Alias nvarchar (100), "        //e.g., translated name
              + "DateRecorded datetime, "      //when the file is created
              + "Acronym nvarchar (100), "
              + "Type uniqueidentifier, "       //user defined MediaClip type (in user's own language)
              + "Language nvarchar (20), "      //language code based on CultureInfo or user defined (in user's own language)
              + "Codec nvarchar (10), "
              + "Length real, "                 //length in seconds
              + "Width int, "
              + "Height int, "
              + "VolumeAdjust real, "           //increase or decrease the volume when the media start MPlayer: volume[=v[:sc]]
              + "AudioDelay real, "             //seconds that audio should be delayed MPlayer: -delay <sec>
              + "Path nvarchar (500), "
              + "Note nvarchar (500), "
              + "Modified bit, "
              + "Rating tinyint, "              //rating, 0-10
              + "Version int, "
              + "HitCount int, "                //total picked count
              + "DateLastHit datetime, "        //date last hit
              + "AudioTracks nvarchar (50) "    //sound tracks, e.g "0,1,2"
              + " )"); 
            #endregion

            #region cookie, pick, favorite
            sqlCmds.Add("OkerCookie",
                   "create table OkerCookie ("
                  + "ID int IDENTITY(0,1) PRIMARY KEY, "
                  + "OkerID uniqueidentifier references Oker(ID), "       //user ID
                  + "Cookie nvarchar (512) not null, "
                  + "LastLogin datetime "
                  + " )");

            sqlCmds.Add("KTVPick",
                "create table KTVPick ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "KTVID uniqueidentifier not null, "     //ID of song, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "PickedCount int not null, "            //the number of times the KTV is picked by this user
              + "LastPickedDateTime datetime not null " //last time this song is picked
              + " )");

            //obsoleted, use Tag for favorite
            //sqlCmds.Add("MyFavorite",
            //    "create table MyFavorite ("
            //  + "ID int IDENTITY(0,1) PRIMARY KEY, "     //record ID
            //  + "OkerID uniqueidentifier references Oker(ID), "       //user ID
            //  + "KTVID uniqueidentifier not null "        //ID of song 
            //  + " )"); 
            #endregion

            #region tagging and rating
            sqlCmds.Add("Tag",
                   "create table Tag ("
                 + "ID uniqueidentifier PRIMARY KEY, "    //Tag ID
                 + "OkerID uniqueidentifier references Oker(ID), "       //user ID
                 + "Name nvarchar (512) not null, " //name of the tag
                 + "Type int not null, "            //type of the tag: 1: KTV tag, 2. Singer, 3: Media Clip 4: My performance
                 + "Culture nvarchar (40) not null" //culture of the name characters, default is "en"
                 + " )");

            sqlCmds.Add("KTVTag",
                "create table KTVTag ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "KTVID uniqueidentifier not null, "     //ID of song, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "TagID uniqueidentifier not null references Tag(ID)"            //tag of the KTV marked by this user
              + " )");

            sqlCmds.Add("KTVRating",
                "create table KTVRating ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "KTVID uniqueidentifier not null, "     //ID of KTV, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "Rating tinyint not null "              //rating, 0-10
              + " )");

            sqlCmds.Add("SingerTag",
                "create table SingerTag ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "SingerID uniqueidentifier not null references Singer(ID), "     //ID of singer
              + "TagID uniqueidentifier not null references Tag(ID)"            //tag of the KTV marked by this user
              + " )");

            sqlCmds.Add("SingerRating",
                "create table SingerRating ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "SingerID uniqueidentifier references Singer(ID), "  //ID of Singer
              + "Rating tinyint not null "              //rating, 0-10
              + " )");

            sqlCmds.Add("MediaClipTag",
                "create table MediaClipTag ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "MediaClipID uniqueidentifier not null, "     //ID of media clip
              + "TagID uniqueidentifier not null references Tag(ID)"            //tag of the media marked by this user
              + " )");

            sqlCmds.Add("MediaClipRating",
                "create table MediaClipRating ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "MediaClipID uniqueidentifier not null, "     //ID of song, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "Rating tinyint not null "              //rating, 0-10
              + " )");

            sqlCmds.Add("MyPerformanceTag",
                "create table MyPerformanceTag ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "MyPerformanceID uniqueidentifier not null references MyPerformance(ID), "     //ID of song, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "TagID uniqueidentifier not null references Tag(ID)"            //tag of the myperformance marked by this user
              + " )");

            sqlCmds.Add("MyPerformanceRating",
                "create table MyPerformanceRating ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "MyPerformanceID uniqueidentifier not null, "     //ID of song, not use foreign key b/c KTVID is not unique (in case of a song with multiple singers)
              + "Rating tinyint not null "              //rating, 0-10
              + " )");
            #endregion

            #region localization
            //name mapping between cultures, 
            //e.g. Target=en-US Source=zh-CHS, TranslatedName=Mandarin
            //e.g. Target=zh-CHS Source=en-US, TranslatedName=英语
            //or   Target=en-US Source=en-US, TranslatedName=English
            //Table of Language Culture Names, Codes, and ISO Values Method 
            //http://msdn.microsoft.com/en-us/library/ms866170.aspx
            sqlCmds.Add("LanguageNameMapping",
                "create table LanguageNameMapping ("
              + "ID uniqueidentifier PRIMARY KEY, "     //record ID
              + "Target nvarchar (40) not null, "       //culture to be translated to
              + "Source nvarchar (40) not null, "       //name of the culture to be translated
              + "TranslatedName nvarchar (40) not null" //language name in target culture
              + " )");

            //dictionary for cultures, 
            //e.g. Target=en-US Source=zh-CHS, TranslatedName=Mandarin
            //e.g. Target=zh-CHS Source=en-US, TranslatedName=英语
            //or   Target=en-US Source=en-US, TranslatedName=English
            //Table of Language Culture Names, Codes, and ISO Values Method 
            //http://msdn.microsoft.com/en-us/library/ms866170.aspx
            sqlCmds.Add("WordDictionary",
                "create table WordDictionary ("
              + "ID uniqueidentifier PRIMARY KEY, "     //record ID
              + "Target nvarchar (40) not null, "       //culture to be translated to
              + "Source nvarchar (40) not null, "       //name of the culture to be translated
              + "OriginalWord nvarchar (40) not null, " //word in the original culture
              + "TranslatedWord nvarchar (40) not null "//word in target culture
              + " )"); 
            #endregion

            #region search history
            sqlCmds.Add("SearchHistory",
                 "create table SearchHistory ("
               + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
               + "OkerID uniqueidentifier references Oker(ID), "       //user ID
               + "Filter nvarchar (500) not null, "
               + "Type int, "
               + "Count int, "    
               + "DateLastSearch datetime "         
               + " )");

            #endregion

            foreach (KeyValuePair<string, string> pair in sqlCmds)
            {
                okedb.ExecuteCommand(pair.Value);
            }
        }

       /// <summary>
       /// add new columns in KTV table: HitCount, DateCreated, DateLastHit
       /// add new columns in MediaClip table: DateRecorded
       /// </summary>
       /// <param name="okedb"></param>
        public static void AddNewColumns(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("KTVHitCount",
               "ALTER TABLE KTV "
             + "ADD HitCount int ");      //total picked count

           sqlCmds.Add("KTVDateCreated",
               "ALTER TABLE KTV "
             + "Add DateCreated datetime ");   //date added to database

           sqlCmds.Add("KTVDateLastHit",
               "ALTER TABLE KTV "
             + "Add DateLastHit datetime ");   //last time kt's picked

           sqlCmds.Add("MyPerformanceHitCount",
               "ALTER TABLE MyPerformance "
             + "ADD HitCount int ");      //total picked count

           sqlCmds.Add("MyPerformanceDateLastHit",
               "ALTER TABLE MyPerformance "
             + "Add DateLastHit datetime ");   //last time kt's picked

           sqlCmds.Add("MediaClipHitCount",
               "ALTER TABLE MediaClip "
             + "ADD HitCount int ");      //total picked count

           sqlCmds.Add("MediaClipDateLastHit",
               "ALTER TABLE MediaClip "
             + "Add DateLastHit datetime ");   //last time kt's picked

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        public static void AddNewTableSearch(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("SearchHistory",
                "create table SearchHistory ("
              + "ID int IDENTITY(0,1) PRIMARY KEY, "    //record ID
              + "OkerID uniqueidentifier references Oker(ID), "       //user ID
              + "Filter nvarchar (500) not null, "
              + "Type int, "
              + "Count int, "
              + "DateLastSearch datetime "
              + " )");

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        public static void AddNewIndexes(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("KTVHitCountIndex",
               "Create index IDX_HitCount on KTV (HitCount)");

           sqlCmds.Add("KTVDateCreatedIndex",
               "Create index IDX_DateCreated on KTV (DateCreated)");

           sqlCmds.Add("KTVLanguageIndex",
               "Create index IDX_KTVLanguage on KTV (Language)");

           sqlCmds.Add("KTVTypeIndex",
               "Create index IDX_KTVType on KTV (Type)");

           sqlCmds.Add("KTVIDIndex_index_ID",
                 "CREATE INDEX IDX_KTV_ID on KTV (ID)");

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              try
              {
                 okedb.ExecuteCommand(pair.Value);
              }
              catch (System.Data.SqlServerCe.SqlCeException sqlceEx)
              {
                 if (sqlceEx != null && sqlceEx.HResult != -2147217868)
                 {
                    throw sqlceEx;
                 }
              }
           }
        }


        /// add new columns in KTV table: fps
        /// </summary>
        /// <param name="okedb"></param>
        public static void AddNewColumnFPS(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("FPS",
               "ALTER TABLE KTV "
             + "ADD FPS real ");      //fps

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        /// <summary>
        /// add new columns in MediaClip table: AudioTracks
        /// </summary>
        /// <param name="okedb"></param>
        public static void AddNewColumnMediaClipAudioTracks(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("AudioTracks",
               "ALTER TABLE MediaClip "
             + "ADD AudioTracks nvarchar (50) ");      //AudioTracks

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        /// <summary>
        /// add new columns in KTV table: AudioTracks
        /// </summary>
        /// <param name="okedb"></param>
        public static void AddNewColumnKTVAudioTracks(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("AudioTracks",
               "ALTER TABLE KTV "
             + "ADD AudioTracks nvarchar (50) ");      //AudioTracks

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        /// <summary>
        /// add new columns in MyPerformance table: VideoPath
        /// </summary>
        /// <param name="okedb"></param>
        public static void AddNewColumnMyPerformanceVideoPath(string dbName)
        {
           string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           sqlCmds.Add("MyPerformance",
               "ALTER TABLE MyPerformance "
             + "ADD VideoPath nvarchar (200) ");      //VideoPath

           foreach (KeyValuePair<string, string> pair in sqlCmds)
           {
              okedb.ExecuteCommand(pair.Value);
           }
        }

        public static void ModifyOnDeleteOption(string dbName)
        {
           //string connectionStr = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", dbName.Replace("'", "''"));
           //OkeDB okedb = new OkeDB(ConnectOKDB(connectionStr));

           //Dictionary<string, string> sqlCmds = new Dictionary<string, string>();

           //sqlCmds.Add("KTVPicks",
           //    "ALTER TABLE MediaClip "
           //  + "ALTER COLUMN CustId ...");

           //foreach (KeyValuePair<string, string> pair in sqlCmds)
           //{
           //   okedb.ExecuteCommand(pair.Value);
           //}
        }
       
        private static void AddDefaultData(OkeDB okedb)
        {
           bool dbChanged = false;

           if (okedb.Oker.FirstOrDefault(o => o.ID == Guid.Empty) == null)
           {
              Oker guest = new Oker()
              {
                 ID = Guid.Empty,
                 Name = "Guest",
                 Active = true,
                 DateCreated = DateTime.Now
              };
              okedb.Oker.InsertOnSubmit(guest);
              dbChanged = true;
           }

           if (okedb.Singer.FirstOrDefault(o => o.ID == UnknowSingerID) == null)
           {
              okedb.Singer.InsertOnSubmit(new Singer()
              {
                 Name = string.Empty,
                 Acronym = string.Empty,
                 ID = UnknowSingerID,
              });
              dbChanged = true;
           }

           if (dbChanged)
              okedb.SubmitChanges();

           //TODO: add language mapping
        }

        public const string N_Solo = "Solo";
        public const string N_Twosome = "Twosome";
        public const string N_Threesome = "Threesome";
        public const string N_MultipleSingers = "Multiple Singers";

        private static void CreatePredefinedData(OkeDB okedb)
        {
            okedb.Tag.InsertOnSubmit(
                new Tag() { ID = new Guid("{74505EAD-55B9-4435-BB46-D1E99DB01E7B}"), Name = N_Solo, Culture = "en", Type = 1 });

            okedb.Tag.InsertOnSubmit(
                new Tag() { ID = new Guid("{90BAC291-3962-4f1f-9F9A-20A9424316CE}"), Name = N_Twosome, Culture = "en", Type = 1 });

            okedb.Tag.InsertOnSubmit(
                new Tag() { ID = new Guid("{C630A469-51D3-4c10-87B5-05F037E9FDAD}"), Name = N_Threesome, Culture = "en", Type = 1 });

            okedb.Tag.InsertOnSubmit(
                new Tag() { ID = new Guid("{C86A42D2-63FC-4802-AA5D-1A54BA52CBC2}"), Name = N_MultipleSingers, Culture = "en", Type = 1 });

            //"en", "zh-CN", "zh-HK", "zh-TW"
            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{232741E2-1FEF-4622-B17E-8E29BCE73719}"), Source = "en-US", Target = "zh-Hans", TranslatedName = "英语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{132741E2-1FEF-4622-B17E-8E29BCE73719}"), Source = "en", Target = "zh-Hans", TranslatedName = "英语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{9745A69F-CB7F-45c2-B3C6-78AB976D855C}"), Source = "zh-CN", Target = "zh-Hans", TranslatedName = "国语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{8745A69F-CB7F-45c2-B3C6-78AB976D855C}"), Source = "zh-HK", Target = "zh-Hans", TranslatedName = "粤语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{D0A0EB77-FA60-4d66-9994-AC752CD83EE4}"), Source = "zh-TW", Target = "zh-Hans", TranslatedName = "台语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{337E0E52-D3D1-43e9-8AE1-87FEB7E404DD}"), Source = "zh-CN", Target = "en", TranslatedName = "Mandarine" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{24C46AC1-0552-4880-B1D1-5E1BB5E4E695}"), Source = "zh-HK", Target = "en", TranslatedName = "Cantonese" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{C0A43C1A-2377-49c5-8B3A-176C786438C6}"), Source = "zh-TW", Target = "en", TranslatedName = "Taiwanese" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                 new LanguageNameMapping() { ID = new Guid("{C8F60C10-6B19-41f2-90DC-97D9820CF500}"), Source = "en", Target = "en", TranslatedName = "English" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                  new LanguageNameMapping() { ID = new Guid("{4352585E-852B-4e4d-9E79-78CB15648C46}"), Source = "en-US", Target = "en", TranslatedName = "English" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                 new LanguageNameMapping() { ID = new Guid("{BDDF00F2-5AA1-4090-80F3-060E470A1632}"), Source = "en-US", Target = "zh-Hant", TranslatedName = "英语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{57849FE9-F973-4723-9E89-40421579E3EC}"), Source = "en", Target = "zh-Hant", TranslatedName = "英语" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{2EB77406-3627-4b27-B99D-EDC7BC3146B1}"), Source = "zh-CN", Target = "zh-Hant", TranslatedName = "國語" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{33E9A575-DD48-4e2a-87BB-D6428E785991}"), Source = "zh-HK", Target = "zh-Hant", TranslatedName = "粵語" });

            okedb.LanguageNameMapping.InsertOnSubmit(
                new LanguageNameMapping() { ID = new Guid("{A3C45F2E-83DB-423e-AB76-796E6568730E}"), Source = "zh-TW", Target = "zh-Hant", TranslatedName = "臺語" });

            okedb.SubmitChanges();
        }

        /// <summary>
        /// Get a deep clone of an entity.
        /// </summary>
        /// <param name="entity"></param>
        /// <returns>Returns a deep-copy clone of the object.</returns>
        public static object CloneEntity(object entity)
        {
            //TODO: maybe IL approach is faster
            //http://whizzodev.blogspot.com/2008/03/object-cloning-using-il-in-c.html

            object returnData = entity.GetType().GetConstructor(System.Type.EmptyTypes).Invoke(null);

            //Get the type.
            Type type = entity.GetType();

            //Now get all the member variables.
            PropertyInfo[] propInfos = type.GetProperties();

            foreach (PropertyInfo propInfo in propInfos)
            {
                if (propInfo.PropertyType.Name.StartsWith("EntitySet") || propInfo.PropertyType.FullName.StartsWith("OkeOke.Common.Data."))
                    continue;

                propInfo.SetValue(returnData, propInfo.GetValue(entity, null), null);
            }

            ////Deepclone members that extend THData.
            ////This will ensure we get everything we need.
            //foreach (FieldInfo fieldInfo in fieldInfoArray)
            //{
            //    fieldInfo.SetValue(returnData, fieldInfo.GetValue(entity));
            //}
            return returnData;
        }

        /// <summary>
        /// rebuild the AudioChannelMap with localized string and sound track number
        /// </summary>
        /// <param name="trackNumber">number of sound track</param>
        /// <param name="trackString"></param>
        /// <param name="leftChannelString"></param>
        /// <param name="rightChannelString"></param>
        public static void RebuildAudioChannelMap(int trackNumber, string trackString, string leftChannelString, string rightChannelString,
           string vocalRemovalString)
        {
            AudioChannelMap.Clear();
            AudioChannelMap.Add((int)AudioChannel.Left, leftChannelString);
            AudioChannelMap.Add((int)AudioChannel.Right, rightChannelString);
            AudioChannelMap.Add(-3, vocalRemovalString);

            for (int i = 0; i < trackNumber; i++)
            {
                AudioChannelMap.Add(i, string.Format("{0} {1}", trackString, i));
            }

            AudioChannelMapNoVocalRemoval.Clear();
            foreach (var pair in AudioChannelMap)
            {
               if (pair.Key != -3)
                  AudioChannelMapNoVocalRemoval.Add(pair.Key, pair.Value);
            }
        }

        public static void RebuildKTVLanguageMap(CultureInfo targetCulture, OkeDB database)
        {

           if (database == null || targetCulture == null)
              return;

           KTVLanguageMap.Clear();

           //change made to list all language
           //var languages = (from ktv in accessor.Database.KTV
           //                 select ktv.Language).Distinct();
           var languages = from map in database.LanguageNameMapping
                           where SqlMethods.Like(map.Target, targetCulture.Name)
                           select map.Source;
           bool enFound = false;
           bool enUSFound = false;
           foreach (string language in languages)
           {
              if (string.Equals(language, "en", StringComparison.InvariantCultureIgnoreCase))
              {
                 enFound = true;
              }
              else if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
              {
                 enUSFound = true;
              }
           }

           bool removeEN = (enFound && enUSFound );

           foreach (string language in languages)
           {
              if (removeEN &&
                 string.Equals(language, "en", StringComparison.InvariantCultureIgnoreCase))
              {
                 continue;
              }

              var t = from map in database.LanguageNameMapping
                      where SqlMethods.Like(map.Source, language) && SqlMethods.Like(map.Target, targetCulture.Name)
                      select map.TranslatedName;
              if (t.Count() == 1)
                 KTVLanguageMap.Add(language, t.First());
              else
              {
                 string nameInEnglish = language;
                 try
                 {
                    nameInEnglish = (new CultureInfo(language)).EnglishName;
                 }
                 catch { }
                 KTVLanguageMap.Add(language, nameInEnglish);
              }
           }

           List<string> languagesUsedbyKTV = (from k in database.KTV
                                              where k.Language != null
                                              select k.Language).Distinct().ToList();

           foreach (string lang in languagesUsedbyKTV)
           {
              if (string.Equals(lang, "zh-hans", StringComparison.InvariantCultureIgnoreCase) &&
                 KTVLanguageMap.ContainsKey("zh-cn"))
                 continue;

              if (KTVLanguageMap.ContainsKey(lang))
                 continue;

              string nameInEnglish = lang;
              try 
              {
                 nameInEnglish = (new CultureInfo(lang)).EnglishName;
              }
              catch { }

              KTVLanguageMap.Add(lang, nameInEnglish);
           }
        }

        public static void OnSingerTypesNameChanged(object sender, EventArgs args)
        {
            if (SingerTypesNameChanged != null)
                SingerTypesNameChanged(sender, args);
        }

        public static void UpdateSingerRecord(ref SqlCeUpdatableRecord record, Singer singer, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           ValidateSingerProperty(singer, out modified, out message);

           record.SetValue(0, singer.ID);
           record.SetValue(1, singer.Name);
           record.SetValue(2, singer.Alias);
           record.SetValue(4, singer.Acronym);
           record.SetValue(3, singer.Type);
           record.SetValue(7, singer.Version);
           record.SetValue(5, singer.Note);
        }

        public static void UpdateKTVTagRecord(ref SqlCeUpdatableRecord record, KTVTag tagging)
        {
           record.SetValue(1, tagging.OkerID);
           record.SetValue(2, tagging.KTVID);
           record.SetValue(3, tagging.TagID);           
        }

        public static void UpdateKTVRecord(ref SqlCeUpdatableRecord record, KTV ktv, bool includePath, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           ValidateKTVProperty(ktv, out modified, out message);

           record.SetValue(1, ktv.ID);
           record.SetValue(2, ktv.GUID);
           record.SetValue(3, ktv.SongName);
           record.SetValue(4, ktv.SongAcronym);
           record.SetValue(5, ktv.SingerID);
           record.SetValue(6, ktv.Type);
           record.SetValue(7, ktv.Language);
           record.SetValue(8, ktv.Codec);
           record.SetValue(9, ktv.Length);
           record.SetValue(10, ktv.Width);
           record.SetValue(11, ktv.Height);
           record.SetValue(12, ktv.AudioTrackNum);
           record.SetValue(13, ktv.AidOrg);
           record.SetValue(14, ktv.AidAcc);
           record.SetValue(15, ktv.VolumeAdjust);
           record.SetValue(16, ktv.AudioDelay);
           if (includePath)
              record.SetValue(17, ktv.Path);
           record.SetValue(18, ktv.Note);
           record.SetValue(21, ktv.Version);
           record.SetValue(23, ktv.DateCreated);
           record.SetValue(25, ktv.FPS);
           record.SetValue(26, ktv.AudioTracks);
        }

        public static void UpdateMediaClipRecord(ref SqlCeUpdatableRecord record, MediaClip media, bool includePath, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           ValidateMediaClipProperty(media, out modified, out message);

           record.SetValue(1, media.ID);
           record.SetValue(2, media.GUID);
           record.SetValue(3, media.Name);
           record.SetValue(4, media.Alias);
           record.SetValue(5, media.DateRecorded);
           record.SetValue(6, media.Acronym);
           record.SetValue(7, media.Type);
           record.SetValue(8, media.Language);
           record.SetValue(9, media.Codec);
           record.SetValue(10, media.Length);
           record.SetValue(11, media.Width);
           record.SetValue(12, media.Height);
           record.SetValue(13, media.VolumeAdjust);
           record.SetValue(14, media.AudioDelay);
           if (includePath)
              record.SetValue(15, media.Path);
           record.SetValue(16, media.Note);
           record.SetValue(17, media.Modified);
           record.SetValue(18, media.Rating);
           record.SetValue(19, media.Version);
           record.SetValue(20, media.HitCount);
           record.SetValue(21, media.DateLastHit);
           record.SetValue(22, media.AudioTracks);
        }

        public static DateTime? ParseDateTime(string input, string format)
        {
           if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(format))
              return null;

           if (input.Length < format.Length)
              return null;

           DateTime? timestamp = null;

           try 
           {
              //20100531152416 yyyyMMddhhmmss
              string yearString = string.Empty;
              string monthString = string.Empty;
              string dayString = string.Empty;
              string hourString = string.Empty;
              string minuteString = string.Empty;
              string secondString = string.Empty;

              for(int i=0; i<format.Length; i++)
              {
                 char c = input[i];
                 switch (format[i])
                 {
                    case 'y':
                       yearString += c;
                       break;
                    case 'M':
                       monthString += c;
                       break;
                    case 'd':
                       dayString += c;
                       break;
                    case 'h':
                       hourString += c;
                       break;
                    case 'm':
                       minuteString += c;
                       break;
                    case 's':
                       secondString += c;
                       break;
                 }
              }

              int year;
              int month;
              int day;
              int hour;
              int minute;
              int second;

              if (!int.TryParse(yearString, out year))
                 return null;

              if (!int.TryParse(monthString, out month))
                 return null;

              if (!int.TryParse(dayString, out day))
                 return null;

              int.TryParse(hourString, out hour);
              int.TryParse(minuteString, out minute);
              int.TryParse(secondString, out second);

              timestamp = new DateTime(year, month, day, hour, minute, second);
           }
           catch { }

           return timestamp;
        }

        public static void ValidateKTVProperty(KTV ktv, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           string output;
           bool propModified = false;

           output = TryTrim(ktv.SongName, 128, out propModified);
           if (propModified)
           {
              message += string.Format("SongName too long. {0}", ktv.SongName);
              ktv.SongName = output;
              modified = true;
           }

           output = TryTrim(ktv.SongAcronym, 128, out propModified);
           if (propModified)
           {
              message += string.Format("SongAcronym too long. {0}", ktv.SongAcronym);
              ktv.SongAcronym = output;
              modified = true;
           }

           output = TryTrim(ktv.Codec, 10, out propModified);
           if (propModified)
           {
              message += string.Format("Codec too long. {0}", ktv.Codec);
              ktv.Codec = output;
              modified = true;
           }

           output = TryTrim(ktv.Path, 500, out propModified);
           if (propModified)
           {
              message += string.Format("Path too long. {0}", ktv.Path);
              ktv.Path = output;
              modified = true;
           }

           output = TryTrim(ktv.Note, 500, out propModified);
           if (propModified)
           {
              message += string.Format("Note too long. {0}", ktv.Note);
              ktv.Note = output;
              modified = true;
           }

           if (ktv.DateCreated != null &&
              ktv.DateCreated.Value.Year > 2078)
           {
              message += string.Format("DateCreated too big. {0}", ktv.DateCreated);
              ktv.DateCreated = null;
              modified = true;
           }

           if (ktv.DateCreated != null &&
              ktv.DateCreated.Value.Year < 1800)
           {
              message += string.Format("DateCreated too small. {0}", ktv.DateCreated);
              ktv.DateCreated = null;
              modified = true;
           }
        }

        public static void ValidateMediaClipProperty(MediaClip mediaClip, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           string output;
           bool propModified = false;

           output = TryTrim(mediaClip.Name, 100, out propModified);
           if (propModified)
           {
              message += string.Format("Name too long. {0}", mediaClip.Name);
              mediaClip.Name = output;
              modified = true;
           }

           output = TryTrim(mediaClip.Acronym, 100, out propModified);
           if (propModified)
           {
              message += string.Format("Acronym too long. {0}", mediaClip.Name);
              mediaClip.Acronym = output;
              modified = true;
           }

           output = TryTrim(mediaClip.Alias, 100, out propModified);
           if (propModified)
           {
              message += string.Format("Alias too long. {0}", mediaClip.Alias);
              mediaClip.Alias = output;
              modified = true;
           }

           output = TryTrim(mediaClip.Codec, 10, out propModified);
           if (propModified)
           {
              message += string.Format("Codec too long. {0}", mediaClip.Codec);
              mediaClip.Codec = output;
              modified = true;
           }

           output = TryTrim(mediaClip.Path, 500, out propModified);
           if (propModified)
           {
              message += string.Format("Path too long. {0}", mediaClip.Path);
              mediaClip.Path = output;
              modified = true;
           }

           output = TryTrim(mediaClip.Note, 500, out propModified);
           if (propModified)
           {
              message += string.Format("Note too long. {0}", mediaClip.Note);
              mediaClip.Note = output;
              modified = true;
           }

           if (mediaClip.DateRecorded != null &&
              mediaClip.DateRecorded.Value.Year > 2078)
           {
              message += string.Format("DateRecorded too big. {0}", mediaClip.DateRecorded);
              mediaClip.DateRecorded = null;
              modified = true;
           }

           if (mediaClip.DateRecorded != null &&
              mediaClip.DateRecorded.Value.Year < 1900)
           {
              message += string.Format("DateRecorded too small. {0}", mediaClip.DateRecorded);
              mediaClip.DateRecorded = null;
              modified = true;
           }

           output = TryTrim(mediaClip.AudioTracks, 50, out propModified);
           if (propModified)
           {
              message += string.Format("AudioTracks too long. {0}", mediaClip.Note);
              mediaClip.AudioTracks = output;
              modified = true;
           }
        }

        public static void ValidateSingerProperty(Singer singer, out bool modified, out string message)
        {
           modified = false;
           message = string.Empty;
           string output;
           bool propModified = false;

           output = TryTrim(singer.Name, 50, out propModified);
           if (propModified)
           {
              message += string.Format("Name too long. {0}", singer.Name);
              singer.Name = output;
              modified = true;
           }

           output = TryTrim(singer.Alias, 50, out propModified);
           if (propModified)
           {
              message += string.Format("Alias too long. {0}", singer.Alias);
              singer.Alias = output;
              modified = true;
           }

           output = TryTrim(singer.Acronym, 50, out propModified);
           if (propModified)
           {
              message += string.Format("Acronym too long. {0}", singer.Acronym);
              singer.Acronym = output;
              modified = true;
           }

           output = TryTrim(singer.Note, 500, out propModified);
           if (propModified)
           {
              message += string.Format("Note too long. {0}", singer.Note);
              singer.Note = output;
              modified = true;
           }
        }

        public static string TryTrim(string input, int max, out bool modified)
        {
           modified = false;
           if (string.IsNullOrEmpty(input))
              return input;

           string output = input;
           char[] chars;
           try
           {
              chars = input.ToCharArray();
              int length = System.Text.Encoding.UTF8.GetByteCount(chars);
              if (length > max)
              {
                 modified = true;
                 if (length <= chars.Length)
                    output = input.Substring(0, max > 16 ? max - 16 : max);
                 else
                 {
                    output = input.Substring(0, ((max > 16 ? max - 16 : max) * chars.Length) / length);
                 }
              }
           }
           catch { }

           return output;
        }

    }

    public class CultureInfoMap : INotifyPropertyChanged 
    {
       private string _name;

       public CultureInfo Culture = null;

       public CultureInfoMap(string name)
       {
          _name = name;

          try
          {
             Culture = new CultureInfo(name);
          }
          catch { }

          if (Culture != null)
             FullName = this.ToString();
          else
             FullName = name;
       }

       public override string ToString()
       {
          if (Culture != null)
             return string.Format("{0}-{1}", Culture.NativeName, Culture.EnglishName);
          else
             return _name;
       }

       public string FullName 
       {
          get { return _fullName; }
          set
          {
             _fullName = value;
             OnPropertyChanged("FullName");
          }
       }private string _fullName;

       #region INotifyPropertyChanged Members

       public event PropertyChangedEventHandler PropertyChanged;

       protected void OnPropertyChanged(string name)
       {
          PropertyChangedEventHandler handler = PropertyChanged;

          if (handler != null)
          {
             //dispatcher only works for wpf, not winform
             Dispatcher currentDispatcher = null;
             DispatcherObject dispatcherInvoker = handler.Target as DispatcherObject;

             if (dispatcherInvoker != null)
             {
                currentDispatcher = dispatcherInvoker.Dispatcher;

                if (currentDispatcher.Thread.ManagedThreadId != System.Threading.Thread.CurrentThread.ManagedThreadId)
                {
                   currentDispatcher.Invoke(handler, this, new PropertyChangedEventArgs(name));
                   return;
                }
                else
                {
                   currentDispatcher.BeginInvoke(handler, this, new PropertyChangedEventArgs(name));
                   return;
                }
             }

             handler(this, new PropertyChangedEventArgs(name));
          }
       }

       #endregion
    }
}
