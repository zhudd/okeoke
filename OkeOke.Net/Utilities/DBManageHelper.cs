using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.ZMPlayer;
using System.Data.Linq.SqlClient;
using System.Data.Linq;
using OkeOke.Import;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;

namespace OkeOke.Net.Utilities
{
   public class DBManageHelper
   {
      /// <summary>
      /// used in addktv worker thread
      /// </summary>
      public static OkeDBAccessor OkeDBAccessor;

      public static Dictionary<string, Singer> NewSingers4NoImporterPlugin = new Dictionary<string, Singer>();
      public static Dictionary<string, KTVType> NewKTVTypes4NoImporterPlugin = new Dictionary<string, KTVType>();

      public static void ClearAllCache()
      {
         StaticAccessor.OkeDBAccessor.UseMasterDBSingerCache = false;
         StaticAccessor.OkeDBAccessor.UseMyOkeDBSingerCache = false;

         StaticAccessor.OkeDBAccessor.UseMasterDBKTVCache = false;
         StaticAccessor.OkeDBAccessor.UseMyOkeDBKTVCache = false;
      }

      public static void TryToAddKTV(string file, string savedPath, bool fileInDBAlready, 
         bool addFileNotInMasterDB, bool delayGetMediaDetail, OkeDBAccessor accessor, IImporter importer,
         out List<KTV> newKTVs,
         out List<Singer> newSingers,
         out List<KTVTag> newKTVTaggings,
         out List<KTVType> newKTVTypes)
      {
         newKTVs = new List<KTV>();
         newSingers = new List<Singer>();
         newKTVTaggings = new List<KTVTag>();
         newKTVTypes = new List<KTVType>();

//#if DEBUG
//         LocalLog.WriteMessage(string.Format("TryToAddKTV {0}", file));
//#endif
         if (accessor.Database == null)
            throw new ArgumentNullException("Database cannot be null!");

         try
         {
#if !DEBUG
            if ((importer == null || (importer != null && !importer.IgnoreFileExistedCheck)) &&
               !File.Exists(file))
            {
               LocalLog.WriteMessage(string.Format("File does not exist: {0}", file));
               return;
            }
#endif
            KTV ktv = null;
            bool ktvInDBAlready = false; 

            //if file is already in DB, ignore the check, as user wants to import duplicated song.
            if (!fileInDBAlready)
            {
               string relFile = file.Length > 2 ? file.Substring(2) : null;
               ktv = accessor.Database.KTV.FirstOrDefault((k) =>
                  SqlMethods.Like(k.Path, file) || SqlMethods.Like(k.Path, relFile));
               ktvInDBAlready = ktv != null;
            }

            if (!ktvInDBAlready)
            {
               Guid id = delayGetMediaDetail ? MediaFileIdentifier.GetInvalidateLID() : MediaFileIdentifier.GetID(file);
               List<KTV> ktvsInMDB = null;

               if (!delayGetMediaDetail)
               {
                  ktvsInMDB = accessor.FindKTVByID(accessor.MasterDatabase, id);
               }

               if (ktvsInMDB != null && ktvsInMDB.Count > 0)
               {
                  LocalLog.Trace("File found in master db");
                  
                  //check Type
                  Dictionary<KTVType, KTVType> newTypes = new Dictionary<KTVType, KTVType>();
                  foreach (KTV k in ktvsInMDB)
                  {
                     if (k.KTVType != null && !accessor.Database.KTVType.Any((t) => t.ID == k.KTVType.ID))
                     {
                        KTVType clonedType = OkeDBHelper.CloneEntity(k.KTVType) as KTVType;
                        if (StaticAccessor.Configuration.IsUITraditionalChinese)
                        {
                           clonedType.Name = clonedType.Name.ToTraditionalChinese();
                        }
                        newTypes.Add(k.KTVType, clonedType);
                     }
                  }
                  if (newTypes.Count > 0)
                  {
                     accessor.Database.KTVType.InsertAllOnSubmit(newTypes.Values.ToList());
                     accessor.Database.SubmitChanges();
                  }

                  foreach (KTV k in ktvsInMDB)
                  {
                     //check singer first
                     if (k.SingerID.HasValue && 
                        accessor.FindSingerByID(accessor.Database, k.SingerID.Value) == null)
                     {
                        Singer clonedSinger = OkeDBHelper.CloneEntity(k.Singer) as Singer;
                        if (StaticAccessor.Configuration.IsUITraditionalChinese)
                        {
                           clonedSinger.ConvertToTraditionalChinese();
                        }
                        newSingers.Add(clonedSinger);
                     }

                     KTV clonedKTV = OkeDBHelper.CloneEntity(k) as KTV;
                     clonedKTV.SID = 0;

                     if (StaticAccessor.Configuration.IsUITraditionalChinese)
                     {
                        clonedKTV.SongName = clonedKTV.SongName.ToTraditionalChinese();
                     }

                     ktv = clonedKTV;
                     clonedKTV.Path = savedPath;
                     
                     newKTVs.Add(clonedKTV);
                  }

                  //add tag
                  if (ktvsInMDB.Count > 1)
                  {
                     KTVTag tagging = StaticAccessor.OkeDBAccessor.CreateKTVTag(ktvsInMDB[0].ID.Value, ktvsInMDB.Count);
                     if (tagging != null)
                        newKTVTaggings.Add(tagging);
                  }
               }
               else if (addFileNotInMasterDB)
               {
                  LocalLog.Trace("File not found in master db");

                  ktv = new KTV()
                  {
                     ID = id,
                     SongName = Path.GetFileNameWithoutExtension(file),
                     //SongAcronym = OkeOke.SDK.chs2py.ConvertToAcr(Path.GetFileNameWithoutExtension(file)).ToUpperInvariant(),
                     Path = savedPath,
                     Modified = true,
                  };

                  string extension = Path.GetExtension(file).ToUpperInvariant().TrimStart('.');

                  if (!delayGetMediaDetail || 
                     extension == "MP3")
                  {
                     #region get KTV detail
                     MediaInfo info = new MediaInfo();
                     info.Path = file;
                     bool isMidi = extension == "MID" || extension == "KAR";

                     if (extension == "MP3")
                     {
                        string title = null;
                        string artists = null;
                        float duration = 0;
                        OkeOke.SDK.MP3FileReader.GetFileTags(file, out title, out artists, out duration);
                        if (duration != 0)
                           info.Duration = duration;
                        else
                        {
                           MediaFileHelper.GetVideoInfo(ref info);
                        }

                        if(!string.IsNullOrEmpty(title))
                        {
                           ktv.SongName = title;
                           ktv.SongAcronym = OkeOke.SDK.chs2py.ConvertToAcr(title);
                        }

                        if(!string.IsNullOrEmpty(artists))
                        {
                           //string[] singerNames = artists.Split(new char[]{' ', ','}, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                           //if(singerNames!=null && singerNames.Length > 0)
                           //{
                           //   foreach(string name in singerNames)
                           //   {
                           //      Singer singer = GetSingerByName(name);
                           //      ktv.SingerID = singer.ID;
                           //   }
                           //}
                           
                           bool isNew = false;
                           bool isInMasterDB;
                           Singer singer = GetSingerByName(artists, out isNew, out isInMasterDB);
                           ktv.SingerID = singer.ID;
                           if(isNew)
                              newSingers.Add(singer);
                        }
                     }
                     else if (isMidi)
                     {
#if DEBUG
                        LocalLog.WriteMessage(string.Format("For midi file, GetVideoInfo: {0}", file));
#endif
                        LRCFile lrc;
                        if (MediaFileHelper.GetVideoInfo(ref info, out lrc))
                        {
                           if (lrc != null)
                           {
                              //TODO save lrc to DBUpdate folder
                              LRCContract contract = new LRCContract() 
                              {
                                  SongName = "",
                                  SingerName = "",
                                  LRC = lrc.GetLRCString(),
                              };
                           }
                        }
                     }
                     else
                     {
#if DEBUG
                        LocalLog.WriteMessage(string.Format("GetVideoInfo: {0}", file));
#endif
                        MediaFileHelper.GetVideoInfo(ref info);
                     }


                     if (info.Width == null &&
                        info.Height == null)
                     //&&
                     //(Path.GetExtension(info.Path).ToLowerInvariant() == ".mp3" ||
                     //Path.GetExtension(info.Path).ToLowerInvariant() == ".wma"))
                     {
                        if (isMidi)
                        {
                           ktv.AidOrg = 0;
                           ktv.AidAcc = 0;
                        }
                        else
                        {
                           ktv.AidOrg = 0;
                           ktv.AidAcc = -3;//vocal removal
                        }
                     }
                     else
                     {
                        ktv.AidAcc = info.AidAcc;
                        ktv.AidOrg = info.AidOrg;

                        if (((StaticAccessor.Configuration.DefaultKTVSetting.AccAid >= 0 && info.AudioTracks.Count > 1) ||
                           (StaticAccessor.Configuration.DefaultKTVSetting.AccAid < 0 && info.AudioTracks.Count == 1)) &&
                           ((StaticAccessor.Configuration.DefaultKTVSetting.OrgAid >= 0 && info.AudioTracks.Count > 1) ||
                           (StaticAccessor.Configuration.DefaultKTVSetting.OrgAid < 0 && info.AudioTracks.Count == 1)))
                        {
                           ktv.AidAcc = StaticAccessor.Configuration.DefaultKTVSetting.AccAid;
                           ktv.AidOrg = StaticAccessor.Configuration.DefaultKTVSetting.OrgAid;
                        }
                     }

                     ktv.Codec = info.Codec;
                     ktv.Length = info.Duration;
                     ktv.Height = info.Height;
                     ktv.Width = info.Width;
                     ktv.AudioTrackNum = info.AudioTracks.Count > 1 ? info.AudioTracks.Count :
                        (info.ChannelCount == 1 ? -1 : 1);
                     ktv.Version = -1;
                     if (info.AudioTracks != null && info.AudioTracks.Count > 0)
                     {
                        StringBuilder tracks = new StringBuilder();
                        info.AudioTracks.ForEach(t => tracks.Append(string.Format("{0},", t)));
                        ktv.AudioTracks = tracks.ToString().TrimEnd(',');
                     }
                     #endregion
                  }
                  else
                  {
                     ktv.AidAcc = StaticAccessor.Configuration.DefaultKTVSetting.AccAid;
                     ktv.AidOrg = StaticAccessor.Configuration.DefaultKTVSetting.OrgAid;                     
                  }

                  ktv.Language = StaticAccessor.Configuration.DefaultKTVSetting.Language;
                  ktv.Type = StaticAccessor.Configuration.DefaultKTVSetting.Type;

                  List<KTV> addedKTVs;
                  List<Singer> addedSingers;
                  List<KTVTag> addedTaggings;
                  List<KTVType> addedKTVTypes;
                  if (importer == null)
                  {
                     //try smart match
                     if (ktv.SingerID == null)
                     {
                        if (!SmartMatchKTV(ktv, importer, out addedKTVs, out addedSingers, out addedTaggings, out addedKTVTypes))
                        {
                           LocalLog.Trace(string.Format("SmartMatch failed"));

                           //add ktv with singerid set to null
                           ktv.SingerID = OkeDBHelper.UnknowSingerID;
                           newKTVs.Add(ktv);
                        }
                        else
                        {
                           LocalLog.Trace(string.Format("SmartMatch succeeded"));

                           foreach (KTV k in addedKTVs)
                           {
                              LocalLog.Trace(string.Format("KTV name: {0} Singer ID: {1}", k.SongName, k.SingerID));
                           }

                           foreach (Singer singer in addedSingers)
                           {
                              LocalLog.Trace(string.Format("Singer name: {0} ID: {1}", singer.Name, singer.ID));
                           }

                           newKTVs.AddRange(addedKTVs);
                           newSingers.AddRange(addedSingers);
                           newKTVTaggings.AddRange(addedTaggings);
                           newKTVTypes.AddRange(addedKTVTypes);
                        }
                     }
                     else
                     {
                        newKTVs.Add(ktv);
                     }
                  }
                  else
                  {
                     if (importer.InitializationSucceed)
                     {
                        
                        if (!importer.AddFile(file, ktv, out addedKTVs, out addedSingers, out addedTaggings))
                        {
                           if (importer is OkeOke.Import.NamePatternImporter)
                           {
                              //try smart match                             
                              if (!SmartMatchKTV(ktv, importer, out addedKTVs, out addedSingers, out addedTaggings, out addedKTVTypes))
                                 ktv = null; //indicate it's not imported
                              else
                              {
                                 newKTVs.AddRange(addedKTVs);
                                 newSingers.AddRange(addedSingers);
                                 newKTVTaggings.AddRange(addedTaggings);
                                 newKTVTypes.AddRange(addedKTVTypes);
                              }
                           }
                           else
                              ktv = null; //indicate it's not imported
                        }
                        else
                        {
                           newKTVs.AddRange(addedKTVs);
                           newSingers.AddRange(addedSingers);
                           newKTVTaggings.AddRange(addedTaggings);
                        }
                     }
                  }

                  if (ktv != null && string.IsNullOrEmpty(ktv.SongAcronym))
                  {
                     string songAcronym = OkeOke.SDK.chs2py.ConvertToAcr(ktv.SongName != null ? ktv.SongName : Path.GetFileNameWithoutExtension(file)).ToUpperInvariant();
                     foreach (KTV k in newKTVs)
                        k.SongAcronym = songAcronym;
                  }
               }
            }

            foreach (KTV k in newKTVs)
            {
               if (k != null && k.SingerID == null)
               {
                  k.SingerID = OkeDBHelper.UnknowSingerID;
               }

               bool changeMade;
               AdjustKTVAudioSetting(k, out changeMade);
            }
            
            LocalLog.Trace(string.Format("KTV found {0}", newKTVs.Count > 0 ? newKTVs[0].SongName : string.Empty));

            newKTVs.ForEach(k => k.DateCreated = DateTime.Now);                        
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage("TryToAddKTV failed with error");
            LocalLog.WriteMessage(ex);
            return;
         }
      }

      public static MediaClip TryToAddMediaClip(string file, string savedPath, bool addFileNotInMasterDB, bool delayGetMediaDetail, OkeDBAccessor accessor)
      {
         if (accessor.Database == null)
            throw new ArgumentNullException("Database cannot be null!");

         MediaClip mediaClip = null;

         mediaClip = accessor.Database.MediaClip.FirstOrDefault((k) => SqlMethods.Like(k.Path, file));

         if (mediaClip == null)
         {
            Guid id = delayGetMediaDetail ? MediaFileIdentifier.GetInvalidateLID() : MediaFileIdentifier.GetID(file);

            mediaClip = new MediaClip()
            {
               ID = id,
               SID = 0,
               Path = savedPath,
               Name = Path.GetFileNameWithoutExtension(file),
               Acronym = OkeOke.SDK.chs2py.ConvertToAcr(Path.GetFileNameWithoutExtension(file)).ToUpperInvariant(),
               Modified = true,
            };

            if (!string.IsNullOrEmpty(StaticAccessor.Configuration.SelectedRecordingDevice) &&
               StaticAccessor.Configuration.DateRecordedFormats.ContainsKey(StaticAccessor.Configuration.SelectedRecordingDevice))
            {
               mediaClip.DateRecorded = OkeDBHelper.ParseDateTime(Path.GetFileNameWithoutExtension(file),
                  StaticAccessor.Configuration.DateRecordedFormats[StaticAccessor.Configuration.SelectedRecordingDevice][0]);
            }

            if (!delayGetMediaDetail)
            {
               MediaInfo info = new MediaInfo();
               info.Path = file;
#if DEBUG
               LocalLog.WriteMessage(string.Format("GetVideoInfo: {0}", file));
#endif
               MediaFileHelper.GetVideoInfo(ref info);

               mediaClip.Codec = info.Codec;
               mediaClip.Length = info.Duration;
               mediaClip.Height = info.Height;
               mediaClip.Width = info.Width;
               if (info.AudioTracks.Count > 1)
               {
                  StringBuilder tracks = new StringBuilder();
                  info.AudioTracks.ForEach(t => tracks.Append(string.Format("{0},", t)));
                  mediaClip.AudioTracks = tracks.ToString().TrimEnd(',');
               }
               else if (info.AudioTracks.Count == 1)
               {
                  mediaClip.AudioTracks = info.ChannelCount == 1 ? "-1" : info.AudioTracks[0].ToString();
               }

               //insert later
               //accessor.Database.MediaClip.InsertOnSubmit(mediaClip);               
            }

            bool modified;
            string message;
            OkeDBHelper.ValidateMediaClipProperty(mediaClip, out modified, out message);
            if (modified)
            {
               LocalLog.WriteMessage(message);
            }
         }

         return mediaClip;
      }

      static public void UpdateKTVDetails(KTV ktv, OkeDBAccessor accessor, Guid actualID)
      {
         try
         {
            //Guid actualID = MediaFileIdentifier.GetID(ktv.Path);

            bool forceToGetInfo = true;
            bool singerAdded = false;
            try
            {
               //look for ktv in master db
               List<KTV> ktvsInMasterDB = accessor.FindKTVByID(accessor.MasterDatabase, actualID);
                                          
               if (ktvsInMasterDB != null && ktvsInMasterDB.Count > 0)
               {
                  Dictionary<Guid, Singer> singers = new Dictionary<Guid, Singer>();
                  Dictionary<string, KTVType> types = new Dictionary<string, KTVType>();

                  //update ktv in myoke db with the ones in masterdb
                  List<KTV> ktvsInMyDB = accessor.FindKTVByID(accessor.Database, ktv.ID.Value);

                  //filter out records with same singerID
                  if (ktvsInMasterDB.Count > 1)
                  {
                     HashSet<Guid> singerIDs = new HashSet<Guid>();
                     List<KTV> newset = new List<KTV>();
                     foreach (KTV k in ktvsInMasterDB)
                     {
                        if (!k.SingerID.HasValue || !singerIDs.Contains(k.SingerID.Value))
                        {
                           newset.Add(k);
                           if (k.SingerID.HasValue)
                              singerIDs.Add(k.SingerID.Value);
                        }
                     }
                     ktvsInMasterDB = newset;
                  }

                  //make sure mydb has all singer from ktvsInMyDB
                  foreach (KTV k in ktvsInMasterDB)
                  {
                     if (k.SingerID.HasValue)
                     {
                        Singer existingSinger = accessor.FindSingerByID(accessor.Database, k.SingerID.Value);
                        if (existingSinger == null)
                        {
                           Singer s = StaticAccessor.OkeDBAccessor.AddSinger(k.Singer, false);
                           singers.Add(s.ID, s);
                           singerAdded = true;
                        }
                        else
                        {
                           if (!singers.ContainsKey(existingSinger.ID))
                              singers.Add(existingSinger.ID, existingSinger);
                        }
                     }

                     if (k.Type.HasValue)
                     {
                        KTVType existingType = accessor.FindKTVTypeByID(accessor.Database, k.Type.Value);
                        if (existingType == null)
                        {
                           existingType = accessor.FindKTVTypeByNameInMyDB(k.KTVType.Name);
                        }
                        if (existingType == null)
                        {
                           existingType = types.Values.FirstOrDefault(k1 => k1.ID == k.Type.Value);
                        }
                        if (existingType == null)
                        {
                           KTVType t = OkeDBHelper.CloneEntity(k.KTVType) as KTVType;
                           accessor.Database.KTVType.InsertOnSubmit(t);
                           types[t.Name] = t;
                        }
                        else
                        {
                           if (!types.ContainsKey(existingType.Name))
                              types[existingType.Name] = existingType;
                        }
                     }
                  }

                  if (ktvsInMasterDB.Count >= ktvsInMyDB.Count)
                  {
                     for (int i = 0; i < ktvsInMyDB.Count; i++)
                     {
                        ktvsInMyDB[i].UpdateBy(ktvsInMasterDB[i],
                           ktvsInMasterDB[i].SingerID.HasValue ? singers[ktvsInMasterDB[i].SingerID.Value] : null,
                           ktvsInMasterDB[i].Type.HasValue ? types[ktvsInMasterDB[i].KTVType.Name] : null);
                     }

                     for (int i = ktvsInMyDB.Count; i < ktvsInMasterDB.Count; i++)
                     {
                        KTV newKTV = OkeDBHelper.CloneEntity(ktvsInMasterDB[i]) as KTV;
                        newKTV.Path = ktv.Path;
                        if (ktvsInMasterDB[i].Type.HasValue)
                           newKTV.KTVType = types[ktvsInMasterDB[i].KTVType.Name];

                        accessor.Database.KTV.InsertOnSubmit(newKTV);
                     }
                  }
                  else
                  {
                     bool ktvDeleted = false;
                     List<KTV> ktvsTobeRemoved = new List<KTV>();
                     List<KTV> ktvsMatchedInMasterDB = new List<KTV>();
                     List<KTV> updatedKTVs = new List<KTV>();
                     List<KTV> newKTVs = new List<KTV>();

                     foreach (KTV k in ktvsInMyDB)
                     {
                        KTV kinMasterDB = ktvsInMasterDB.FirstOrDefault(k1 => k1.SingerID.HasValue && k1.SingerID == k.SingerID);
                        if (kinMasterDB == null)
                        {                           
                           if (ktv.SingerID == k.SingerID)
                              ktvDeleted = true;
                           else
                              ktvsTobeRemoved.Add(k);
                        }
                        else
                        {
                           ktvsMatchedInMasterDB.Add(kinMasterDB);
                           k.UpdateBy(kinMasterDB,
                              kinMasterDB.SingerID.HasValue ? singers[kinMasterDB.SingerID.Value] : null,
                              kinMasterDB.Type.HasValue ? types[kinMasterDB.KTVType.Name] : null);
                           updatedKTVs.Add(k);
                        }
                     }

                     if (ktvsTobeRemoved.Count > 0)
                        accessor.Database.KTV.DeleteAllOnSubmit(ktvsTobeRemoved);

                     foreach (KTV k in ktvsInMasterDB.Except(ktvsMatchedInMasterDB))
                     {
                        KTV newKTV = OkeDBHelper.CloneEntity(k) as KTV;
                        newKTV.Path = ktv.Path;
                        if (k.Type.HasValue)
                           newKTV.KTVType = types[k.KTVType.Name];

                        accessor.Database.KTV.InsertOnSubmit(newKTV);
                        newKTVs.Add(newKTV);
                     }

                     if (ktvDeleted)
                     {
                        KTV ktvTobeReplaced = null;
                        if (newKTVs.Count > 0)
                           ktvTobeReplaced = newKTVs[0];
                        else if (updatedKTVs.Count > 0)
                           ktvTobeReplaced = updatedKTVs[0];

                        ktv.UpdateBy(ktvTobeReplaced, ktvTobeReplaced.Singer, ktvTobeReplaced.KTVType);
                        accessor.Database.KTV.DeleteOnSubmit(ktvTobeReplaced);
                     }
                  }

                  forceToGetInfo = false;
               }
            }
            catch (Exception ex)
            {
               forceToGetInfo = true;
               LocalLog.WriteMessage(ex);
            }

            if(forceToGetInfo)
            {
               MediaInfo info = new MediaInfo();
               info.Path = ktv.Path;

#if DEBUG
               LocalLog.WriteMessage(string.Format("GetVideoInfo: {0}", ktv.Path));
#endif

               MediaFileHelper.GetVideoInfo(ref info);

               if (info.Width == null &&
                        info.Height == null)
               {
                  if (info.AudioTracks != null && info.AudioTracks.Count == 1)
                     ktv.AidOrg = info.AudioTracks[0];
                  else
                     ktv.AidOrg = 0;
                  ktv.AidAcc = -3;//vocal removal
               }
               else
               {
                  if (!ktv.AidAcc.HasValue || !ktv.AidOrg.HasValue)
                  {
                     ktv.AidAcc = info.AidAcc;
                     ktv.AidOrg = info.AidOrg;
                  }
                  else
                  {
                     //from Hua Zhong
                     //21：Ftracksnum=2 fmtvorvcd=0 
                     // track1 = 原唱， track2 = 伴唱

                     //12：Ftracksnum=2 fmtvorvcd=1
                     // track1 = 伴唱， track2 = 原唱

                     //21：Ftracksnum=1 fmtvorvcd=0
                     //左=伴唱，右=原唱

                     //12：Ftracksnum=1 fmtvorvcd=1
                     //左=原唱，右=伴唱

                     if (ktv.AidAcc > 0 && info.AudioTracks != null && info.AudioTracks.Count == 1)
                     {
                        if (ktv.AidAcc == 1) //org == 0
                        {
                           //ktv.AidAcc = info.AidAcc;
                           //ktv.AidOrg = info.AidOrg;
                           ktv.AidAcc = (int)ZMPlayer.AudioChannel.Left;
                           ktv.AidOrg = (int)ZMPlayer.AudioChannel.Right;
                        }
                        else
                        {
                           //ktv.AidAcc = info.AidOrg;
                           //ktv.AidOrg = info.AidAcc;
                           ktv.AidAcc = (int)ZMPlayer.AudioChannel.Right;
                           ktv.AidOrg = (int)ZMPlayer.AudioChannel.Left;
                        }
                     }
                     else if (ktv.AidAcc < 0 && info.AudioTracks != null && info.AudioTracks.Count > 1)
                     {
                        if (ktv.AidAcc == (int)OkeOke.Common.AudioChannel.Right)
                        {
                           //ktv.AidAcc = info.AidAcc;
                           //ktv.AidOrg = info.AidOrg;
                           ktv.AidAcc = info.AudioTracks[0];
                           ktv.AidOrg = info.AudioTracks[1];
                        }
                        else
                        {
                           //ktv.AidAcc = info.AidOrg;
                           //ktv.AidOrg = info.AidAcc;
                           ktv.AidAcc = info.AudioTracks[1];
                           ktv.AidOrg = info.AudioTracks[0];
                        }
                     }
                  }
               }

               ktv.Codec = info.Codec;
               ktv.Length = info.Duration;
               ktv.Height = info.Height;
               ktv.Width = info.Width;

               //force to 4:3 format
               if (info.Height.HasValue && info.Width.HasValue && info.Height >= info.Width)
               {
                  ktv.Width = ktv.Height * 4 / 3;
               }

               ktv.AudioTrackNum = info.AudioTracks.Count;
               try
               {
                  ktv.Version = ktv.Version == null ? -1 : -Math.Abs(ktv.Version.Value) - 1;
               }
               catch
               {
                  ktv.Version = -1;
               }
            }

            List<KTVTag> ktvTags = accessor.Database.KTVTag.Where(t => t.KTVID == ktv.ID.Value).ToList();
            foreach (KTVTag tag in ktvTags)
               tag.KTVID = actualID;

            List<KTVRating> ktvRatings = accessor.Database.KTVRating.Where(r => r.KTVID == ktv.ID.Value).ToList();
            foreach (KTVRating rating in ktvRatings)
               rating.KTVID = actualID;

            List<KTVPick> ktvPicks = accessor.Database.KTVPick.Where(r => r.KTVID == ktv.ID.Value).ToList();
            foreach (KTVPick pick in ktvPicks)
               pick.KTVID = actualID;

            Guid oldID = ktv.ID.Value;
            ktv.ID = actualID;

            accessor.TryUpdateMyFavKTVID(oldID, actualID);

            if (accessor == StaticAccessor.OkeDBAccessor)
               StaticAccessor.SubmitMyDBChanges();
            else
               accessor.Database.SubmitChanges();

            if(singerAdded)
               accessor.TriggerSingerAddedRemovedEvent();

            if (!StaticAccessor.Configuration.DisableAirRemote &&
               !StaticAccessor.Configuration.IsAirRemoteClient)
               accessor.AddDBUpdate(ktv, null, null, null);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void UpdateMediaClipDetails(MediaClip mediaClip, OkeDBAccessor accessor)
      {
         try
         {
            MediaInfo info = new MediaInfo();
            info.Path = mediaClip.Path;
#if DEBUG
            LocalLog.WriteMessage(string.Format("GetVideoInfo: {0}", mediaClip.Path));
#endif
            MediaFileHelper.GetVideoInfo(ref info);

            mediaClip.Length = info.Duration;
            mediaClip.Height = info.Height;
            mediaClip.Width = info.Width;

            Guid actualID = MediaFileIdentifier.GetID(mediaClip.Path);

            if (mediaClip.ID != null)
            {
               List<MediaClipTag> mediaClipTags = accessor.Database.MediaClipTag.Where(t => t.MediaClipID == mediaClip.ID.Value).ToList();
               foreach (MediaClipTag tag in mediaClipTags)
                  tag.MediaClipID = actualID;

               List<MediaClipRating> mediaClipRatings = accessor.Database.MediaClipRating.Where(r => r.MediaClipID == mediaClip.ID.Value).ToList();
               foreach (MediaClipRating rating in mediaClipRatings)
                  rating.MediaClipID = actualID;
            }

            Guid oldID = mediaClip.ID.Value;
            mediaClip.ID = actualID;

            accessor.Database.SubmitChanges();

            if (!StaticAccessor.Configuration.DisableAirRemote &&
               !StaticAccessor.Configuration.IsAirRemoteClient)
               accessor.AddDBUpdate(null, mediaClip, null, null);

            accessor.TryUpdateMyFavMediaClipID(oldID, actualID);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static private bool SmartMatchKTV(KTV ktv, IImporter importer,
         out List<KTV> addedKTVs,
         out List<Singer> addedSingers,
         out List<KTVTag> addedTaggings,
         out List<KTVType> addedTypes)
      {

//#if DEBUG
//         LocalLog.WriteMessage(string.Format("Smart match start: {0}", ktv.Path));
//#endif
         addedKTVs = new List<KTV>();
         addedSingers = new List<Singer>();
         addedTaggings = new List<KTVTag>();
         addedTypes = new List<KTVType>();

         try
         {
            //parse file name
            string fileName = Path.GetFileNameWithoutExtension(ktv.Path);
            fileName = fileName.Replace("(高清)", string.Empty);
            //(民歌)

            if (!ParseFileNameWithSharp(ktv, importer, fileName, out addedSingers, out addedKTVs, out addedTaggings, out addedTypes))
            {
               ParseFileNameGeneric(ktv, importer, fileName, out addedSingers, out addedKTVs, out addedTaggings);

               if (addedKTVs.Count == 0)
                  return false;
            }
            return true;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            if (!_smartMatchErrorRaised)
            {
               ExceptionHandler.HandleException(ex);
               _smartMatchErrorRaised = true;
            }

            return false;
         }
         finally 
         {
//#if DEBUG
//            LocalLog.WriteMessage("SmartMatch finished");
//#endif
         }
      }
      static bool _smartMatchErrorRaised = false;

      /// <summary>
      /// generic way to match singer name in file name
      /// </summary>
      /// <param name="ktv"></param>
      /// <param name="importer"></param>
      /// <param name="fileName"></param>
      /// <param name="addedSingers"></param>
      /// <param name="addedKTVs"></param>
      /// <param name="addedTaggings"></param>
      static private void ParseFileNameGeneric(KTV ktv, IImporter importer, string fileName, out List<Singer> addedSingers, out List<KTV> addedKTVs, out List<KTVTag> addedTaggings)
      {
         List<string> singerTobeRemovedFromCache = new List<string>();
         try
         {
            LocalLog.Trace(string.Format("ParseFileNameGeneric enter {0}", ktv.Path));

            addedSingers = new List<Singer>();
            addedKTVs = new List<KTV>();
            addedTaggings = new List<KTVTag>();

            List<string> subStrings = new List<string>();
            List<Singer> singers = new List<Singer>();

            StringBuilder builder = new StringBuilder();
            bool hasChineseChar = fileName.HasChineseChar();
            foreach (char c in fileName)
            {
               if (!char.IsLetterOrDigit(c) && (c != ' ' || hasChineseChar))
               {
                  string temp = builder.ToString();
                  if (string.IsNullOrEmpty(temp))
                  {
                     builder = new StringBuilder();
                     continue;
                  }

                  Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, temp);

                  if (singer == null)
                  {
                     singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, temp);
                  }

                  if (singer != null)
                  {
                     singers.Add(singer);
                     builder = new StringBuilder();
                  }
                  else if (c != ' ')
                  {
                     subStrings.Add(builder.ToString());
                     builder = new StringBuilder();
                  }
                  else
                  {
                     builder.Append(c);
                  }
               }
               else
               {
                  builder.Append(c);
               }
            }
            subStrings.Add(builder.ToString());

            subStrings = (from s in subStrings
                          where !string.IsNullOrEmpty(s)
                          select s).ToList();

            if (singers.Count == 0)
            {
               string folderName = null;
               try
               {
                  folderName = System.IO.Directory.GetParent(ktv.Path).Name;
               }
               catch { }
               if (!string.IsNullOrEmpty(folderName))
               {
                  Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, folderName);
                  if (singer == null)
                  {
                     singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, folderName);
                  }

                  if (singer != null)
                  {
                     singers.Add(singer);
                     subStrings.Clear();
                     subStrings.Add(fileName);
                  }
               }
            }

            if (singers.Count > 0)
            {
               List<string> singerStrings = new List<string>();
               List<Singer> singersInDB = new List<Singer>();

               foreach (Singer singer in singers)
               {
                  LocalLog.Trace(string.Format("Locate singer name: {0} ID: {1}", singer.Name, singer.ID));
                  Singer singerInDB = StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, singer.ID);
                  if (singerInDB == null)
                  {
                     LocalLog.Trace("not found in mydb");
                     string singerNameInSimplified = singer.Name.ToSimplifiedChinese();
                     if (importer != null && importer is NamePatternImporter)
                     {
                        if (!(importer as NamePatternImporter).NewSingers.TryGetValue(singerNameInSimplified, out singerInDB))
                        {
                           string singerNameInTrad = singer.Name.ToTraditionalChinese();
                           (importer as NamePatternImporter).NewSingers.TryGetValue(singerNameInTrad, out singerInDB);
                        }
                     }
                     else if (importer == null)
                     {
                        if (!NewSingers4NoImporterPlugin.TryGetValue(singerNameInSimplified, out singerInDB))
                        {
                           string singerNameInTrad = singer.Name.ToTraditionalChinese();
                           NewSingers4NoImporterPlugin.TryGetValue(singerNameInTrad, out singerInDB);
                        }
                     }
                  }

                  if (singerInDB == null)
                  {
                     singerInDB = OkeDBHelper.CloneEntity(singer) as Singer;
                     if (StaticAccessor.Configuration.IsUITraditionalChinese)
                     {
                        singerInDB.ConvertToTraditionalChinese();
                     }
                     addedSingers.Add(singerInDB);
                     if (importer != null && importer is NamePatternImporter)
                     {
                        (importer as NamePatternImporter).NewSingers[singerInDB.Name] = singerInDB;
                     }
                     else if (importer == null)
                     {
                        NewSingers4NoImporterPlugin[singerInDB.Name] = singerInDB;
                        LocalLog.Trace(string.Format("Singer added to NewSingers4NoImporterPlugin name: {0} ID: {1}", singerInDB.Name, singerInDB.ID));
                     }
                     singerTobeRemovedFromCache.Add(singerInDB.Name);
                  }

                  foreach (string s in subStrings)
                  {
                     if (s.Equals(singer.Name, StringComparison.InvariantCultureIgnoreCase))
                        singerStrings.Add(s);
                  }
               }

               subStrings = subStrings.Except(singerStrings).ToList();
               string songName = string.Empty;
               if (subStrings.Count > 0)
               {
                  StringBuilder songNameBuilder = new StringBuilder();
                  subStrings.ForEach(s => songNameBuilder.Append(s + " "));
                  songName = songNameBuilder.ToString().Trim();
               }
               else
               {
                  songName = fileName;
               }

               string acronym = OkeOke.SDK.chs2py.ConvertToAcr(songName);
               foreach (Singer singer in singers)
               {
                  KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
                  k.SingerID = singer.ID;
                  k.SongName = songName;
                  k.SongAcronym = acronym;
                  addedKTVs.Add(k);

                  LocalLog.Trace(string.Format("add KTV name: {0} Singer ID: {1}", k.SongName, k.SingerID));
               }

               //add ktv tagging
               KTVTag tagging = null;
               Execute.OnUIThread(() =>
               {
                  tagging = CreateKTVTag(ktv, singers.Count);
               });
               if (tagging != null)
                  addedTaggings.Add(tagging);

               LocalLog.Trace("KTV added");
            }
         }
         catch (Exception ex)
         {
            if (singerTobeRemovedFromCache.Count > 0)
            {
               foreach (string name in singerTobeRemovedFromCache)
               {
                  if (importer != null && importer is NamePatternImporter)
                  {
                     (importer as NamePatternImporter).NewSingers.Remove(name);
                  }
                  else if (importer == null)
                  {
                     NewSingers4NoImporterPlugin.Remove(name);
                  }
               }
            }

            ExceptionHandler.HandleException(ex);

            throw ex;
         }
      }

      static HashSet<string> _possibleAudioSettings = new HashSet<string>(new string[] {"LEFT", "RIGHT", "LEFTMTV", "STEREO" });

      /// <summary>
      /// match pattern like ALL_MY_LOVING#THE_BEATLES#WEST#POP#LEFT
      /// </summary>
      /// <param name="ktv"></param>
      /// <param name="importer"></param>
      /// <param name="fileName"></param>
      /// <param name="addedSingers"></param>
      /// <param name="addedKTVs"></param>
      /// <param name="addedTaggings"></param>
      static private bool ParseFileNameWithSharp(KTV ktv, IImporter importer, string fileName,
         out List<Singer> addedSingers, out List<KTV> addedKTVs, out List<KTVTag> addedTaggings, out List<KTVType> addedKTVTypes)
      {
         addedSingers = new List<Singer>();
         addedKTVs = new List<KTV>();
         addedTaggings = new List<KTVTag>();
         addedKTVTypes = new List<KTVType>();

         string songName = null;
         string singerName = null;
         string typeName = null;
         string languageName = null;
         string audioSettingName = null;

         string[] parts = fileName.Replace('_', ' ').Split(new char[]{'#'}, StringSplitOptions.RemoveEmptyEntries);
         for (int i = 0; i < parts.Length; i++)
            parts[i] = parts[i].Trim();

         switch (parts.Length)
         {
            case 6:
               if (parts[2] == parts[5])
               {
                  songName = parts[0];
                  singerName = parts[1];
                  languageName = parts[3].ToUpperInvariant();
                  typeName = parts[4].ToUpperInvariant();
                  audioSettingName = parts[5].ToUpperInvariant();

                  if (!_possibleAudioSettings.Contains(audioSettingName))
                     return false;
               }
               else
                  return false;
               break;
            case 5:
               songName = parts[0];
               singerName = parts[1];
               languageName = parts[2].ToUpperInvariant();
               typeName = parts[3].ToUpperInvariant();
               audioSettingName = parts[4].ToUpperInvariant();
               if (!_possibleAudioSettings.Contains(audioSettingName))
                  return false;
               break;
            case 2:
               songName = parts[0];
               singerName = parts[1];
               break;
            default:
               return false;
         }

         ktv.SongName = songName;
         ktv.SongAcronym = OkeOke.SDK.chs2py.ConvertToAcr(songName);

         Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, singerName);
         if(singer == null)
         {
            //check added singers
            if (!NewSingers4NoImporterPlugin.TryGetValue(singerName, out singer))
            {
               singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, singerName);

               if (singer == null)
               {
                  singer = new Singer()
                  {
                     ID = Guid.NewGuid(),
                     Name = singerName,
                     Acronym = OkeOke.SDK.chs2py.ConvertToAcr(singerName),
                     Version = -1,
                  };
               }
               else
               {
                  singer = OkeDBHelper.CloneEntity(singer) as Singer;
               }

               addedSingers.Add(singer);
               NewSingers4NoImporterPlugin[singerName] = singer;
            }            
         }
         ktv.SingerID = singer.ID;

         switch (audioSettingName)
         {
            case "LEFTMTV":
            case "LEFT":
               ktv.AidAcc = (int)OkeOke.Common.AudioChannel.Left;
               ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Right;
               break;
            case "RIGHTMTV":
            case "RIGHT":
               ktv.AidAcc = (int)OkeOke.Common.AudioChannel.Right;
               ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Left;
               break;
            default:
               ktv.AidAcc = -3;
               ktv.AidOrg = 0;
               break;
         }
 
         //language
         switch (languageName)
         {
            case "BARAT":
            case "WEST":
               ktv.Language = "en";
               break;
            case "INDO":
            case "INDONESIA":
               ktv.Language = "id";
               break;
            case "KOREA":
               ktv.Language = "ko";
               break;
            default:
               break;
         }
          
         if (!string.IsNullOrEmpty(typeName))
         {
            KTVType type = StaticAccessor.OkeDBAccessor.FindKTVTypeByNameInMyDB(typeName);
            if (type == null)
            {
               if (!NewKTVTypes4NoImporterPlugin.TryGetValue(typeName, out type))
               {
                  type = new KTVType() { ID = Guid.NewGuid(), Name = typeName };
                  NewKTVTypes4NoImporterPlugin[typeName] = type;
                  addedKTVTypes.Add(type);
               }
            }
            ktv.Type = type.ID;
         }

         addedKTVs.Add(ktv);

         return true;
      }

      static private KTVTag CreateKTVTag(KTV ktv, int singerCount)
      {
         if (singerCount > 1)
         {
            Tag tag = null;
            if (singerCount == 2)
            {
               tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_Twosome);

            }
            else if (singerCount == 3)
            {
               tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_Threesome);
            }
            else
            {
               tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_MultipleSingers);
            }

            if (tag != null)
            {
               KTVTag tagging = new KTVTag()
               {
                  KTVID = ktv.ID.Value,
                  TagID = tag.ID,
               };
               if(StaticAccessor.OkeDBAccessor.CurrentOker != null)
                  tagging.OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID ;
               else
                  tagging.OkerID = null;
               return tagging;
            }
            else
               return null;
         }
         else
            return null;
      }

      static private Singer GetSingerByName(string name, out bool isNew, out bool isInMasterDB)
      {
         isInMasterDB = true;
         isNew = false;
         Singer singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.Database, name);
         if (singer != null)
            return singer;
         
         isNew = true;
         singer = StaticAccessor.OkeDBAccessor.FindSingerByName(StaticAccessor.OkeDBAccessor.MasterDatabase, name);

         if (singer != null)
            return OkeOke.Common.OkeDBHelper.CloneEntity(singer) as Singer;

         singer = new Singer()
         {
            ID = Guid.NewGuid(),
            Name = name,
            Acronym = OkeOke.SDK.chs2py.ConvertToAcr(name),
            Version = -1,
         };
         isInMasterDB = false;
         return singer;
      }

      /// <summary>
      /// adjust org and acc based on the number of audio tracks, and current org, acc setting
      /// </summary>
      /// <param name="ktv"></param>
      static public void AdjustKTVAudioSetting(KTV ktv, out bool changeMade)
      {
         changeMade = false;

         if (!string.IsNullOrEmpty(ktv.AudioTracks) &&
            ktv.AudioTrackNum.HasValue && ktv.AidAcc.HasValue && ktv.AidOrg.HasValue)
         {
            string[] tracks = ktv.AudioTracks.Split(',');
            if (tracks.Length == ktv.AudioTrackNum)
            {
               //from Hua Zhong
               //21：Ftracksnum=2 fmtvorvcd=0 
               // track1 = 原唱， track2 = 伴唱

               //12：Ftracksnum=2 fmtvorvcd=1
               // track1 = 伴唱， track2 = 原唱

               //21：Ftracksnum=1 fmtvorvcd=0
               //左=伴唱，右=原唱

               //12：Ftracksnum=1 fmtvorvcd=1
               //左=原唱，右=伴唱

               if (ktv.AudioTrackNum == 1 &&
                  (ktv.AidAcc.Value >= 0 ||
                  ktv.AidOrg.Value >= 0))
               {
                  if (ktv.AidOrg < ktv.AidAcc)
                  {
                     ktv.AidOrg = (int)ZMPlayer.AudioChannel.Right;
                     ktv.AidAcc = (int)ZMPlayer.AudioChannel.Left;
                  }
                  else
                  {
                     ktv.AidOrg = (int)ZMPlayer.AudioChannel.Left;
                     ktv.AidAcc = (int)ZMPlayer.AudioChannel.Right;
                  }
               }
               else if (ktv.AudioTrackNum > 1 &&
                  (ktv.AidAcc.Value < 0 ||
                  ktv.AidOrg.Value < 0))
               {
                  List<int> trackIDs = new List<int>();
                  foreach (string s in tracks)
                  {
                     int id;
                     if (int.TryParse(s, out id))
                        trackIDs.Add(id);
                  }

                  if (trackIDs.Count > 1)
                  {
                     trackIDs.Sort();
                     if (ktv.AidOrg < ktv.AidAcc) //right: -2, left: -1
                     {
                        ktv.AidOrg = trackIDs[0];
                        ktv.AidAcc = trackIDs[1];
                     }
                     else
                     {
                        ktv.AidOrg = trackIDs[1];
                        ktv.AidAcc = trackIDs[0];
                     }
                  }
               }
            }
         }
         else
         {
            if (ktv.AudioTrackNum.HasValue && ktv.AudioTrackNum.Value == 1 &&
               ktv.AidAcc.HasValue && ktv.AidOrg.HasValue)
            {
               if (ktv.AidAcc.Value >= 0 ||
                  ktv.AidOrg.Value >= 0)
               {
                  ktv.AudioTrackNum = 2;
                  if (ktv.AidAcc == ktv.AidOrg)
                  {
                     if (ktv.AidAcc == 0)
                        ktv.AidOrg = 1;
                     else
                        ktv.AidOrg = 0;
                  }

                  //old behavior
                  //if (ktv.AidAcc.Value == 1)
                  //{
                  //   ktv.AidAcc = (int)OkeOke.Common.AudioChannel.Left;
                  //   ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Right;
                  //}
                  //else
                  //{
                  //   ktv.AidAcc = (int)OkeOke.Common.AudioChannel.Right;
                  //   ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Left;
                  //}

                  ktv.Version = -1;
                  changeMade = true;
               }
            }
            else if (ktv.AudioTrackNum.HasValue && ktv.AudioTrackNum.Value == 2 &&
               ktv.AidAcc.HasValue && ktv.AidOrg.HasValue)
            {
               if (ktv.AidAcc.Value < 0 ||
                  ktv.AidOrg.Value < 0)
               {
                  ktv.AudioTrackNum = 1;
                  if (ktv.AidAcc == ktv.AidOrg)
                  {
                     if (ktv.AidAcc == (int)OkeOke.Common.AudioChannel.Right)
                        ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Left;
                     else
                        ktv.AidOrg = (int)OkeOke.Common.AudioChannel.Right;
                  }

                  //old behavior
                  //if (ktv.AidAcc.Value == (int)OkeOke.Common.AudioChannel.Left)
                  //{
                  //   ktv.AidAcc = 1;
                  //   ktv.AidOrg = 0;
                  //}
                  //else
                  //{
                  //   ktv.AidAcc = 0;
                  //   ktv.AidOrg = 1;
                  //}

                  ktv.Version = -1;
                  changeMade = true;
               }
            }
         }
      }
   }
}