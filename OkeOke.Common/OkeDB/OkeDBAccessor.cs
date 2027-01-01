using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data.SqlServerCe;
using System.Data.Linq;
using System.Diagnostics;
using OkeOke.Common.Data;
using System.Data.Linq.SqlClient;
using System.ComponentModel;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;
using System.IO;
using System.IO.Packaging;
using Ionic.Zip;
using System.Data.SqlClient;
using System.Data;
using System.Threading;

namespace OkeOke.Common
{
    public delegate void TagChangedHandler(object sender, EventArgs e);

    public partial class OkeDBAccessor : INotifyPropertyChanged, IDisposable
    {
       #region events
       public event EventHandler DatabaseRebuilt;

       public event EventHandler TagChanged;

       public event EventHandler KTVAddedRemoved;

       public event EventHandler SingerAddedRemoved;

       public event EventHandler MediaClipAddedRemoved;

       public event EventHandler MyPerformanceAddedRemoved;

       public event EventHandler KTVTypeAddedRemoved;

       public event EventHandler LanguageAddedRemoved; 
       #endregion

       #region properties/fields
       public OkeDB Database { get; set; }

       public OkeDB MasterDatabase { get; set; }

       public Oker CurrentOker
       {
          get { return _currentOker; }
          set
          {
             _currentOker = value;
             _tagMyFavoriteExammed = false;
             //Force to update TagMyFavorite
             var t = this.TagMyFavorite;

             TriggerTagChangedEvent();
             OnPropertyChanged("CurrentOker");

             BuildMyFavoriteSingerCache();
             BuildMyFavoriteKTVCache();
             BuildMyFavoriteMediaClipCache();
             BuildMyFavoriteMyPerformanceCache();

             RefreshSearchHistories();
          }
       }private Oker _currentOker; 
       
       ///// <summary>
       ///// Lock used to avoid modifying master db when adding ktv is under the way
       ///// </summary>
       public ReaderWriterLockSlim MasterDBLock = new ReaderWriterLockSlim();

       public bool UseMyOkeDBSingerCache { get; set; }
       public bool UseMasterDBSingerCache { get; set; }
       private Dictionary<string, Singer> _singerByNameCacheMyOkeDB = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);
       private Dictionary<string, Singer> _singerByNameCacheMasterDB = new Dictionary<string, Singer>(StringComparer.InvariantCultureIgnoreCase);
       private Dictionary<Guid, Singer> _singerByIDCacheMyOkeDB = new Dictionary<Guid, Singer>();
       private Dictionary<Guid, Singer> _singerByIDCacheMasterDB = new Dictionary<Guid, Singer>();

       public bool UseMyOkeDBKTVTypeCache { get; set; }
       public bool UseMasterDBKTVTypeCache { get; set; }
       private Dictionary<Guid, KTVType> _ktvTypeByIDCacheMyOkeDB = new Dictionary<Guid, KTVType>();
       private Dictionary<Guid, KTVType> _ktvTypeByIDCacheMasterDB = new Dictionary<Guid, KTVType>();
       private Dictionary<string, KTVType> _ktvTypeByNameCacheMyOkeDB = new Dictionary<string, KTVType>();
       private Dictionary<string, KTVType> _ktvTypeByNameCacheMasterOkeDB = new Dictionary<string, KTVType>();

       public bool UseMyOkeDBKTVCache { get; set; }
       public bool UseMasterDBKTVCache { get; set; }
       private Dictionary<Guid, List<KTV>> _ktvByIDCacheMyOkeDB = new Dictionary<Guid, List<KTV>>();
       private Dictionary<Guid, List<KTV>> _ktvByIDCacheMasterDB = new Dictionary<Guid, List<KTV>>();

       //private Synchronizer _synchronizer;// = new Synchronizer();

       public string MyDBConnectionString { get; private set; }

       public string MasterDBConnectionString { get; private set; }

       private object _dbUpdateLock = "";
       public Dictionary<Guid, DBUpdate> DBUpdates { get; set; }

       public Dictionary<Guid, List<Guid>> SongWithMultiSingerMapping;

       #endregion

       public OkeDBAccessor(string myDatabase, string masterDatabase)
       {
          if (!string.IsNullOrEmpty(myDatabase))
             MyDBConnectionString = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(myDatabase).Replace("'", "''"));
          if (!string.IsNullOrEmpty(masterDatabase))
             MasterDBConnectionString = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(masterDatabase).Replace("'", "''"));

          if (!string.IsNullOrEmpty(myDatabase) && System.IO.File.Exists(myDatabase))
          {
             try
             {
                Database = new OkeDB(MyDBConnectionString);

                if (Database.Singer.Where(s => s.ID == OkeDBHelper.UnknowSingerID).Count() == 0)
                {
                   Database.Singer.InsertOnSubmit(new Singer()
                  {
                     Name = string.Empty,
                     Acronym = string.Empty,
                     ID = OkeDBHelper.UnknowSingerID,
                  });
                }
                Database.SubmitChanges();
             }
             catch { }
          }
          else
          {
             Database = null;
          }

          if (!string.IsNullOrEmpty(masterDatabase) && System.IO.File.Exists(masterDatabase))
          {
             MasterDatabase = new OkeDB(MasterDBConnectionString);
          }
          else
          {
             MasterDatabase = null;
          }

          DBUpdates = new Dictionary<Guid, DBUpdate>();
       }

       public OkeDBAccessor(SqlCeConnection connection)
       {
          Database = new OkeDB(connection);

          MasterDatabase = null;
       }

       public OkeDBAccessor(string connectionString)
       {
          Database = new OkeDB(connectionString);

          MasterDatabase = null;
       }

       static OkeDBAccessor()
       {
          Q_FindSingerByID = CompiledQuery.Compile<OkeDB, Guid, Singer>((OkeDB database, Guid id) => database.Singer.FirstOrDefault(s => s.ID == id));

          Q_FindSingerByName = CompiledQuery.Compile<OkeDB, string, Singer>((OkeDB database, string name) => database.Singer.FirstOrDefault(s => SqlMethods.Like(s.Name, name)));

          Q_FindSingersByName = CompiledQuery.Compile<OkeDB, string, IEnumerable<Singer>>((OkeDB database, string name) => database.Singer.Where(s => SqlMethods.Like(s.Name, name)));
          
          Q_FindKTVsByID = CompiledQuery.Compile<OkeDB, Guid, IEnumerable<KTV>>((OkeDB database, Guid id) => database.KTV.Where(k => k.ID == id));

          Q_FindKTVsBy1Filter = CompiledQuery.Compile<OkeDB, string, IEnumerable<KTV>>((OkeDB database, string filter) =>
             (from ktv in database.KTV
              where SqlMethods.Like(ktv.SongAcronym, filter) || SqlMethods.Like(ktv.SongName, filter)
              select ktv));

          Q_FindKTVsBy2Filters = CompiledQuery.Compile<OkeDB, string, string, IEnumerable<KTV>>((OkeDB database, string filter1, string filter2) =>
             (from ktv in database.KTV
              where (SqlMethods.Like(ktv.SongAcronym, filter1) || SqlMethods.Like(ktv.SongName, filter1)) &&
               (SqlMethods.Like(ktv.SongAcronym, filter2) || SqlMethods.Like(ktv.SongName, filter2))
              select ktv));
       }

       public static Func<OkeDB, Guid, Singer> Q_FindSingerByID { get; private set; }

       public static Func<OkeDB, string, Singer> Q_FindSingerByName { get; private set; }

       public static Func<OkeDB, string, IEnumerable<Singer>> Q_FindSingersByName { get; private set; }

       public static Func<OkeDB, Guid, IEnumerable<KTV>> Q_FindKTVsByID { get; private set; }

       public static Func<OkeDB, string, IEnumerable<KTV>> Q_FindKTVsBy1Filter { get; private set; }

       public static Func<OkeDB, string, string, IEnumerable<KTV>> Q_FindKTVsBy2Filters { get; private set; }

       public void Dispose()
       {
          try
          {
             if (Database != null)
             {
                Database.Connection.Close();
                Database.Dispose();
                Database = null;
             }
             if (MasterDatabase != null)
             {
                MasterDatabase.Connection.Close();
                MasterDatabase.Dispose();
                MasterDatabase = null;
             }
          }
          catch { }

          //if (_synchronizer != null)
          //   _synchronizer.Dispose();
       }

       public void ChangeMasterOkeDB(string masterDatabase)
       {
          if (System.IO.File.Exists(masterDatabase))
          {
             MasterDatabase = new OkeDB(string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(masterDatabase).Replace("'", "''")));
          }
          else
          {
             MasterDatabase = null;
          }
       }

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
                   currentDispatcher.BeginInvoke(handler, this, new PropertyChangedEventArgs(name));
                   return;
                }
             }

             handler(this, new PropertyChangedEventArgs(name));
          }
       }

       #endregion

       public void TriggerDatabaseRebuiltdEvent()
       {
          if (DatabaseRebuilt != null)
             DatabaseRebuilt(this, null);
       }

       public void TriggerTagChangedEvent()
       {
          if (TagChanged != null)
             TagChanged(this, null);
       }

       public void TriggerKTVAddedRemovedEvent()
       {
          if (KTVAddedRemoved != null)
             KTVAddedRemoved(this, null);
       }

       public void TriggerSingerAddedRemovedEvent()
       {
          if (SingerAddedRemoved != null)
             SingerAddedRemoved(this, null);
       }

       public void TriggerMediaClipAddedRemovedEvent()
       {
          if (MediaClipAddedRemoved != null)
             MediaClipAddedRemoved(this, null);
       }

       public void TriggerMyPerformanceAddedRemovedEvent()
       {
          if (MyPerformanceAddedRemoved != null)
             MyPerformanceAddedRemoved(this, null);
       }

       public void TriggerLanguageAddedRemovedEvent()
       {
          if (LanguageAddedRemoved != null)
             LanguageAddedRemoved(this, null);
       }

       public void TriggerKTVTypeAddedRemovedEvent()
       {
          if (KTVTypeAddedRemoved != null)
             KTVTypeAddedRemoved(this, null);
       }

       /// <summary>
       /// Find KTVs based on provided filters and tags
       /// </summary>
       /// <param name="ktvCollection">collection of ktv to start searching with</param>
       /// <param name="ktvNameFilters">filters on ktv name and acronym</param>
       /// <param name="singerNameFilters">filters on singer name and acronym</param>
       /// <param name="ktvTags">selected ktv tags</param>
       /// <param name="singerTags">selected singer tags</param>
       /// <returns>(ktv(ktvNameFilters) Intersect ktv(ktvTags)) Union ktv(singer(singerNameFilters) Union singer(singerTags))</returns>
       public List<KTV> FindKTVs(
           IEnumerable<KTV> ktvCollection,
           List<string> ktvNameFilters,
           List<Tag> ktvTags,
           KTVType ktvType,
           List<string> singerNameFilters,
           List<Tag> singerTags,
           int singerType,
           QuickSearchOption searchOption,
           int maxResultNum,
          out int allResultCount)
       {
          //return FindKTVs(ktvCollection, ktvNameFilters, ktvTags, ktvType, singerNameFilters, singerTags, singerType, null, searchOption, false, false, maxResultNum, null);
          return FindKTVs(ktvCollection, ktvNameFilters, ktvTags, ktvType, singerTags, singerType, null, null, searchOption, null, false, maxResultNum, null, out allResultCount);
       }

       /// <summary>
       /// Find KTVs based on provided filters and tags
       /// </summary>
       /// <param name="ktvCollection">collection of ktv to start searching with</param>
       /// <param name="ktvNameFilters">filters on ktv name and acronym</param>
       /// <param name="singerNameFilters">filters on singer name and acronym</param>
       /// <param name="ktvTags">selected ktv tags</param>
       /// <param name="singerTags">selected singer tags</param>
       /// <returns>(ktv(ktvNameFilters) Intersect ktv(ktvTags)) Union ktv(singer(singerNameFilters) Union singer(singerTags))</returns>
       #region FindKTVs_old
       public List<KTV> FindKTVs_old(
           IEnumerable<KTV> ktvCollection,
           List<string> ktvNameFilters,
           List<Tag> ktvTags,
           KTVType ktvType,
           List<string> singerNameFilters,
           List<Tag> singerTags,
           int singerType,
           string language,
           QuickSearchOption searchOption,
           bool skipSingerSearch,
           bool orderbyDateCreated,
           int maxResultNum,
          string wholeSearchString)
       {
          throw new NotImplementedException();
       }
       //   lock (this)
       //   {
       //      Stopwatch watch = new Stopwatch();
       //      watch.Start();
       //      Debug.WriteLine("Starting searching for KTV with Singer Option");

       //      List<KTV> results = null;

       //      if (ktvNameFilters.Count == 0 && singerNameFilters.Count == 0)
       //         return new List<KTV>();

       //      #region filter result by language
       //      if (!string.IsNullOrEmpty(language))
       //      {
       //         language = language.ToLowerInvariant();

       //         if (ktvCollection is System.Data.Linq.Table<KTV>)
       //         {
       //            if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
       //            {
       //               ktvCollection = Database.KTV.Where(k => SqlMethods.Like(k.Language, language) || SqlMethods.Like(k.Language, "en"));
       //            }
       //            else
       //            {
       //               ktvCollection = Database.KTV.Where(k => SqlMethods.Like(k.Language, language));
       //            }
       //         }
       //         else
       //         {
       //            if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
       //            {
       //               ktvCollection = ktvCollection.Where(k => k.Language.ToLowerInvariant() == language || k.Language.ToLowerInvariant() == "en");
       //            }
       //            else
       //            {
       //               ktvCollection = ktvCollection.Where(k => k.Language.ToLowerInvariant() == language);
       //            }
       //         }
       //      }
       //      #endregion

       //      if (ktvNameFilters.Count == 1 && string.Equals(ktvNameFilters[0], "*") &&
       //          singerNameFilters.Count == 1 && string.Equals(singerNameFilters[0], "*") &&
       //          ktvTags.Count == 0 &&
       //          singerTags.Count == 0 &&
       //          ktvType == null &&
       //          singerType == OkeDBHelper.AllSingerType.Value)
       //      {
       //         if (orderbyDateCreated)
       //            results = ktvCollection.OrderByDescending(k => k.DateCreated).Take(maxResultNum).ToList();
       //         else
       //            results = ktvCollection.OrderByDescending(k => k.HitCount).Take(maxResultNum).ToList();
       //      }
       //      else
       //      {
       //         if (!skipSingerSearch &&
       //            !(singerTags == null || (singerTags != null && singerTags.Count == 0)))
       //         {
       //            #region find results from matched singer
       //            List<Singer> singerResults = FindSingers(Database.Singer, new List<string>(new string[] { "*" }), singerTags, singerType, searchOption, int.MaxValue);

       //            List<KTV> resultsFromSingers = new List<KTV>();

       //            foreach (Singer singer in singerResults)
       //            {
       //               List<string> filters = new List<string>();
       //               foreach (string f in ktvNameFilters)
       //               {
       //                  if (f == "*")
       //                  {
       //                     filters.Add(f);
       //                     continue;
       //                  }

       //                  if (MatchFilter(singer.Name, f, QuickSearchOption.MatchAnySubstring)) //searchOption))
       //                  {
       //                     continue;
       //                  }

       //                  if (MatchFilter(singer.Acronym, f, QuickSearchOption.MatchAnySubstring)) //searchOption))
       //                  {
       //                     continue;
       //                  }

       //                  filters.Add(f);
       //               }

       //               if (filters.Count == 0)
       //                  filters.Add("*");

       //               resultsFromSingers.AddRange(
       //                  FindKTVs((from k in Database.KTV where k.SingerID != null && k.SingerID.Value == singer.ID select k).ToList(),
       //                    filters, ktvTags, ktvType, singerType, searchOption, maxResultNum, wholeSearchString));
       //                 //singer.KTV.ToList()

       //               if (resultsFromSingers.Count >= maxResultNum)
       //               {
       //                  results = resultsFromSingers;
       //                  Debug.WriteLine(string.Format("Search KTV with Singer Option finished in {0}ms.", watch.ElapsedMilliseconds));
       //                  return results;
       //               }
       //            }
       //            #endregion

       //            results = resultsFromSingers;
       //            Debug.WriteLine(string.Format("Search KTV with Singer Option finished in {0}ms.", watch.ElapsedMilliseconds));
       //            return results;
       //         }
       //         else
       //         {
       //            results = FindKTVs(ktvCollection, ktvNameFilters, ktvTags, ktvType, singerType, searchOption, maxResultNum, wholeSearchString);

       //            if (results.Count >= maxResultNum)
       //            {
       //               Debug.WriteLine(string.Format("Search KTV with Singer Option finished in {0}ms.", watch.ElapsedMilliseconds));
       //               return results;
       //            }

       //            //ktv for singers matching name filters should fit tag and type settings as well
       //            if (ktvTags.Count > 0 || ktvType != null)
       //               return results;
       //         }

       //         if (orderbyDateCreated)
       //            results = results.OrderByDescending(k => k.DateCreated).Take(maxResultNum).ToList();
       //         else
       //            results = results.OrderByDescending(k => k.HitCount).Take(maxResultNum).ToList();
       //      }

       //      if (results.Count < maxResultNum &&
       //         !string.IsNullOrEmpty(language))
       //         return results;

       //      if (results.Count < maxResultNum &&
       //          ktvNameFilters.Count >= 1 &&
       //         !skipSingerSearch)
       //      {
       //         IEnumerable<KTV> ktvs = ktvCollection;
       //         #region filter by ktvTags
       //         if (ktvTags.Count > 0)
       //         {
       //            foreach (Tag tag in ktvTags)
       //            {
       //               //IEnumerable<Guid> ktvIDs = from tagging in tag.KTVTag select tagging.KTVID;
       //               List<Guid> ktvIDs = (from tagging in Database.KTVTag
       //                                          where tagging.TagID == tag.ID
       //                                          select tagging.KTVID).ToList();
       //               if (ktvIDs.Count > 0)
       //               {
       //                  ktvs = from k in ktvs
       //                         where k.ID != null && ktvIDs.Contains(k.ID.Value)
       //                         select k;
       //               }
       //               else
       //               {
       //                  ktvs = new List<KTV>();
       //               }
       //            }
       //         }
       //         #endregion

       //         #region filter by ktvType
       //         if (ktvType != null)
       //         {
       //            ktvs = from k in ktvs
       //                   where k.Type != null && k.Type.Value == ktvType.ID
       //                   select k;
       //         }
       //         #endregion

       //         #region filter by singerTags
       //         if (singerTags.Count > 0)
       //         {
       //            foreach (Tag tag in singerTags)
       //            {
       //               IEnumerable<Guid> singerIDs = from tagging in tag.SingerTag select tagging.SingerID;
       //               ktvs = from k in ktvs
       //                      where k.SingerID != null && singerIDs.Contains(k.SingerID.Value)
       //                      select k;
       //            }
       //         }
       //         #endregion

       //         #region filter by singerType
       //         if (singerType != 0)
       //         {
       //            ktvs = from k in ktvs
       //                   where k.Singer != null && k.Singer.Type != null && k.Singer.Type.Value == singerType
       //                   select k;
       //         }
       //         #endregion

       //         int maxNum = maxResultNum - results.Count;
       //         ktvNameFilters = (from f in ktvNameFilters select f.ToUpperInvariant()).ToList();
       //         List<KTV> resultsFromAll = new List<KTV>();
       //         if (ktvNameFilters.Count == 1)
       //         {
       //            #region singer match, song match has being done previously
       //            List<Singer> singerResults = FindSingers(Database.Singer, ktvNameFilters, singerTags, singerType, searchOption, int.MaxValue);

       //            List<KTV> resultsFromSingers = new List<KTV>();

       //            foreach (Singer singer in singerResults)
       //            {
       //               resultsFromSingers.AddRange((from k in Database.KTV
       //                                            where k.SingerID != null && k.SingerID.Value == singer.ID
       //                                            select k).ToList());// singer.KTV

       //               if (resultsFromSingers.Count >= maxNum)
       //               {
       //                  break;
       //               }
       //            }
       //            resultsFromAll = resultsFromSingers;
       //            #endregion
       //         }
       //         else
       //         {
       //            #region song match or singer match
       //            List<Singer> singerResults = FindSingers(Database.Singer, new List<string>(new string[] { "*" }), singerTags, singerType, searchOption, int.MaxValue);

       //            bool nothingFound = false;
       //            Dictionary<string, List<KTV>> ktvMatches = new Dictionary<string, List<KTV>>();
       //            Dictionary<string, List<Singer>> singerMatches = new Dictionary<string, List<Singer>>();
       //            foreach (string filter in ktvNameFilters)
       //            {
       //               List<KTV> ktvlist = (from k in ktvs
       //                                    where MatchFilter(k.SongName, filter, searchOption) ||
       //                                      MatchFilter(k.SongAcronym, filter, searchOption)
       //                                    select k).ToList();

       //               List<Singer> singerlist = (from s in singerResults
       //                                          where MatchFilter(s.Name, filter, searchOption) ||
       //                                            MatchFilter(s.Acronym, filter, searchOption) ||
       //                                            MatchFilter(s.Alias, filter, searchOption)
       //                                          select s).ToList();

       //               if (ktvlist.Count == 0 && singerlist.Count == 0)
       //               {
       //                  nothingFound = true;
       //                  break;
       //               }

       //               ktvMatches[filter] = ktvlist;
       //               singerMatches[filter] = singerlist;
       //            }

       //            //merge
       //            if (!nothingFound)
       //            {
       //               List<KTV> mergedKTVMatches = new List<KTV>();
       //               List<KTV> allMatchKTVs = null;
       //               List<Singer> allMatchSingers = null;
       //               foreach (var list in ktvMatches.Values)
       //               {
       //                  if (allMatchKTVs == null)
       //                     allMatchKTVs = list;
       //                  else
       //                     allMatchKTVs = allMatchKTVs.Intersect(list).ToList();
       //               }
       //               mergedKTVMatches.AddRange(allMatchKTVs);

       //               foreach (var list in singerMatches.Values)
       //               {
       //                  if (allMatchSingers == null)
       //                     allMatchSingers = list;
       //                  else
       //                     allMatchSingers = allMatchSingers.Intersect(list).ToList();
       //               }
       //               foreach (Singer singer in allMatchSingers)
       //               {
       //                  mergedKTVMatches.AddRange(from k in Database.KTV where k.SingerID != null && k.SingerID.Value == singer.ID select k);
       //               }

       //               foreach (string filter in ktvNameFilters)
       //               {
       //                  if (singerMatches[filter].Count == 0)
       //                     continue;

       //                  Dictionary<Guid, bool> singerIDs = (from s in singerMatches[filter]
       //                                                      select s.ID).ToDictionary(x => x, x => true);
       //                  List<KTV> mergedKTVs = null;
       //                  foreach (string f in ktvNameFilters)
       //                  {
       //                     if (f == filter)
       //                        continue;

       //                     if (mergedKTVs == null)
       //                     {
       //                        mergedKTVs = ktvMatches[f];
       //                     }
       //                     else
       //                     {
       //                        mergedKTVs = mergedKTVs.Intersect(ktvMatches[f]).ToList();
       //                        if (mergedKTVs.Count == 0)
       //                           break;
       //                     }
       //                  }
       //                  if (mergedKTVs.Count > 0)
       //                  {
       //                     mergedKTVs = (from k in mergedKTVs
       //                                   where k.SingerID != null && singerIDs.ContainsKey(k.SingerID.Value)
       //                                   select k).ToList();
       //                     mergedKTVMatches.AddRange(mergedKTVs);
       //                  }
       //               }

       //               //List<KTV> mergedKTVMatches = null;
       //               //List<Singer> mergedSingerMatches = null;
       //               //Dictionary<Guid, bool> mergedSingerIDs = null;
       //               //List<string> orderedFilters = (from f in ktvNameFilters
       //               //                               orderby singerMatches[f].Count
       //               //                               select f).ToList();
       //               //foreach (string filter in orderedFilters)
       //               //{
       //               //   //List<KTV> ktvFromSingers = new List<KTV>();
       //               //   //singerMatches[filter].ForEach(s => ktvFromSingers.AddRange(s.KTV.ToList()));
       //               //   //List<KTV> combined = ktvMatches[filter].Union(ktvFromSingers).ToList();
       //               //   if (mergedKTVMatches == null)
       //               //   {
       //               //      mergedKTVMatches = ktvMatches[filter];
       //               //      mergedSingerMatches = singerMatches[filter];
       //               //      mergedSingerIDs = (from s in mergedSingerMatches
       //               //                         select s.ID).ToDictionary(x => x, x => true);
       //               //   }
       //               //   else
       //               //   {
       //               //      List<KTV> m1 = mergedKTVMatches.Intersect(ktvMatches[filter]).ToList();
       //               //      List<KTV> m2 = (from k in ktvMatches[filter]
       //               //                      where mergedSingerIDs.ContainsKey(k.SingerID.Value)
       //               //                      select k).ToList();
       //               //      mergedKTVMatches = m1.Union(m2).ToList();

       //               //      mergedSingerMatches = mergedSingerMatches.Intersect(singerMatches[filter]).ToList();
       //               //      mergedSingerIDs = (from s in mergedSingerMatches
       //               //                         select s.ID).ToDictionary(x => x, x => true);
       //               //   }
       //               //   if (mergedKTVMatches.Count == 0 &&
       //               //      mergedSingerMatches.Count == 0)
       //               //      break;
       //               //}
       //               //if (mergedSingerMatches.Count > 0)
       //               //{
       //               //   foreach (Singer singer in mergedSingerMatches)
       //               //   {
       //               //      mergedKTVMatches = mergedKTVMatches.Union(singer.KTV.ToList()).ToList();
       //               //   }
       //               //}
       //               resultsFromAll = mergedKTVMatches;
       //            }
       //            #endregion
       //            #region song match or singer match - old
       //            //foreach (KTV ktv in ktvs)
       //            //{
       //            //   bool match = true;
       //            //   foreach (string filter in ktvNameFilters)
       //            //   {
       //            //      //if ( (ktv.SongName == null || !ktv.SongName.ToUpperInvariant().Contains(filter)) &&
       //            //      //     (ktv.SongAcronym == null || !ktv.SongAcronym.ToUpperInvariant().Contains(filter)) &&
       //            //      //     (ktv.Singer.Name == null || !ktv.Singer.Name.ToUpperInvariant().Contains(filter)) &&
       //            //      //     (ktv.Singer.Acronym == null || !ktv.Singer.Acronym.ToUpperInvariant().Contains(filter)))
       //            //      if (!MatchFilter(ktv.SongName, filter, searchOption) &&
       //            //          !MatchFilter(ktv.SongAcronym, filter, searchOption) &&
       //            //           ktv.Singer != null && (!MatchFilter(ktv.Singer.Name, filter, searchOption) &&
       //            //          !MatchFilter(ktv.Singer.Acronym, filter, searchOption)))
       //            //      {
       //            //         match = false;
       //            //         break;
       //            //      }
       //            //   }
       //            //   if (match)
       //            //   {
       //            //      resultsFromAll.Add(ktv);
       //            //      if (resultsFromAll.Count >= maxNum)
       //            //         break;
       //            //   }
       //            //}
       //            #endregion
       //         }
       //         results = results.Union(resultsFromAll).ToList();
       //      }

       //      Debug.WriteLine(string.Format("Search KTV with Singer Option finished in {0}ms.", watch.ElapsedMilliseconds));

       //      if (orderbyDateCreated)
       //         return results.OrderByDescending(k => k.DateCreated).ToList();
       //      else
       //         return results.OrderByDescending(k => k.HitCount).ToList();
       //   }
       //} 
       #endregion

       /// <summary>
       /// Find KTVs based on provided filters and tags
       /// </summary>
       /// <param name="ktvCollection">collection of ktv to start searching with</param>
       /// <param name="ktvNameFilters">filters on ktv name and acronym</param>
       /// <param name="singerNameFilters">filters on singer name and acronym</param>
       /// <param name="ktvTags">selected ktv tags</param>
       /// <param name="singerTags">selected singer tags</param>
       /// <returns>(ktv(ktvNameFilters) Intersect ktv(ktvTags)) Union ktv(singer(singerNameFilters) Union singer(singerTags))</returns>
       public List<KTV> FindKTVs(
           IEnumerable<KTV> ktvCollection,
           List<string> filters,
           List<Tag> ktvTags,
           KTVType ktvType,
           List<Tag> singerTags,
           int singerType,
           string language,
           int? wordCount,
           QuickSearchOption searchOption,
           Singer selectedSinger,
           bool? orderbyDateCreated,
           int maxResultNum,
          string wholeSearchString,
          out int allResultCount,
          bool songOnly = false)
       {
          allResultCount = 0;
          lock (this)
          {
             maxResultNum = maxResultNum > 200 ? maxResultNum : 200;

             Stopwatch watch = new Stopwatch();
             watch.Start();
             Debug.WriteLine("Starting searching for KTV with Singer Option");

             //look for s= or singer=
             if (selectedSinger == null && filters != null && filters.Count > 1 &&
                (filters[0].Equals("s=", StringComparison.InvariantCultureIgnoreCase) || filters[0].Equals("singer=", StringComparison.InvariantCultureIgnoreCase)))
             {
                string singerName = filters[1].Trim('"');
                selectedSinger = FindSingerByName(Database, singerName);
                filters = filters.Skip(2).ToList();

                if (filters.Count == 0)
                   filters.Add("*");

                int index = wholeSearchString.IndexOf(singerName, StringComparison.InvariantCultureIgnoreCase);
                if (index > 0)
                {
                   wholeSearchString = wholeSearchString.Substring(index + singerName.Length);
                   if (wholeSearchString[0] == '"')
                   {
                      if (wholeSearchString.Length == 1)
                         wholeSearchString = "";
                      else
                         wholeSearchString = wholeSearchString.Substring(1).Trim();
                   }
                }
             }

             List<KTV> results = null;

             bool hasSingerFilter = (selectedSinger != null ||
                     (singerTags != null && singerTags.Count > 0));

             #region singer Filter only
             if (hasSingerFilter)
             {
                if((filters != null && filters.Count == 1 && filters[0] == "*") &&
                    (ktvTags == null || ktvTags.Count == 0) &&
                      (ktvType == null) &&
                   (singerTags == null || singerTags.Count == 0) &&
                   (singerType == OkeDBHelper.AllSingerType.Value) &&
                   (string.IsNullOrEmpty(language)) &&
                   (wordCount == null))
                {
                   results = (from k in ktvCollection where k.SingerID == selectedSinger.ID select k).ToList();
                   return results;
                }
             }
             #endregion

             //should at least have "*"
             if (filters == null || filters.Count == 0)
                return new List<KTV>();

             bool ktvFiltered = false;
             #region filter result by language -- removed, done in lucene search
             //if (!string.IsNullOrEmpty(language))
             //{
             //   ktvFiltered = true;
             //   language = language.ToLowerInvariant();

             //   if (ktvCollection is System.Data.Linq.Table<KTV>)
             //   {
             //      if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
             //      {
             //         ktvCollection = Database.KTV.Where(k => SqlMethods.Like(k.Language, language) || SqlMethods.Like(k.Language, "en"));
             //      }
             //      else
             //      {
             //         ktvCollection = Database.KTV.Where(k => SqlMethods.Like(k.Language, language));
             //      }
             //   }
             //   else
             //   {
             //      if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
             //      {
             //         ktvCollection = ktvCollection.Where(k => k.Language.ToLowerInvariant() == language || k.Language.ToLowerInvariant() == "en");
             //      }
             //      else
             //      {
             //         ktvCollection = ktvCollection.Where(k => k.Language.ToLowerInvariant() == language);
             //      }
             //   }
             //}
             #endregion

             #region filter result by ktvType  -- removed, done in lucene search
             //if (ktvType != null)
             //{
             //   ktvFiltered = true;
             //   ktvCollection = ktvCollection.Where(k => k.Type == ktvType.ID);
             //}
             #endregion

             #region filter by ktvTags
             if (ktvTags != null && ktvTags.Count > 0)
             {
                ktvFiltered = true;
                HashSet<Guid> ktvIDSet = null;
                foreach (Tag tag in ktvTags)
                {
                   HashSet<Guid> ktvIDSet1 = new HashSet<Guid>((from tagging in Database.KTVTag
                                                                where tagging.TagID == tag.ID
                                                                select tagging.KTVID));

                   if (ktvIDSet == null)
                      ktvIDSet = ktvIDSet1;
                   else
                      ktvIDSet = new HashSet<Guid>(ktvIDSet.Intersect(ktvIDSet1));

                   if (ktvIDSet.Count == 0)
                      return new List<KTV>();
                }

                if (ktvIDSet.Count > 0)
                {
                   bool noOtherFilter = (filters.Count == 1 && filters[0] == "*") &&
                      singerType == OkeDBHelper.AllSingerType.Value &&
                      string.IsNullOrEmpty(language) &&
                      !hasSingerFilter;
                   List<Guid> ktvIDs = noOtherFilter ? ktvIDSet.Take(maxResultNum).ToList() : ktvIDSet.ToList();

                   if (ktvCollection is System.Data.Linq.Table<KTV>)
                   {
                      int counter = 0;
                      List<KTV> ktvList = new List<KTV>();
                      while (counter < ktvIDs.Count)
                      {
                         List<Guid> ktvIDs1 = ktvIDs.Skip(counter).Take(500).ToList();
                         ktvList.AddRange((from k in Database.KTV
                                          where k.ID != null && ktvIDs1.Contains(k.ID.Value)
                                          select k).ToList());
                         counter += ktvIDs1.Count;
                      }
                      ktvCollection = ktvList;
                   }
                   else
                   {
                      ktvCollection = (from k in ktvCollection
                                       where k.ID != null && ktvIDs.Contains(k.ID.Value)
                                       select k).ToList();
                   }

                   Console.WriteLine("Time used after ktv tag search: {0}ms", watch.ElapsedMilliseconds);

                   if (noOtherFilter)
                   {
                      return ktvCollection.ToList();
                   }
                }

                if (ktvCollection.Count() == 0)
                   return new List<KTV>();
             }
             #endregion
             
             bool hasKTVFilter = ktvTags.Count > 0;

             #region filter by key words
             List<int> sids = null;
             Dictionary<Guid, List<int>> singerKTVDict = null;
             Dictionary<int, bool> exactMatchDict = new Dictionary<int, bool>();

             bool emptyFilter = filters.Count == 1 &&
                (filters[0] == "*" || string.Equals(filters[0], "s=", StringComparison.InvariantCultureIgnoreCase) || string.Equals(filters[0], "singer=", StringComparison.InvariantCultureIgnoreCase));

             if (!emptyFilter ||
                hasKTVFilter ||
                ktvType != null ||
                singerType != OkeDBHelper.AllSingerType.Value || 
                !string.IsNullOrEmpty(language) ||
                wordCount != null)
             {
                bool hasOtherFilter = ktvFiltered ||
                   selectedSinger != null ||
                  (singerTags != null && singerTags.Count > 0);

                int maxCount = hasOtherFilter ? int.MaxValue : maxResultNum;

                Guid? ktvTypeID = null;
                if (ktvType != null)
                   ktvTypeID = ktvType.ID;

                int? singerTypeNullable = null;
                if (singerType != OkeDBHelper.AllSingerType.Value)
                   singerTypeNullable = singerType;

                Guid? singerIDNullable = null;
                if (selectedSinger != null)
                   singerIDNullable = selectedSinger.ID;

                sids = LuceneSearchKTV.Find(new List<string>(new string[] { !string.IsNullOrEmpty(wholeSearchString) ? wholeSearchString.Trim('"', ' ') : "*" }),
                   ktvTypeID,
                   language,
                   wordCount,
                   singerTypeNullable,
                   singerIDNullable,
                   maxCount,
                   hasSingerFilter,
                   out singerKTVDict,
                   out exactMatchDict,
                   out allResultCount,
                   songOnly);

                if (filters.Count > 1 ||
                   (filters.Count == 1 && 
                   !string.Equals(!string.IsNullOrEmpty(wholeSearchString) ? wholeSearchString.Trim('"', ' ') : wholeSearchString, filters[0], StringComparison.InvariantCultureIgnoreCase)))
                {
                   
                   Dictionary<Guid, List<int>> singerKTVDict2;
                   Dictionary<int, bool> exactMatchDict2;
                   List<int> sids1 = LuceneSearchKTV.Find(filters,
                      ktvTypeID,
                      language,
                      wordCount,
                      singerTypeNullable,
                     singerIDNullable,
                      maxCount,
                      hasSingerFilter,
                      out singerKTVDict2,
                      out exactMatchDict2,
                      out allResultCount,
                      songOnly);
                   sids = sids.Union(sids1).ToList();
                   if (singerKTVDict2 != null)
                   {
                      foreach (var pair in singerKTVDict2)
                      {
                         List<int> l1 = new List<int>();
                         if (singerKTVDict.TryGetValue(pair.Key, out l1))
                            singerKTVDict[pair.Key] = pair.Value.Union(l1).ToList();
                         else
                            singerKTVDict[pair.Key] = pair.Value;
                      }
                   }
                   if (exactMatchDict2 != null)
                   {
                      foreach (var pair in exactMatchDict2)
                      {
                         if (!exactMatchDict.ContainsKey(pair.Key))
                            exactMatchDict[pair.Key] = pair.Value;
                      }
                   }

                   //merge singerKTVDict and singerKTVDict2
                   if (hasSingerFilter)
                   {
                      foreach (Guid singerID in singerKTVDict.Keys.ToList())
                      {
                         List<int> ids1 = singerKTVDict[singerID];
                         if (ids1 == null)
                            ids1 = new List<int>();
                         List<int> moreSIDs;
                         if (singerKTVDict2.TryGetValue(singerID, out moreSIDs))
                         {
                            singerKTVDict[singerID] = ids1.Union(moreSIDs).ToList();
                         }
                         else
                         {
                            singerKTVDict[singerID] = moreSIDs;
                         }
                      }
                   }
                }
                if (sids.Count == 0)
                   return new List<KTV>();
             }
             #endregion

             if (hasSingerFilter)
             {
                #region merge singer results, ktvCollection and sids
                List<Singer> singerResults = new List<Singer>();
                if (selectedSinger != null)
                {
                   singerResults.Add(selectedSinger);
                }
                else
                {
                   //singerResults = FindSingers(Database.Singer, new List<string>(new string[] { "*" }), singerTags, singerType, searchOption, int.MaxValue);
                   singerResults = FindSingersInMyDB(new List<string>(new string[] { "*" }), singerTags, null, singerType, int.MaxValue);
                }

                if (ktvCollection is System.Data.Linq.Table<KTV> && sids == null)
                {
                   sids = new List<int>();
                   foreach (Singer singer in singerResults)
                   {
                      sids.AddRange(from k in singer.KTV select k.SID);
                      if (sids.Count >= maxResultNum)
                         break;
                   }
                }
                else
                {
                   List<Guid> singerIDs = null;
                   if (singerKTVDict != null)
                      singerIDs = (from s in singerResults select s.ID).Intersect(singerKTVDict.Keys).ToList();
                   else
                      singerIDs = (from s in singerResults select s.ID).ToList();

                   if (singerIDs.Count == 0)
                      return new List<KTV>();

                   if (sids != null)
                   {
                      if (!(ktvCollection is System.Data.Linq.Table<KTV>))
                      {
                         List<int> filteredSIDs = (from k in ktvCollection
                                                   select k.SID).ToList();
                         if (sids != null)
                            sids = filteredSIDs.Intersect(sids).ToList();
                      }

                      if (sids.Count == 0)
                         return new List<KTV>();

                      //HashSet<int> sidSet = new HashSet<int>(sids);.
                      foreach (var key in singerIDs)
                      {
                         if (singerKTVDict[key] == null)
                            singerKTVDict[key] = new List<int>();

                         List<int> newList = singerKTVDict[key].Intersect(sids).ToList();
                         if (newList.Count != singerKTVDict[key].Count)
                            singerKTVDict[key] = newList;
                      }
                   }
                   else
                   {
                      if (ktvCollection is System.Data.Linq.Table<KTV>)
                      {
                         var pairs = (from k in Database.KTV
                                      where k.SingerID != null && singerIDs.Contains(k.SingerID.Value)
                                      select new { SID = k.SID, SingerID = k.SingerID.Value }).ToList();
                         sids = new List<int>(from p in pairs select p.SID);
                         singerKTVDict = new Dictionary<Guid, List<int>>();
                         foreach (var pair in pairs)
                         {
                            List<int> sidList0;
                            if (!singerKTVDict.TryGetValue(pair.SingerID, out sidList0))
                            {
                               sidList0 = new List<int>();
                               singerKTVDict[pair.SingerID] = sidList0;
                            }
                            sidList0.Add(pair.SID);
                         }
                      }
                      else
                      {
                         var pairs = (from k in ktvCollection
                                      where k.SingerID != null && singerIDs.Contains(k.SingerID.Value)
                                      select new { SID = k.SID, SingerID = k.SingerID.Value }).ToList();
                         sids = new List<int>(from p in pairs select p.SID);
                         singerKTVDict = new Dictionary<Guid, List<int>>();
                         foreach (var pair in pairs)
                         {
                            List<int> sidList0;
                            if (!singerKTVDict.TryGetValue(pair.SingerID, out sidList0))
                            {
                               sidList0 = new List<int>();
                               singerKTVDict[pair.SingerID] = sidList0;
                            }
                            sidList0.Add(pair.SID);
                         }
                      }
                   }
                                      
                   List<int> sidFromSingers = new List<int>();
                   List<int> sidList1;
                   foreach (Guid singerID in singerIDs)
                   {
                      if (singerKTVDict.TryGetValue(singerID, out sidList1))
                      {
                         sidFromSingers.AddRange(sidList1);
                      }
                   }

                   //List<int> sidFromSingers = new List<int>();
                   //foreach (Singer singer in singerResults)
                   //{
                   //   IEnumerable<int> s1 = from k in singer.KTV
                   //                         select k.SID;
                   //   sidFromSingers = sidFromSingers.Union(sids.Intersect(s1)).ToList();

                   //   if (sidFromSingers.Count > maxResultNum)
                   //      break;
                   //}

                   sids = sidFromSingers;
                }

                Debug.WriteLine(string.Format("Search KTV with Singer Option finished in {0}ms.", watch.ElapsedMilliseconds));
                #endregion
             }
             else
             {
                #region merge sids and ktvCollection
                if (ktvCollection is System.Data.Linq.Table<KTV>)
                {
                   if (sids != null)
                      sids = (sids.Take(maxResultNum)).ToList();
                }
                else
                {
                   List<int> filteredSIDs = (from k in ktvCollection
                                             select k.SID).ToList();
                   if (sids != null)
                      sids = (sids.Intersect(filteredSIDs)).ToList();
                }

                if (sids == null)
                {
                   if (orderbyDateCreated.HasValue)
                   {
                      if (orderbyDateCreated.Value)
                      {
                         sids = ((from k in ktvCollection                                  
                                  orderby k.DateCreated descending
                                  select k.SID).Take(maxResultNum)).ToList();
                      }
                      else
                      {
                         sids = ((from k in ktvCollection
                                  orderby k.HitCount descending
                                  select k.SID).Take(maxResultNum)).ToList();
                      }
                   }
                   else
                   sids = ((from k in ktvCollection
                            select k.SID).Take(maxResultNum)).ToList();
                }

                if (sids.Count == 0)
                   return new List<KTV>();
                #endregion
             }

             List<int> sidList = sids.Take(maxResultNum).ToList();
             
             #region get list of ktv from sids
             var ktvDict = Database.KTV.Where(k => sidList.Contains(k.SID)).Distinct().ToDictionary(k => k.SID, k => k);
             results = new List<KTV>();
             foreach (int sid in sidList)
             {
                KTV ktv;
                if (ktvDict.TryGetValue(sid, out ktv))
                {
                   results.Add(ktv);
                }
                else
                {
                   throw new Exception("index mismatch!");
                }
             }

             if (orderbyDateCreated.HasValue)
             {
                if (orderbyDateCreated.Value)
                {
                   results = results.OrderByDescending(k => k.DateCreated).ToList();
                }
                else
                {
                   if (exactMatchDict != null && exactMatchDict.Count > 0)
                   {
                      results = results.OrderByDescending(k =>
                         exactMatchDict.ContainsKey(k.SID) && exactMatchDict[k.SID] ?
                         ((string.Equals(k.SongName, filters[0], StringComparison.InvariantCultureIgnoreCase) ? 200000 : 100000) +
                          (k.HitCount.HasValue ? k.HitCount.Value : 0)) :
                         (k.HitCount.HasValue ? k.HitCount.Value : 0)).ToList();
                   }
                   else
                   {
                      results = results.OrderByDescending(k => k.HitCount).ToList();
                   }
                }
             }
             #endregion

             return results;
          }
       }

       /// <summary>
       /// 
       /// </summary>
       /// <param name="ktvCollection">collection of ktvs to start searching with</param>
       /// <param name="ktvNameFilters"></param>
       /// <param name="ktvTags"></param>
       /// <param name="ktvType"></param>
       /// <param name="maxResultNum"></param>
       /// <returns></returns>
       public List<KTV> FindKTVs(
           IEnumerable<KTV> ktvCollection,
           List<string> ktvNameFilters,
           List<Tag> ktvTags,
           KTVType ktvType,
           int singerType,
           QuickSearchOption searchOption,
           int maxResultNum,
          string wholeSearchString)
       {
          lock (this)
          {
             Stopwatch watch = new Stopwatch();
             watch.Start();
             Debug.WriteLine("Starting searching for KTV");

             IEnumerable<KTV> matchWholeSearchStringResults = new List<KTV>();
             if (ktvNameFilters.Count > 1 && !string.IsNullOrEmpty(wholeSearchString))
             {
                if (ktvCollection is System.Data.Linq.Table<KTV>)
                {
                   matchWholeSearchStringResults = Q_FindKTVsBy1Filter(Database, wholeSearchString);
                }
                else
                {
                   matchWholeSearchStringResults = (from ktv in ktvCollection
                                                    where MatchFilter(ktv.SongName, wholeSearchString, searchOption)
                              select ktv);
                }
             }

             IEnumerable<KTV> results = ktvCollection;//.ToList();

             //force filter names to be uppercase
             for (int i = 0; i < ktvNameFilters.Count; i++)
             {
                ktvNameFilters[i] = ktvNameFilters[i].ToUpperInvariant();
             }

             if (ktvType != null)
             {
                results = ktvType.KTV.Intersect(ktvCollection);
             }

             Debug.WriteLine(string.Format("Query marker 1: {0}ms", watch.ElapsedMilliseconds));

             if (results != null)
             {
                int filterIndexer = 1;

                ktvNameFilters = (from f in ktvNameFilters where f != "*" select f).ToList();
                if (ktvNameFilters.Count == 0 &&
                   singerType != OkeDBHelper.AllSingerType.Value)
                {
                   if (results is System.Data.Linq.Table<KTV>)
                   {
                      results = Database.KTV.Where(k => k.Singer != null && k.Singer.Type == singerType).ToList();
                   }
                   else
                   {
                      results = results.Where(k => k.Singer != null && k.Singer.Type == singerType).ToList();
                   }
                }
                else if (ktvNameFilters.Count > 0)
                {
                   if (results is System.Data.Linq.Table<KTV>)
                   {
                      #region search KTV table
                      long startTime = watch.ElapsedMilliseconds;
                      Debug.WriteLine(string.Format("Start Query A at {0}ms", startTime));

                      if (ktvNameFilters.Count == 1)
                      {
                         List<KTV> exactMatch = null;
                         if (ktvNameFilters[0].IndexOfAny(new char[] { '?', '*' }) < 0)
                         {
                            if (singerType == OkeDBHelper.AllSingerType.Value)
                               exactMatch = Database.KTV.Where(k => SqlMethods.Like(k.SongName, ktvNameFilters[0]) ||
                                  SqlMethods.Like(k.SongAcronym, ktvNameFilters[0])).ToList();
                            else
                               exactMatch = Database.KTV.Where(k => (SqlMethods.Like(k.SongName, ktvNameFilters[0]) ||
                               SqlMethods.Like(k.SongAcronym, ktvNameFilters[0])) && k.Singer != null && k.Singer.Type == singerType).ToList();
                         }
                         
                         string filter = ConvertFilterToSQLSearchString(ktvNameFilters[0], searchOption);

                         //results = (from ktv in  results as System.Data.Linq.Table<KTV>
                         //           where SqlMethods.Like(ktv.SongAcronym, filter) || SqlMethods.Like(ktv.SongName, filter)
                         //           select ktv) ;

                         results = Q_FindKTVsBy1Filter(Database, filter);

                         if (singerType != OkeDBHelper.AllSingerType.Value)
                            results = results.Where(k => k.Singer != null && k.Singer.Type == singerType).ToList();

                         if (exactMatch != null)
                         {
                            results = exactMatch.Union(results).Distinct().ToList();
                         }
                      }
                      else// if (ktvNameFilters.Count == 2)
                      {
                         string filter0 = ConvertFilterToSQLSearchString(ktvNameFilters[0], searchOption);
                         string filter1 = ConvertFilterToSQLSearchString(ktvNameFilters[1], searchOption);

                         results = Q_FindKTVsBy2Filters(Database, filter0, filter1);

                         //results = (from ktv in results as System.Data.Linq.Table<KTV>
                         //           where (SqlMethods.Like(ktv.SongAcronym, filter0) || SqlMethods.Like(ktv.SongName, filter0)) &&
                         //            (SqlMethods.Like(ktv.SongAcronym, filter1) || SqlMethods.Like(ktv.SongName, filter1))
                         //           select ktv);

                         filterIndexer = 2;

                         if (singerType != OkeDBHelper.AllSingerType.Value)
                            results = results.Where(k => k.Singer != null && k.Singer.Type == singerType).ToList();
                      }

                      Debug.WriteLine(string.Format("Query A finished in {0}ms", watch.ElapsedMilliseconds - startTime));
                      #endregion
                   }
                   else
                   {
                      #region search a collection
                      List<KTV> exactMatch = null;
                      if (ktvNameFilters[0].IndexOfAny(new char[] { '?', '*' }) < 0)
                      {
                         if (singerType == OkeDBHelper.AllSingerType.Value)
                            exactMatch = results.Where(k => string.Equals(k.SongName, ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) ||
                               string.Equals(k.SongAcronym, ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase)).ToList();
                         else
                            exactMatch = results.Where(k => (string.Equals(k.SongName, ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) ||
                              string.Equals(k.SongAcronym, ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase)) &&
                              k.Singer != null && k.Singer.Type == singerType).ToList();
                      }

                      //results = (from ktv in results
                      //           where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                      //                (ktv.SongName != null && ktv.SongName.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0)
                      //           select ktv);

                      if (singerType == OkeDBHelper.AllSingerType.Value)
                         results = (from ktv in results
                                    where MatchFilter(ktv.SongName, ktvNameFilters[0], searchOption) ||
                                        MatchFilter(ktv.SongAcronym, ktvNameFilters[0], searchOption)
                                    select ktv);
                      else
                         results = (from ktv in results
                                    where (MatchFilter(ktv.SongName, ktvNameFilters[0], searchOption) ||
                                        MatchFilter(ktv.SongAcronym, ktvNameFilters[0], searchOption)) &&
                                        ktv.Singer != null && ktv.Singer.Type == singerType
                                    select ktv);

                      if (exactMatch != null)
                      {
                         results = exactMatch.Union(results).Distinct().ToList();
                      }
                      #endregion
                   }
                }

                if (ktvTags != null && ktvTags.Count > 0)
                   results = results.ToList();

                if (ktvNameFilters.Count > filterIndexer)
                {
                   long startTime = watch.ElapsedMilliseconds;
                   Debug.WriteLine(string.Format("Start Query B at {0}ms", startTime));

                   results = results.ToList();

                   Debug.WriteLine(string.Format("Query B.1 finished in {0}ms", watch.ElapsedMilliseconds - startTime));

                   for (int i = filterIndexer; i < ktvNameFilters.Count; i++)
                   {
                      //if (ktvNameFilters[i].StartsWith("*"))
                      //{
                      //   string filter = ktvNameFilters[i].Substring(1);
                      //   results = (from ktv in results
                      //              where MatchFilter(ktv.SongAcronym, filter, searchOption) ||
                      //                  MatchFilter(ktv.SongName, filter, searchOption)
                      //              //where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                      //              //     (ktv.SongName != null && ktv.SongName.IndexOf(filter, StringComparison.InvariantCultureIgnoreCase) >= 0)
                      //              select ktv).ToList();
                      //}
                      //else
                      //{

                      if (singerType == OkeDBHelper.AllSingerType.Value)
                         results = (from ktv in results
                                    where MatchFilter(ktv.SongAcronym, ktvNameFilters[i], searchOption) ||
                                        MatchFilter(ktv.SongName, ktvNameFilters[i], searchOption)
                                    //where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(ktvNameFilters[i], StringComparison.InvariantCultureIgnoreCase) == 0) ||
                                    //     (ktv.SongName != null && ktv.SongName.IndexOf(ktvNameFilters[i], StringComparison.InvariantCultureIgnoreCase) == 0)
                                    select ktv).ToList();
                      else
                         results = (from ktv in results
                                    where (MatchFilter(ktv.SongAcronym, ktvNameFilters[i], searchOption) ||
                                        MatchFilter(ktv.SongName, ktvNameFilters[i], searchOption)) &&
                                        ktv.Singer != null && ktv.Singer.Type == singerType
                                    select ktv).ToList();
                      //}

                      if (results.Count() == 0)
                         break;
                   }

                   Debug.WriteLine(string.Format("Query B finished in {0}ms", watch.ElapsedMilliseconds - startTime));
                }


                //if (ktvNameFilters.Count == 1)
                //{
                //    if (!string.Equals(ktvNameFilters[0], "*"))
                //    {
                //        long startTime = watch.ElapsedMilliseconds;
                //        Debug.WriteLine(string.Format("Start Query at {0}ms", startTime));
                //        //handle this specially to enhance the performance
                //        if (ktvTags != null && ktvTags.Count > 0)
                //        {
                //           if (results is System.Data.Linq.Table<KTV>)
                //           {
                //              string filter = string.Format("%{0}%", ktvNameFilters[0]);
                //              results = (from ktv in results
                //                         where SqlMethods.Like(ktv.SongAcronym, filter) ||SqlMethods.Like(ktv.SongName, filter)
                //                         select ktv).ToList();
                //           }
                //           else
                //           {
                //              results = (from ktv in results
                //                         where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                //                              (ktv.SongName != null && ktv.SongName.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0)
                //                         select ktv).ToList();
                //           }
                //        }
                //        else
                //        {
                //           results = (from ktv in results
                //                      where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                //                           (ktv.SongName != null && ktv.SongName.IndexOf(ktvNameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0)
                //                      select ktv).Take(maxResultNum).ToList();
                //        }
                //        Debug.WriteLine(string.Format("Query finished in {0}ms", watch.ElapsedMilliseconds - startTime));
                //    }
                //}
                //else
                //{
                //    foreach (string nameFilter in ktvNameFilters)
                //    {
                //        if (string.Equals(nameFilter, "*"))
                //            continue;

                //        results = (from ktv in results
                //                   where (ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                //                        (ktv.SongName != null && ktv.SongName.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0)
                //                   select ktv).ToList();

                //        if (results.Count() == 0)
                //            break;
                //    }
                //}
             }

             Debug.WriteLine(string.Format("Query marker 3: {0}ms", watch.ElapsedMilliseconds));

             if (ktvTags != null && ktvTags.Count > 0)
             {
                List<KTV> result4Tags = (from tag in ktvTags
                                         from ktvTag in Database.KTVTag
                                         where ktvTag.TagID == tag.ID
                                         //from ktvTag in tag.KTVTag
                                         let k = results.FirstOrDefault((ktv) => ktv.ID == ktvTag.KTVID)
                                         where k != null
                                         select k).Take(maxResultNum).ToList();
                results = results != null ? results.Intersect(result4Tags).ToList() : result4Tags;
             }

             Debug.WriteLine(string.Format("Query marker 4: {0}ms", watch.ElapsedMilliseconds));

             results = results.OrderByDescending(k => k.HitCount).Take(maxResultNum).ToList();

             Debug.WriteLine(string.Format("Search KTV finished in {0}ms.", watch.ElapsedMilliseconds));

             return matchWholeSearchStringResults.Union(results).ToList();
          }
       }

       /// <summary>
       /// 
       /// </summary>
       /// <param name="singerCollection">collection of singers to start searching with</param>
       /// <param name="nameFilters"></param>
       /// <param name="tags"></param>
       /// <param name="type"></param>
       /// <param name="maxResultNum"></param>
       /// <returns></returns>
       public List<Singer> FindSingersInMyDB(
           List<string> filters,
           List<Tag> tags,
           int? wordCount,
           int type,
           int maxResultNum)
       {
          List<Singer> results = new List<Singer>();

          if ((filters.Count == 1 && filters[0] == "*") &&
             (tags == null || tags.Count == 0) &&
             wordCount == null &&
             type == OkeDBHelper.AllSingerType.Value)
             return Database.Singer.Take(maxResultNum).ToList();
          else if((filters.Count == 1 && filters[0] == "*") && //only with tags
             (tags != null && tags.Count != 0) &&
             wordCount == null &&
             type == OkeDBHelper.AllSingerType.Value)
          {
             return (from tag in tags
                     from singerTag in Database.SingerTag
                     where singerTag.TagID == tag.ID
                     select singerTag.Singer).ToList();
          }


          int? typeNullable = null;
          if( type != OkeDBHelper.AllSingerType.Value)
             typeNullable = type;

          List<Guid> singerIDs = LuceneSearchSinger.Find(filters, wordCount, typeNullable, maxResultNum);
          if (tags.Count == 0)
          {
             var resultMap = (from s in Database.Singer
                              where singerIDs.Contains(s.ID)
                              select s).ToDictionary(s => s.ID, s => s);
             results = new List<Singer>(singerIDs.Count);
             foreach (Guid id in singerIDs)
             {
                Singer singer;
                if(resultMap.TryGetValue(id, out singer))
                results.Add(singer);
             }
          }
          else
          {
             List<Singer> resultsFromSingerTags = (from tag in tags
                                                   from singerTag in Database.SingerTag
                                                   where singerTag.TagID == tag.ID
                                                   select singerTag.Singer).ToList();
             var resultMap = (from s in resultsFromSingerTags
                        where singerIDs.Contains(s.ID)
                              select s).ToDictionary(s => s.ID, s => s);

             results = new List<Singer>(singerIDs.Count);
             foreach (Guid id in singerIDs)
             {
                Singer singer;
                if (resultMap.TryGetValue(id, out singer))
                   results.Add(singer);
             }
          }

          return results;
       }

       /// <summary>
       /// 
       /// </summary>
       /// <param name="singerCollection">collection of singers to start searching with</param>
       /// <param name="nameFilters"></param>
       /// <param name="tags"></param>
       /// <param name="type"></param>
       /// <param name="maxResultNum"></param>
       /// <returns></returns>
       public List<Singer> FindSingers(
           IEnumerable<Singer> singerCollection,
           List<string> nameFilters,
           List<Tag> tags,
           int type,
           QuickSearchOption searchOption,
           int maxResultNum)
       {
          Stopwatch watch = new Stopwatch();
          watch.Start();
          Debug.WriteLine("Starting searching for Singer");

          //force filter names to be uppercase
          for (int i = 0; i < nameFilters.Count; i++)
          {
             nameFilters[i] = nameFilters[i].ToUpperInvariant();
          }

          //find singers fit name filter and tag
          IEnumerable<Singer> results = singerCollection;

          if (type != OkeDBHelper.AllSingerType.Value)
          {
             results = (from singer in singerCollection
                        where singer.Type != null && singer.Type.Value == type
                        select singer).ToList();
          }

          if (tags != null && tags.Count > 0)
          {
             //List<Singer> singerResults4Tags = (from tag in tags
             //                                   from singerTag in tag.SingerTag
             //                                   select singerTag.Singer).ToList();

             List<Singer> singerResults4Tags = (from tag in tags
                                                from singerTag in Database.SingerTag
                                                where singerTag.TagID == tag.ID
                                                select singerTag.Singer).ToList();

             results = results != null ? results.Intersect(singerResults4Tags).ToList() : singerResults4Tags;
          }

          if (results != null && results.Count() == 0)
          {
             Debug.WriteLine(string.Format("Search Singer finished in {0}ms.", watch.ElapsedMilliseconds));
             return results.ToList();
          }

          if (results != null)
          {
             //singer from tags
             foreach (string nameFilter in nameFilters)
             {
                if (string.Equals(nameFilter, "*"))
                   continue;

                results = (from singer in results
                           where MatchFilter(singer.Acronym, nameFilter, searchOption) ||
                               MatchFilter(singer.Name, nameFilter, searchOption) ||
                               MatchFilter(singer.Alias, nameFilter, searchOption)
                           select singer).ToList();

                if (results.Count() == 0)
                {
                   break;
                }
             }
          }

          results = results.Take(maxResultNum);

          Debug.WriteLine(string.Format("Search Singer finished in {0}ms.", watch.ElapsedMilliseconds));

          return results.ToList(); ;
       }

       /// <summary>
       /// Add a new oker, also add MyFav tag
       /// </summary>
       /// <param name="oker"></param>
       /// <returns></returns>
       public Oker AddOker(Oker oker)
       {
          oker.Active = true;
          oker.DateCreated = DateTime.Now;
          Database.Oker.InsertOnSubmit(oker);

          Database.SubmitChanges();

          Tag tag;
          
          tag = new Tag()
          {
             ID = Guid.NewGuid(),
             Culture = "en",
             Name = OkeDBHelper.N_MyFavorite,
             Oker = oker,
             Type = (int)TagType.Any, 
          };
          Database.Tag.InsertOnSubmit(tag);

          Database.SubmitChanges();

          return Database.Oker.First(o => o.ID == oker.ID);
       }

       /// <summary>
       /// Get a list of mediaclips fits the name filters and tags
       /// </summary>
       /// <param name="collection">collection of MediaClips to start searching with</param>
       /// <param name="nameFilters"></param>
       /// <param name="tags"></param>
       /// <param name="maxResultNum"></param>
       /// <returns></returns>
       public List<MediaClip> FindMediaClips(
           IEnumerable<MediaClip> collection,
           List<string> nameFilters,
           List<Tag> tags,
           QuickSearchOption searchOption,
           int maxResultNum)
       {
          Stopwatch watch = new Stopwatch();
          watch.Start();
          Debug.WriteLine("Starting searching for MediaClip");

          IEnumerable<MediaClip> results = collection;

          //force filter names to be uppercase
          for (int i = 0; i < nameFilters.Count; i++)
          {
             nameFilters[i] = nameFilters[i].ToUpperInvariant();
          }

          Debug.WriteLine(string.Format("Query marker 1: {0}ms", watch.ElapsedMilliseconds));

          if (tags != null && tags.Count > 0)
          {
             //possible exception on First call if nothing found
             List<MediaClip> result4Tags = new List<MediaClip>();
             try
             {
                result4Tags = (from tag in tags
                               //from mediaClipTag in tag.MediaClipTag
                               from mediaClipTag in Database.MediaClipTag
                               where mediaClipTag.TagID == tag.ID
                               select collection.First((mediaClip) => mediaClip.ID == mediaClipTag.MediaClipID)).ToList();
             }
             catch { }

             results = results != null ? results.Intersect(result4Tags).ToList() : result4Tags;
          }

          Debug.WriteLine(string.Format("Query marker 2: {0}ms", watch.ElapsedMilliseconds));

          //commented, .Count is time consuming call
          //if (results != null && results.Count() == 0)
          //{
          //    Debug.WriteLine(string.Format("Search KTV finished in {0}ms.", watch.ElapsedMilliseconds));
          //    return results.ToList();
          //}

          if (results != null)
          {
             if (nameFilters.Count == 1)
             {
                if (!string.Equals(nameFilters[0], "*"))
                {
                   long startTime = watch.ElapsedMilliseconds;
                   Debug.WriteLine(string.Format("Start Query at {0}ms", startTime));
                   //handle this specially to enhance the performance
                   results = (from mediaClip in results
                              where MatchFilter(mediaClip.Acronym, nameFilters[0], searchOption) ||
                                  MatchFilter(mediaClip.Name, nameFilters[0], searchOption)
                              //where mediaClip.Acronym.IndexOf(nameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0 ||
                              //     mediaClip.Name.IndexOf(nameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0
                              select mediaClip).Take(maxResultNum).ToList();
                   Debug.WriteLine(string.Format("Query finished in {0}ms", watch.ElapsedMilliseconds - startTime));
                }
             }
             else
             {
                foreach (string nameFilter in nameFilters)
                {
                   if (string.Equals(nameFilter, "*"))
                      continue;

                   results = (from mediaClip in results
                              where MatchFilter(mediaClip.Acronym, nameFilter, searchOption) ||
                                  MatchFilter(mediaClip.Name, nameFilter, searchOption)
                              //where mediaClip.Acronym.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0 ||
                              //     mediaClip.Name.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0
                              select mediaClip).ToList();

                   if (results.Count() == 0)
                      break;
                }
             }
          }

          Debug.WriteLine(string.Format("Query marker 3: {0}ms", watch.ElapsedMilliseconds));

          results = results.OrderByDescending(m => m.HitCount).Take(maxResultNum).ToList();

          Debug.WriteLine(string.Format("Search MediaClip finished in {0}ms.", watch.ElapsedMilliseconds));

          return results.ToList();
       }

       /// <summary>
       /// 
       /// </summary>
       /// <param name="ktvCollection">collection of ktvs to start searching with</param>
       /// <param name="ktvNameFilters"></param>
       /// <param name="ktvTags"></param>
       /// <param name="ktvType"></param>
       /// <param name="maxResultNum"></param>
       /// <returns></returns>
       public List<MyPerformance> FindMyPerformances(
           IEnumerable<MyPerformance> collection,
           List<string> nameFilters,
           List<Tag> tags,
           QuickSearchOption searchOption,
           int maxResultNum)
       {
          Stopwatch watch = new Stopwatch();
          watch.Start();
          Debug.WriteLine("Starting searching for MyPerformance");

          IEnumerable<MyPerformance> results = collection;//.ToList();

          //force filter names to be uppercase
          for (int i = 0; i < nameFilters.Count; i++)
          {
             nameFilters[i] = nameFilters[i].ToUpperInvariant();
          }

          Debug.WriteLine(string.Format("Query marker 1: {0}ms", watch.ElapsedMilliseconds));

          if (tags != null && tags.Count > 0)
          {
             //possible exception on First call if nothing found
             List<MyPerformance> result4Tags = new List<MyPerformance>();
             try
             {
                result4Tags = (from tag in tags
                               //from myPerformTag in tag.MyPerformanceTag
                               from myPerformTag in Database.MyPerformanceTag
                               where myPerformTag.TagID == tag.ID
                               select collection.First((myPerform) => myPerform.ID == myPerformTag.MyPerformanceID)).ToList();
             }
             catch { }

             results = results != null ? results.Intersect(result4Tags).ToList() : result4Tags;
          }

          Debug.WriteLine(string.Format("Query marker 2: {0}ms", watch.ElapsedMilliseconds));

          if (results != null)
          {
             if (nameFilters.Count == 1)
             {
                if (!string.Equals(nameFilters[0], "*"))
                {
                   long startTime = watch.ElapsedMilliseconds;
                   Debug.WriteLine(string.Format("Start Query at {0}ms", startTime));
                   //handle this specially to enhance the performance
                   results = (from myPerform in results
                              let ktv = this.Database.KTV.FirstOrDefault(k => k.ID == myPerform.KTVID)
                              where ktv != null &&
                                  (MatchFilter(ktv.SongAcronym, nameFilters[0], searchOption) || MatchFilter(ktv.SongName, nameFilters[0], searchOption))
                              //((ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(nameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                              // (ktv.SongName != null && ktv.SongName.IndexOf(nameFilters[0], StringComparison.InvariantCultureIgnoreCase) >= 0))
                              select myPerform).Take(maxResultNum).ToList();
                   Debug.WriteLine(string.Format("Query finished in {0}ms", watch.ElapsedMilliseconds - startTime));
                }
             }
             else
             {
                foreach (string nameFilter in nameFilters)
                {
                   if (string.Equals(nameFilter, "*"))
                      continue;
                   string paddedFilter = string.Format("%{0}%", nameFilter);

                   results = (from myPerform in results
                              let ktv = this.Database.KTV.FirstOrDefault(k => k.ID == myPerform.KTVID)
                              where ktv != null &&
                                  (MatchFilter(ktv.SongAcronym, nameFilter, searchOption) || MatchFilter(ktv.SongName, nameFilter, searchOption))
                              //((ktv.SongAcronym != null && ktv.SongAcronym.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0) ||
                              //(ktv.SongName != null && ktv.SongName.IndexOf(nameFilter, StringComparison.InvariantCultureIgnoreCase) >= 0))
                              select myPerform).ToList();

                   if (results.Count() == 0)
                      break;
                }
             }
          }

          Debug.WriteLine(string.Format("Query marker 3: {0}ms", watch.ElapsedMilliseconds));

          results = results.OrderByDescending(m => m.DateRecorded).Take(maxResultNum).ToList();//results.GetRange(0, maxResultNum);

          Debug.WriteLine(string.Format("Search KTV finished in {0}ms.", watch.ElapsedMilliseconds));

          return results.ToList();
       }

       private string ConvertFilterToSQLSearchString(string filter, QuickSearchOption searchOption)
       {
          if (string.IsNullOrEmpty(filter))
             return "%";

          string searchString = filter.Replace('?', '_').Replace('*', '%');
          bool exactStart = filter.StartsWith("\"");
          bool exactEnd = filter.EndsWith("\"");
          if (exactStart || exactEnd)
          {
             searchString = searchString.Trim('"');
          }

          switch (searchOption)
          {
             case QuickSearchOption.ExactMatch:
                searchString = string.Format("{0}", searchString);
                break;
             case QuickSearchOption.MatchFromStart:
                searchString = string.Format("{0}{1}", searchString, exactEnd ? "" : "%");
                break;
             case QuickSearchOption.MatchAnySubstring:
                searchString = string.Format("{0}{1}{2}", exactStart ? "" : "%", searchString, exactEnd ? "" : "%");
                break;
          }
          return searchString;
       }

       private bool MatchFilter(string target, string filter, QuickSearchOption searchOption)
       {
          if (string.IsNullOrEmpty(target) || string.IsNullOrEmpty(filter))
             return false;

          bool exactStart = filter.StartsWith("\"");
          bool exactEnd = filter.EndsWith("\"");
          bool regexRequired = (filter.Contains('?') || filter.Contains('*'));

          if (exactStart || exactEnd)
          {
             filter = filter.Trim('"');
          }
          return MatchFilter(target, filter, searchOption, exactStart, exactEnd, regexRequired);
       }

       private bool MatchFilter(string target, string filter, QuickSearchOption searchOption, bool exactStart, bool exactEnd, bool regexRequired)
       {
          if (string.IsNullOrEmpty(target) || string.IsNullOrEmpty(filter))
             return false;

          bool match = false;

          if (!regexRequired)
          {
             switch (searchOption)
             {
                case QuickSearchOption.ExactMatch:
                   match = string.Equals(target, filter, StringComparison.InvariantCultureIgnoreCase);
                   break;
                case QuickSearchOption.MatchFromStart:
                   if (exactEnd)
                   {
                      match = string.Equals(target, filter, StringComparison.InvariantCultureIgnoreCase);
                   }
                   else
                   {
                      match = target.StartsWith(filter, StringComparison.InvariantCultureIgnoreCase);
                   }
                   break;
                case QuickSearchOption.MatchAnySubstring:
                   if (!exactStart && !exactEnd)
                   {
                      match = (target.IndexOf(filter, 0, StringComparison.InvariantCultureIgnoreCase) >= 0);
                   }
                   else if (!exactStart && exactEnd)
                   {
                      match = target.EndsWith(filter, StringComparison.InvariantCultureIgnoreCase);
                   }
                   else if (exactStart && !exactEnd)
                   {
                      match = target.StartsWith(filter, StringComparison.InvariantCultureIgnoreCase);
                   }
                   else if (exactStart && exactEnd)
                   {
                      match = string.Equals(target, filter, StringComparison.InvariantCultureIgnoreCase);
                   }
                   break;
             }
          }
          else
          {
             string pattern = filter.Replace('?', '.').Replace("*", ".*");
             switch (searchOption)
             {
                case QuickSearchOption.ExactMatch:
                   pattern = string.Format("^{0}$", pattern);
                   break;
                case QuickSearchOption.MatchFromStart:
                   if (exactEnd)
                   {
                      pattern = string.Format("^{0}", pattern);
                   }
                   else
                   {
                      pattern = string.Format("{0}$", pattern);
                   }
                   break;
                case QuickSearchOption.MatchAnySubstring:
                   if (!exactStart && !exactEnd)
                   {
                      //nothing
                   }
                   else if (!exactStart && exactEnd)
                   {
                      pattern = string.Format("{0}$", pattern);
                   }
                   else if (exactStart && !exactEnd)
                   {
                      pattern = string.Format("^{0}", pattern);
                   }
                   else if (exactStart && exactEnd)
                   {
                      pattern = string.Format("^{0}$", pattern);
                   }
                   break;
             }
             match = Regex.Match(target, pattern, RegexOptions.IgnoreCase).Success;
          }

          return match;
       }

       public int SwapDiskLabel(string oldLabel, string newLabel, out int modifiedKTV, out int modifiedMediaClips, out int modifiedMyPerf)
       {
          oldLabel = oldLabel.Trim();
          newLabel = newLabel.Trim();

          if (string.Equals(oldLabel, newLabel, StringComparison.InvariantCultureIgnoreCase))
          {
             modifiedKTV = 0;
             modifiedMediaClips = 0;
             modifiedMyPerf = 0;
             return 0;
          }

          bool replaceEmpty = string.IsNullOrEmpty(oldLabel);
          bool replaceToEmpty = string.IsNullOrEmpty(newLabel);
          char c = Path.VolumeSeparatorChar;

          string oldPattern = replaceEmpty ? string.Format(@"{0}%", Path.DirectorySeparatorChar) :
             string.Format(@"{0}{1}{2}%", oldLabel, Path.VolumeSeparatorChar, Path.DirectorySeparatorChar);
          string newPattern = replaceToEmpty ? string.Format(@"{0}%", Path.DirectorySeparatorChar) :
             string.Format(@"{0}{1}{2}%", newLabel, Path.VolumeSeparatorChar, Path.DirectorySeparatorChar);

          string oldStartString = oldPattern.TrimEnd('%');
          string newStartString = newPattern.TrimEnd('%');

          string sqlCmd;
          if (replaceEmpty)
          {
             sqlCmd = string.Format(@"UPDATE {{0}} SET Path = '{0}' + Path WHERE Path LIKE '{1}'", 
                newStartString.TrimEnd(Path.DirectorySeparatorChar), oldPattern);
          }
          else if (replaceToEmpty)
          {
             sqlCmd = string.Format(@"UPDATE {{0}} SET Path = REPLACE(UPPER(Path), '{0}', '{1}') WHERE Path LIKE '{2}'",
                oldStartString.ToUpperInvariant(), newStartString, oldPattern);
          }
          else
          {
             sqlCmd = string.Format(@"UPDATE {{0}} SET Path = REPLACE(UPPER(Path), '{0}', '{1}') WHERE Path LIKE '{2}'",
                oldStartString.ToUpperInvariant(), newStartString, oldPattern);
          }
          
          var ktvs = from k in Database.KTV
                     where SqlMethods.Like(k.Path, oldPattern)
                      select k;          
          modifiedKTV = ktvs.Count();

          if (modifiedKTV > 0)
          {
             string cmd = string.Format(sqlCmd, "KTV");
             Database.ExecuteCommand(cmd);
          }

          var mediaClips = from m in Database.MediaClip
                            where SqlMethods.Like(m.Path, oldPattern)
                            select m;
          modifiedMediaClips = mediaClips.Count();

          if (modifiedMediaClips > 0)
          {
             string cmd = string.Format(sqlCmd, "MediaClip");
             Database.ExecuteCommand(cmd);
          }

          var myperfs = from m in Database.MyPerformance
                        where SqlMethods.Like(m.Path, oldPattern) || SqlMethods.Like(m.VideoPath, oldPattern)
                        select m;
          modifiedMyPerf = myperfs.Count();
          if (modifiedMediaClips > 0)
          {
             string cmd = string.Format(sqlCmd, "MyPerformance");
             Database.ExecuteCommand(cmd);

             cmd = cmd.Replace("Path", "VideoPath");
             Database.ExecuteCommand(cmd);
          }
          int count = modifiedMyPerf + modifiedMediaClips + modifiedKTV;
          if (count > 0)
          {
             //rebuild Database
             ReloadMyDB();
          }

          return count;
       }

       public int ReplaceStringInPath(string oldString, string newString, out int modifiedKTV, out int modifiedMediaClips, out int modifiedMyPerf)
       {          
          string pattern = string.Format(@"%{0}%", oldString);
          string sqlCmd = string.Format(@"UPDATE {{0}} SET Path = REPLACE(UPPER(Path), '{0}', '{1}') WHERE Path LIKE '{2}'",
                oldString.Replace("'", "''").ToUpperInvariant(), newString.Replace("'", "''").ToUpperInvariant(), pattern.Replace("'", "''"));

          var ktvs = from k in Database.KTV
                      where SqlMethods.Like(k.Path, pattern)
                      select k;
          modifiedKTV = ktvs.Count();
          if (modifiedKTV > 0)
          {
             string cmd = string.Format(sqlCmd, "KTV");
             Database.ExecuteCommand(cmd);
          }

          var mediaClips = from m in Database.MediaClip
                           where SqlMethods.Like(m.Path, pattern)
                           select m;
          modifiedMediaClips = mediaClips.Count();

          if (modifiedMediaClips > 0)
          {
             string cmd = string.Format(sqlCmd, "MediaClip");
             Database.ExecuteCommand(cmd);
          }

          var myperfs = from m in Database.MyPerformance
                        where SqlMethods.Like(m.Path, pattern) || SqlMethods.Like(m.VideoPath, pattern)
                        select m;
          modifiedMyPerf = myperfs.Count();

          if (modifiedMyPerf > 0)
          {
             string cmd = string.Format(sqlCmd, "MyPerformance");
             Database.ExecuteCommand(cmd);

             cmd = cmd.Replace("Path", "VideoPath");
             Database.ExecuteCommand(cmd);
          }

          int count = modifiedMyPerf + modifiedMediaClips + modifiedKTV;
          if (count > 0)
          {
             //rebuild Database
             ReloadMyDB();
          }

          return count;
       }
       
       public int ReplaceStringInKTVName(string oldString, string newString, out int modifiedKTV)
       {          
          string pattern = string.Format(@"%{0}%", oldString);
          string sqlCmd = string.Format(@"UPDATE {{0}} SET SongName = REPLACE(SongName, '{0}', '{1}') WHERE SongName LIKE '{2}'",
                oldString.Replace("'", "''"), newString.Replace("'", "''"), pattern.Replace("'", "''"));

          var ktvs = from k in Database.KTV
                      where SqlMethods.Like(k.SongName, pattern)
                      select k;
          modifiedKTV = ktvs.Count();
          if (modifiedKTV > 0)
          {
             string cmd = string.Format(sqlCmd, "KTV");
             Database.ExecuteCommand(cmd);
          }

          if (modifiedKTV > 0)
          {
             //rebuild Database
             ReloadMyDB();
          }

          return modifiedKTV;
       }

       public int ReplaceStringInSingerName(string oldString, string newString, out int modifiedSinger)
       {
          string pattern = string.Format(@"%{0}%", oldString);
          string sqlCmd = string.Format(@"UPDATE {{0}} SET Name = REPLACE(Name, '{0}', '{1}') WHERE Name LIKE '{2}'",
                oldString.Replace("'", "''"), newString.Replace("'", "''"), pattern.Replace("'", "''"));

          var singers = from s in Database.Singer
                     where SqlMethods.Like(s.Name, pattern)
                     select s;
          modifiedSinger = singers.Count();
          if (modifiedSinger > 0)
          {
             string cmd = string.Format(sqlCmd, "Singer");
             Database.ExecuteCommand(cmd);
          }

          if (modifiedSinger > 0)
          {
             //rebuild Database
             ReloadMyDB();
          }

          return modifiedSinger;
       }

       public int DeleteSingerWithNameInNumbers(out List<KTV> modifiedKTVs)
       {
          modifiedKTVs = new List<KTV>();


          int i;
          List<Singer> singers = (from s in Database.Singer.ToList()
                                  where (int.TryParse(s.Name, out i) && !OkeDBHelper.SingerWithNumberName.Contains(i)) || 
                                    (s.Name.Length == 1 && s.Name.ToUpperInvariant()[0] <= 'Z' && s.Name.ToUpperInvariant()[0] >= 'A')
                                  select s).ToList();
          singers.ForEach(s => Debug.WriteLine(s.Name));
          int singerCount = DeleteSingers(singers, out modifiedKTVs);

          singerCount = singers.Count;
          if (singers.Count > 0)
          {              
             //rebuild Database
             ReloadMyDB();
          }

          return singerCount;
       }

       public int DeleteSingers(List<Singer> singers, out List<KTV> modifiedKTVs)
       {
          modifiedKTVs = new List<KTV>();

          int singerCount = singers.Count;
          if (singers.Count > 0)
          {
             List<SingerTag> tags = new List<SingerTag>();
             List<SingerRating> ratings = new List<SingerRating>();

             Singer unknownSinger = FindSingerByID(Database, OkeDBHelper.UnknowSingerID);

             foreach (Singer s in singers)
             {
                tags.AddRange(Database.SingerTag.Where(t => t.SingerID == s.ID).ToList());
                ratings.AddRange(Database.SingerRating.Where(t => t.SingerID == s.ID).ToList());

                var ktvs = Database.KTV.Where(k => k.SingerID == s.ID);
                foreach (KTV k in ktvs)
                   k.Singer = unknownSinger;
                modifiedKTVs.AddRange(ktvs.ToList());
             }

             Database.SingerTag.DeleteAllOnSubmit(tags);
             Database.SingerRating.DeleteAllOnSubmit(ratings);
             Database.Singer.DeleteAllOnSubmit(singers);
             Database.SubmitChanges();
             TriggerSingerAddedRemovedEvent();

             //rebuild Database
             ReloadMyDB();
          }

          return singerCount;
       }

       public void DeleteMyPerformance(MyPerformance myPerfmon)
       {
          var ratings = Database.MyPerformanceRating.Where(r => r.MyPerformanceID == myPerfmon.ID);
          if (ratings.Count() > 0)
             Database.MyPerformanceRating.DeleteAllOnSubmit(ratings);

          var taggings = Database.MyPerformanceTag.Where(t => t.MyPerformanceID == myPerfmon.ID);
          if (taggings.Count() > 0)
             Database.MyPerformanceTag.DeleteAllOnSubmit(taggings);

          Database.MyPerformance.DeleteOnSubmit(myPerfmon);

          Database.SubmitChanges();
       }

       public void DeleteMediaClip(MediaClip mediaClip)
       {
          DeleteMediaClip(mediaClip, false);
       }

       public void DeleteMediaClip(MediaClip mediaClip, bool delaySubmit)
       {
          var ratings = Database.MediaClipRating.Where(m => m.MediaClipID == mediaClip.ID);
          if (ratings.Count() > 0)
             Database.MediaClipRating.DeleteAllOnSubmit(ratings);

          var taggings = Database.MediaClipTag.Where(t => t.MediaClipID == mediaClip.ID);
          if (taggings.Count() > 0)
             Database.MediaClipTag.DeleteAllOnSubmit(taggings);

          try
          {
             Database.MediaClip.DeleteOnSubmit(mediaClip);
          }
          catch (Exception ex)
          {
             if (ex.Message == "Cannot remove an entity that has not been attached.")
             {                
                MediaClip m2 = Database.MediaClip.FirstOrDefault(m => m.SID == mediaClip.SID);
                if (m2 != null)
                   Database.MediaClip.DeleteOnSubmit(m2);
             }
          }
          if (!delaySubmit)
             Database.SubmitChanges();
       }

       public void DeleteKTV(KTVContract ktv)
       {
          DeleteKTV(ktv, false);
       }

       public void DeleteKTV(KTVContract ktv, bool delaySubmit)
       {
          var ratings = Database.KTVRating.Where(m => m.KTVID == ktv.ID);
          if (ratings.Count() > 0)
             Database.KTVRating.DeleteAllOnSubmit(ratings);

          var taggings = Database.KTVTag.Where(t => t.KTVID == ktv.ID);
          if (taggings.Count() > 0)
             Database.KTVTag.DeleteAllOnSubmit(taggings);

          var picks = Database.KTVPick.Where(t => t.KTVID == ktv.ID);
          if (picks.Count() > 0)
             Database.KTVPick.DeleteAllOnSubmit(picks);

          KTV ktvInDB = Database.KTV.FirstOrDefault(k => k.SID == ktv.SID);
          if (ktvInDB != null)
             Database.KTV.DeleteOnSubmit(ktvInDB);

          if (!delaySubmit)
             Database.SubmitChanges();
       }

       public KTV GetKTVofMyPerform(MyPerformance myPerform)
       {
          lock (this)
          {
             return Database.KTV.FirstOrDefault(k => k.ID.Value == myPerform.KTVID);
          }
       }

       public void UpdateHitCount(KTV ktv)
       {
          lock (this)
          {
             this.Database.Refresh(RefreshMode.KeepChanges, ktv);
             ktv.HitCount = ktv.HitCount != null ? ktv.HitCount.Value + 1 : 1;
             ktv.DateLastHit = DateTime.Now;
             //delay this due to performance
             //this.Database.SubmitChanges();
          }
       }

       public void UpdateHitCount(MyPerformance myPerform)
       {
          lock (this)
          {
             myPerform.HitCount = myPerform.HitCount != null ? myPerform.HitCount.Value + 1 : 1;
             myPerform.DateLastHit = DateTime.Now;
             this.Database.SubmitChanges();
          }
       }

       public void UpdateHitCount(MediaClip mediaClip)
       {
          lock (this)
          {
             mediaClip.HitCount = mediaClip.HitCount != null ? mediaClip.HitCount.Value + 1 : 1;
             mediaClip.DateLastHit = DateTime.Now;
             this.Database.SubmitChanges();
          }
       }

       public KTV GetRandomKTV()
       {
          if (Database == null)
             return null;

          int count = 0;
          KTV ktv = null;
          bool ktvFound = false;
          int? total = null;
          Random random = null;
          while (!ktvFound && count < 10)
          {
             try
             {
                ktv = (from row in Database.KTV
                       orderby Database.Random()
                       select row).FirstOrDefault();
             }
             catch
             {
                try
                {
                   if (total == null)
                      total = Database.KTV.Count();
                   if (total > 0)
                   {
                      if (random == null)
                         random = new Random(DateTime.Now.Millisecond);

                      int index = random.Next(0, total.Value - 1);
                      ktv = Database.KTV.Skip(index).First();
                   }
                }
                catch { }
             }
             if (ktv == null ||
                (ktv != null && !string.IsNullOrEmpty(ktv.Path) && !System.IO.File.Exists(ktv.Path)))
                count++;
             else
                ktvFound = true;
          }
          
          return ktvFound ? ktv : null;
       }

       public void ConvertDBToZhHant()
       {
          ConvertDBToZh(ChineseConversionDirection.SimplifiedToTraditional);
       }

       public void ConvertDBToZhHans()
       {
          ConvertDBToZh(ChineseConversionDirection.TraditionalToSimplified);
       }

       public void ConvertKTVsToZhHant(List<KTV> ktvs)
       {
          ConvertKTVsToZh(ktvs, ChineseConversionDirection.SimplifiedToTraditional);
       }

       public void ConvertKTVsToZhHans(List<KTV> ktvs)
       {
          ConvertKTVsToZh(ktvs, ChineseConversionDirection.TraditionalToSimplified);
       }

       public void ConvertMediaClipsToZhHant(List<MediaClip> mediaClips)
       {
          ConvertMediaClipsToZh(mediaClips, ChineseConversionDirection.SimplifiedToTraditional);
       }

       public void ConvertMediaClipsToZhHans(List<MediaClip> mediaClips)
       {
          ConvertMediaClipsToZh(mediaClips, ChineseConversionDirection.TraditionalToSimplified);
       }

       public void ConvertDBToZh(ChineseConversionDirection direction)
       {
          lock (this)
          {
             try
             {
                string tradionalChinese;
                int count = 0;
                foreach (KTV k in Database.KTV)
                {
                   tradionalChinese = ChineseConverter.Convert(k.SongName, direction);
                   if (k.SongName != tradionalChinese)
                      k.SongName = tradionalChinese;

                   if (!string.IsNullOrEmpty(k.Note))
                   {
                      tradionalChinese = ChineseConverter.Convert(k.Note, direction);
                      if (k.Note != tradionalChinese)
                         k.Note = tradionalChinese;
                   }

                   count++;
                   if (count % 5000 == 0)
                      this.Database.SubmitChanges();
                }

                count = 0;
                foreach (Singer s in Database.Singer)
                {
                   tradionalChinese = ChineseConverter.Convert(s.Name, direction);
                   if (s.Name != tradionalChinese)
                      s.Name = tradionalChinese;
                   count++;
                   if (count % 5000 == 0)
                      this.Database.SubmitChanges();
                }

                foreach (KTVType ktvType in Database.KTVType)
                {
                   tradionalChinese = ChineseConverter.Convert(ktvType.Name, direction);
                   if (ktvType.Name != tradionalChinese)
                      ktvType.Name = tradionalChinese;
                }

                foreach (Tag tag in Database.Tag)
                {
                   tradionalChinese = ChineseConverter.Convert(tag.Name, direction);
                   if (tag.Name != tradionalChinese)
                      tag.Name = tradionalChinese;
                }

                foreach (MediaClip m in Database.MediaClip)
                {
                   tradionalChinese = ChineseConverter.Convert(m.Name, direction);
                   if (m.Name != tradionalChinese)
                      m.Name = tradionalChinese;
                }

                Database.SubmitChanges();
             }
             catch
             {
             }
          }
       }

       public void ConvertKTVsToZh(List<KTV> ktvs, ChineseConversionDirection direction)
       {
          lock (this)
          {
             try
             {
                string tradionalChinese;
                int count = 0;
                foreach (KTV k in ktvs)
                {
                   tradionalChinese = ChineseConverter.Convert(k.SongName, direction);
                   if (k.SongName != tradionalChinese)
                      k.SongName = tradionalChinese;

                   if (!string.IsNullOrEmpty(k.Note))
                   {
                      tradionalChinese = ChineseConverter.Convert(k.Note, direction);
                      if (k.Note != tradionalChinese)
                         k.Note = tradionalChinese;
                   }

                   count++;

                   if (k.Singer != null)
                   {
                      tradionalChinese = ChineseConverter.Convert(k.Singer.Name, direction);
                      if (k.Singer.Name != tradionalChinese)
                         k.Singer.Name = tradionalChinese;
                   }
                   count++;

                   if (count % 5000 == 0)
                      this.Database.SubmitChanges();
                }
                                
                Database.SubmitChanges();
             }
             catch
             {
             }
          }
       }

       public void ConvertMediaClipsToZh(List<MediaClip> mediaClips, ChineseConversionDirection direction)
       {
          lock (this)
          {
             try
             {
                string tradionalChinese;
                int count = 0;
                foreach (MediaClip m in mediaClips)
                {
                   tradionalChinese = ChineseConverter.Convert(m.Name, direction);
                   if (m.Name != tradionalChinese)
                      m.Name = tradionalChinese;

                   if (!string.IsNullOrEmpty(m.Note))
                   {
                      tradionalChinese = ChineseConverter.Convert(m.Note, direction);
                      if (m.Note != tradionalChinese)
                         m.Note = tradionalChinese;
                   }

                   count++;

                   if (count % 5000 == 0)
                      this.Database.SubmitChanges();
                }

                Database.SubmitChanges();
             }
             catch
             {
             }
          }
       }

       public Singer FindSingerByName(OkeDB database, string name)
       {
          if (database == null)
             return null;

          Singer singer = null;

          bool useCache = false;
          bool isMyOkeDB = (Database == database);
          if (isMyOkeDB)
             useCache = UseMyOkeDBSingerCache;
          else
          {
             useCache = UseMasterDBSingerCache;
             name = name.ToSimplifiedChinese();
          }

          if (useCache)
          {
             if (isMyOkeDB)
             {
                _singerByNameCacheMyOkeDB.TryGetValue(name, out singer);
             }
             else
             {
                _singerByNameCacheMasterDB.TryGetValue(name, out singer);
             }
          }
          else
          {
             singer = Q_FindSingerByName(database, name);
             if (singer == null)
             {
                string name2 = name.ToTraditionalChinese();
                if (string.Equals(name2, name))
                {
                   name2 = name.ToSimplifiedChinese();
                }
                //singer = database.Singer.FirstOrDefault((s) => SqlMethods.Like(s.Name, name2));
                singer = Q_FindSingerByName(database, name2);
             }
          }
          return singer;
       }

       public KTVType FindKTVTypeByNameInMyDB(string name)
       {
          KTVType type = null;

          if (UseMyOkeDBKTVTypeCache)
          {
             _ktvTypeByNameCacheMyOkeDB.TryGetValue(name, out type);
          }
          else
          {
             type = Database.KTVType.FirstOrDefault(t => SqlMethods.Like(t.Name, name));
          }
          return type;
       }

       public List<Singer> FindSingersByName(OkeDB database, string name)
       {
          List<Singer> singers = null;

          singers = Q_FindSingersByName(database, name).ToList();
          if (singers.Count == 0)
          {
             string name2 = name.ToTraditionalChinese();
             if (string.Equals(name2, name))
             {
                name2 = name.ToSimplifiedChinese();
             }
             //singer = database.Singer.FirstOrDefault((s) => SqlMethods.Like(s.Name, name2));
             singers = Q_FindSingersByName(database, name2).ToList();
          }

          return singers;
       }

       #region Get database changes 
       /// <summary>
       /// obsoleted, slow on submit changes
       /// </summary>
       /// <param name="updateFolder"></param>
       /// <returns></returns>
       public string BuildDBUpdate_slow(string updateFolder)
       {
          List<Singer> changedSingers = new List<Singer>();
          List<KTV> changedKTVs = new List<KTV>();
          Dictionary<Guid, Singer> newSingers = new Dictionary<Guid, Singer>();
          List<KTV> newKTVs = new List<KTV>();
          foreach (Singer singer in Database.Singer.Where(s => s.Version.HasValue && s.Version.Value < 0))
          {
             Singer newSinger = OkeDBHelper.CloneEntity(singer) as Singer;
             newSinger.Version = Math.Abs(singer.Version.Value);
             //newSinger.ConvertToSimplifiedChinese();
             newSingers.Add(newSinger.ID, newSinger);
             changedSingers.Add(singer);
          }

          Dictionary<Guid, KTVType> types = new Dictionary<Guid, KTVType>();
          IEnumerable<KTV> changedKTVsInDB = Database.KTV.Where(k => k.Version.HasValue && k.Version.Value < 0);

          bool useSingerCache = changedKTVsInDB.Count() > 100;
          Dictionary<Guid, Singer> allSingers = new Dictionary<Guid, Singer>();
          if (useSingerCache)
          {
             foreach (Singer singer in Database.Singer)
                allSingers.Add(singer.ID, singer);
          }

          foreach (KTV ktv in changedKTVsInDB)
          {
             KTV newKTV = OkeDBHelper.CloneEntity(ktv) as KTV;
             newKTV.Version = Math.Abs(ktv.Version.Value);
             if (newKTV.Type != null && !types.ContainsKey(newKTV.Type.Value))
                types.Add(newKTV.Type.Value, OkeDBHelper.CloneEntity(ktv.KTVType) as KTVType);
             //newKTV.ConvertToSimplifiedChinese();
             newKTVs.Add(newKTV);
             changedKTVs.Add(ktv);
          }

          if (newSingers.Count != 0 || newKTVs.Count != 0)
          {
             foreach (KTV ktv in newKTVs)
             {
                Singer singer;
                if (ktv.SingerID.HasValue &&
                   !newSingers.TryGetValue(ktv.SingerID.Value, out singer))
                {
                   Singer newSinger;
                   if (useSingerCache)
                   {
                      newSinger = OkeDBHelper.CloneEntity(allSingers[ktv.SingerID.Value]) as Singer;
                   }
                   else
                   {
                      //newSingers.Add(OkeDBHelper.CloneEntity(Database.Singer.FirstOrDefault(s => s.ID == ktv.SingerID)) as Singer);
                      newSinger = OkeDBHelper.CloneEntity(Q_FindSingerByID(Database, ktv.SingerID.Value)) as Singer;
                   }
                   //newSinger.ConvertToSimplifiedChinese();
                   newSingers.Add(newSinger.ID, newSinger);
                }
             }

             string fileName = string.Format("{0:MMddyy}_{1:#}.sdf",
                DateTime.UtcNow, DateTime.UtcNow.TimeOfDay.TotalSeconds);
             string path = System.IO.Path.Combine(updateFolder, fileName);
             using (OkeDBAccessor dbUpdate = OkeDBHelper.CreateNewDatabase(path, false))
             {
                dbUpdate.Database.DeferredLoadingEnabled = false;
                if (newSingers.Count > 0)
                   dbUpdate.Database.Singer.InsertAllOnSubmit(newSingers.Values);

                if (types.Count > 0)
                   dbUpdate.Database.KTVType.InsertAllOnSubmit(types.Values);

                if (newKTVs.Count > 0)
                   dbUpdate.Database.KTV.InsertAllOnSubmit(newKTVs);

                dbUpdate.Database.SubmitChanges();
             }

             string zipFileFullPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".zip");
             using (ZipFile zip = new ZipFile(zipFileFullPath))
             {
                zip.UseUnicodeAsNecessary = true;
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.BestCompression;
                zip.AddDirectoryWillTraverseReparsePoints = false;

                zip.AddFile(path, string.Empty);
                zip.Save();
             }

             File.Delete(path);

             Database.ExecuteCommand(@"UPDATE Singer Set Version=ABS(Version) WHERE Version<0 ");
             Database.ExecuteCommand(@"UPDATE KTV Set Version=ABS(Version) WHERE Version<0 ");

             Database.SubmitChanges();

             return zipFileFullPath;
          }
          else
             return null;
       }

       /// <summary>
       /// obsoleted, thread concertn
       /// </summary>
       /// <param name="updateFolder"></param>
       /// <returns></returns>
       public string BuildDBUpdate_obsoleted_threadconcern(string updateFolder)
       {
          try
          {
             var testSinger = Database.Singer.FirstOrDefault(k => k.Version.HasValue && k.Version.Value < 0);
             var testKTV = Database.KTV.FirstOrDefault(k => k.Version.HasValue && k.Version.Value < 0);
             if (testSinger == null && testKTV == null)
                return null;

             List<KTVType> types = (from ktv in Database.KTV
                                    where ktv.Version.HasValue && ktv.Version.Value < 0
                                    select ktv.KTVType).Distinct().ToList();
             types = (from t in types select OkeDBHelper.CloneEntity(t) as KTVType).ToList();

             #region get updates
             Dictionary<Guid, Singer> newSingers = new Dictionary<Guid, Singer>();
             List<KTV> newKTVs = new List<KTV>();
             foreach (Singer singer in Database.Singer.Where(s => s.Version.HasValue && s.Version.Value < 0))
             {
                newSingers.Add(singer.ID, singer);
             }

             IEnumerable<KTV> changedKTVsInDB = Database.KTV.Where(k => k.Version.HasValue && k.Version.Value < 0);

             bool useSingerCache = changedKTVsInDB.Count() > 100;
             Dictionary<Guid, Singer> allSingers = new Dictionary<Guid, Singer>();
             if (useSingerCache)
             {
                foreach (Singer singer in Database.Singer)
                   allSingers.Add(singer.ID, singer);
             }

             foreach (KTV ktv in changedKTVsInDB)
             {
                newKTVs.Add(ktv);

                if (ktv.SingerID.HasValue && 
                   !newSingers.ContainsKey(ktv.SingerID.Value))
                {
                   Singer newSinger;
                   if (useSingerCache)
                   {
                      newSinger = allSingers[ktv.SingerID.Value];
                   }
                   else
                   {
                      //newSingers.Add(OkeDBHelper.CloneEntity(Database.Singer.FirstOrDefault(s => s.ID == ktv.SingerID)) as Singer);
                      newSinger = Q_FindSingerByID(Database, ktv.SingerID.Value);
                   }
                   newSingers.Add(newSinger.ID, newSinger);
                }
             }
             #endregion

             string fileName = string.Format("{0:MMddyy}_{1:#}.sdf",
                  DateTime.UtcNow, DateTime.UtcNow.TimeOfDay.TotalSeconds);
             string path = System.IO.Path.Combine(updateFolder, fileName);
             OkeDBAccessor dbUpdate = OkeDBHelper.CreateNewDatabase(path, false);
             if (types.Count > 0)
             {
                dbUpdate.Database.KTVType.InsertAllOnSubmit(types);
                dbUpdate.Database.SubmitChanges();
             }
             dbUpdate.Dispose();

             string connectionStringUpdate = string.Format("Data Source='{0}';", path.Replace("'", "''"));

             SqlCeConnection targetConnection = new SqlCeConnection(connectionStringUpdate);
             if (targetConnection.State != ConnectionState.Open)
                targetConnection.Open();

             bool modified = false;
             string message = string.Empty;

             SqlCeCommand writerCmd = new SqlCeCommand("Singer", targetConnection);
             writerCmd.CommandType = CommandType.TableDirect;
             SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
             foreach (Singer singer in newSingers.Values)
             {
                SqlCeUpdatableRecord record = set.CreateRecord();
                OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                set.Insert(record);

                if (modified)
                {
                   LocalLog.WriteMessage(message);
                }
             }

             writerCmd = new SqlCeCommand("KTV", targetConnection);
             writerCmd.CommandType = CommandType.TableDirect;
             set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
             foreach (KTV ktv in newKTVs)
             {
                SqlCeUpdatableRecord record = set.CreateRecord();
                OkeDBHelper.UpdateKTVRecord(ref record, ktv, false, out modified, out message);

                set.Insert(record);

                if (modified)
                {
                   LocalLog.WriteMessage(message);
                }
             }

             targetConnection.Close();

             string zipFileFullPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".zip");
             using (ZipFile zip = new ZipFile(zipFileFullPath))
             {
                zip.UseUnicodeAsNecessary = true;
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.BestCompression;
                zip.AddDirectoryWillTraverseReparsePoints = false;

                zip.AddFile(path, string.Empty);
                zip.Save();
             }

             File.Delete(path);

             Database.ExecuteCommand(@"UPDATE Singer Set Version=ABS(Version) WHERE Version<0 ");
             Database.ExecuteCommand(@"UPDATE KTV Set Version=ABS(Version) WHERE Version<0 ");

             Database.SubmitChanges();

             return zipFileFullPath;
          }
          catch
          {
             return null;
          }
       }

       /// <summary>
       /// get changes
       /// </summary>
       /// <param name="newSingers"></param>
       /// <param name="newKTVs"></param>
       /// <param name="types"></param>
       public void GetDBUpdate(out Dictionary<Guid, Singer> newSingers, out List<KTV> newKTVs, out List<KTVType> types)
       {
          newSingers = null;
          newKTVs = null;
          types = null;

          var testSinger = Database.Singer.FirstOrDefault(k => k.Version.HasValue && k.Version.Value < 0);
          var testKTV = Database.KTV.FirstOrDefault(k => k.Version.HasValue && k.Version.Value < 0);
          if (testSinger == null && testKTV == null)
             return;

          types = (from ktv in Database.KTV
                   where ktv.Version.HasValue && ktv.Version.Value < 0 && ktv.KTVType != null
                   select ktv.KTVType).Distinct().ToList();
          types = (from t in types select OkeDBHelper.CloneEntity(t) as KTVType).ToList();

          #region get updates
          newSingers = new Dictionary<Guid, Singer>();
          newKTVs = new List<KTV>();
          foreach (Singer singer in Database.Singer.Where(s => s.Version.HasValue && s.Version.Value < 0))
          {
             newSingers.Add(singer.ID, singer);
          }

          IEnumerable<KTV> changedKTVsInDB = Database.KTV.Where(k => k.Version.HasValue && k.Version.Value < 0);
                    
          foreach (KTV ktv in changedKTVsInDB)
          {
             newKTVs.Add(ktv);

             if (ktv.SingerID.HasValue &&
                !newSingers.ContainsKey(ktv.SingerID.Value))
             {
                Singer newSinger;
                newSinger = FindSingerByID(Database, ktv.SingerID.Value);
                newSingers.Add(newSinger.ID, newSinger);
             }
          }
          #endregion
       }

       /// <summary>
       /// create database based on changes
       /// </summary>
       /// <param name="updateFolder"></param>
       /// <param name="newSingers"></param>
       /// <param name="newKTVs"></param>
       /// <param name="types"></param>
       /// <returns></returns>
       public string BuildUpdateDatabase(string updateFolder, Dictionary<Guid, Singer> newSingers, List<KTV> newKTVs, List<KTVType> types)
       {
          try
          {
             string fileName = string.Format("{0:MMddyy}_{1:#}.sdf",
                  DateTime.UtcNow, DateTime.UtcNow.TimeOfDay.TotalSeconds);
             string path = System.IO.Path.Combine(updateFolder, fileName);
             OkeDBAccessor dbUpdate = OkeDBHelper.CreateNewDatabase(path, false);
             if (types != null && types.Count > 0)
             {
                dbUpdate.Database.KTVType.InsertAllOnSubmit(types);
                dbUpdate.Database.SubmitChanges();
             }

             if (dbUpdate.Database.Singer.Count() > 0)
             {
                dbUpdate.Database.Singer.DeleteAllOnSubmit(dbUpdate.Database.Singer.ToList());
                dbUpdate.Database.SubmitChanges();
             }
             dbUpdate.Dispose();

             string connectionStringUpdate = string.Format("Data Source='{0}';", path.Replace("'", "''"));

             SqlCeConnection targetConnection = new SqlCeConnection(connectionStringUpdate);
             if (targetConnection.State != ConnectionState.Open)
                targetConnection.Open();
             SqlCeCommand writerCmd;
             SqlCeResultSet set;

             bool modified;
             string message;

             if (newSingers != null && newSingers.Count > 0)
             {
                writerCmd = new SqlCeCommand("Singer", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (Singer singer in newSingers.Values)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }
             }

             if (newKTVs != null && newKTVs.Count > 0)
             {
                writerCmd = new SqlCeCommand("KTV", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (KTV ktv in newKTVs)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateKTVRecord(ref record, ktv, false, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }
             }

             targetConnection.Close();

             string zipFileFullPath = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + ".zip");
             using (ZipFile zip = new ZipFile(zipFileFullPath))
             {
                zip.UseUnicodeAsNecessary = true;
                zip.CompressionLevel = Ionic.Zlib.CompressionLevel.BestCompression;
                zip.AddDirectoryWillTraverseReparsePoints = false;

                zip.AddFile(path, string.Empty);
                zip.Save();
             }

             File.Delete(path);

             return zipFileFullPath;
          }
          catch
          {
             throw;
          }
       }

       /// <summary>
       /// clear changed flags in database
       /// </summary>
       public void ClearUpdates()
       {
          int count = Database.KTV.Where(k => k.Version < 0).Count();
          if(count < 20)
             count = Database.Singer.Where(k => k.Version < 0).Count();

          if (count < 20)
          {
             Debug.WriteLine("update version with linq to sql");

             Database.KTV.Where(k => k.Version < 0).ToList().ForEach(k => k.Version = -k.Version);
             Database.Singer.Where(k => k.Version < 0).ToList().ForEach(k => k.Version = -k.Version);

             Database.SubmitChanges();
          }
          else
          {
             Debug.WriteLine("update version with sql command");

             Database.ExecuteCommand(@"UPDATE Singer Set Version=ABS(Version) WHERE Version<0 ");
             Database.ExecuteCommand(@"UPDATE KTV Set Version=ABS(Version) WHERE Version<0 ");

             ReloadMyDB();
          }
       } 
       #endregion
       
       public void CopyStream(Stream source, Stream target)
       {
          const int bufSize = 0x1000;
          byte[] buf = new byte[bufSize];
          int bytesRead = 0;
          while ((bytesRead = source.Read(buf, 0, bufSize)) > 0)
             target.Write(buf, 0, bytesRead);
       }

       public void UpdateMasterDatabase_slow(OkeDB updateDatabase, 
          ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
          ref Dictionary<Singer, ModifiedSinger> modifiedSingers,
          bool ignoreDBUpdateInChinese)
       {
          //update master database
          lock (this)
          {
             List<Guid> ignoredSingerIDs = new List<Guid>();
             foreach(Singer singer in updateDatabase.Singer)
             {
                if (singer.Name.HasChineseChar() && ignoreDBUpdateInChinese)
                {
                   ignoredSingerIDs.Add(singer.ID);
                   continue;
                }

                //Singer sInMaster = MasterDatabase.Singer.FirstOrDefault(s=>s.ID == singer.ID);
                Singer sInMaster = Q_FindSingerByID(MasterDatabase, singer.ID);
                if(sInMaster == null)
                {
                   MasterDatabase.Singer.InsertOnSubmit(OkeDBHelper.CloneEntity(singer) as Singer);
                }
                else
                {  
                   if(!sInMaster.EqualsInChinese(singer))
                   {
                      sInMaster.Name = singer.Name;
                      sInMaster.Acronym = singer.Acronym;
                      sInMaster.Alias = singer.Alias;
                      sInMaster.Type = singer.Type;
                      sInMaster.Version = singer.Version;
                   }
                }

                //Singer sInDB = Database.Singer.FirstOrDefault(s=>s.ID == singer.ID);
                Singer sInDB = Q_FindSingerByID(Database, singer.ID);
                if(sInDB != null)
                {
                   if (!sInDB.EqualsInChinese(singer))
                   {
                      ModifiedSinger modifiedSinger = new ModifiedSinger(){NewItem = singer, OldItem = sInDB};
                      if(modifiedSingers.ContainsKey(sInDB))
                         modifiedSingers[sInDB] = modifiedSinger;
                      else
                         modifiedSingers.Add(sInDB, modifiedSinger);
                   }
                }
             }

             foreach(KTVType type in updateDatabase.KTVType)
             {
                if(MasterDatabase.KTVType.FirstOrDefault(t=>t.ID == type.ID) == null)
                {
                   MasterDatabase.KTVType.InsertOnSubmit(OkeDBHelper.CloneEntity(type) as KTVType);
                }
             }

             MasterDatabase.SubmitChanges();

             foreach (KTV ktv in updateDatabase.KTV)
             {
                if ((ktv.SongName.HasChineseChar() && ignoreDBUpdateInChinese)
                   || ignoredSingerIDs.Contains(ktv.SingerID.Value))
                   continue;
                
                List<KTV> kInDB = Q_FindKTVsByID(Database, ktv.ID.Value).ToList();
                   //Database.KTV.Where(k => k.ID == ktv.ID).ToList();
                if (kInDB != null && kInDB.Count > 0)
                {
                   KTV kWithSameSinger = kInDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                   if (kWithSameSinger != null)
                   {
                      if (!ktv.EqualsInChinese(kWithSameSinger))
                      {
                         ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = OkeDBHelper.CloneEntity(ktv) as KTV, OldItem = kWithSameSinger };
                         if (modifiedKTVs.ContainsKey(kWithSameSinger))
                            modifiedKTVs[kWithSameSinger] = modifiedKTV;
                         else
                            modifiedKTVs.Add(kWithSameSinger, modifiedKTV);
                      }
                   }
                   else
                   {
                      //modify the singer of first ktv by default, could be not correct
                      ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = OkeDBHelper.CloneEntity(ktv) as KTV, OldItem = kInDB[0] };
                      if (modifiedKTVs.ContainsKey(kInDB[0]))
                         modifiedKTVs[kInDB[0]] = modifiedKTV;
                      else
                         modifiedKTVs.Add(kInDB[0], modifiedKTV); 
                   }
                }

                //update ktv in masterdb
                kInDB = Q_FindKTVsByID(MasterDatabase, ktv.ID.Value).ToList();
                if (kInDB != null && kInDB.Count > 0)
                {
                   KTV kWithSameSinger = kInDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                   if (kWithSameSinger != null)
                   {
                      if (!ktv.EqualsInChinese(kWithSameSinger))
                      {
                         kWithSameSinger.UpdateBy(ktv);
                      }
                   }
                   else
                   {
                      //modify the singer of first ktv by default, could be not correct
                      kInDB[0].UpdateBy(ktv);
                   }
                }
             }

             MasterDatabase.SubmitChanges();
          }
       }

       public void UpdateMasterDatabase(OkeDB updateDatabase,
          ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
          ref Dictionary<Singer, ModifiedSinger> modifiedSingers,
          bool ignoreDBUpdateInChinese)
       {
          try
          {
             //update master database
             List<KTV> newKTVs = new List<KTV>();
             List<Singer> newSingers = new List<Singer>();

             List<Guid> ignoredSingerIDs = new List<Guid>();
             bool useSingerCache = updateDatabase.Singer.Count() > 100;
             bool useKTVCache = updateDatabase.KTV.Count() > 100;

             if (useKTVCache)
             {
                BuildMyOkeDBKTVCache();
                BuildMasterDBKTVCache();
             }
             else
             {
                UseMyOkeDBKTVCache = false;
                UseMasterDBKTVCache = false;
             }

             if (useSingerCache)
             {
                BuildMyOkeDBSingerCache();
                BuildMasterDBSingerCache();
             }
             else
             {
                UseMyOkeDBSingerCache = false;
                UseMasterDBSingerCache = false;
             }

             foreach (Singer singer in updateDatabase.Singer)
             {
                if (singer.Name.HasChineseChar() && ignoreDBUpdateInChinese)
                {
                   ignoredSingerIDs.Add(singer.ID);
                   continue;
                }

                Singer sInMaster = FindSingerByID(MasterDatabase, singer.ID);

                if (sInMaster == null)
                {
                   newSingers.Add(singer);
                }
                else
                {
                   if (!sInMaster.EqualsInChinese(singer))
                   {
                      sInMaster.UpdateBy(singer);
                   }
                }

                //Singer sInDB = Database.Singer.FirstOrDefault(s=>s.ID == singer.ID);
                Singer sInDB = FindSingerByID(Database, singer.ID);

                if (sInDB != null)
                {
                   if (!sInDB.EqualsInChinese(singer))
                   {
                      ModifiedSinger modifiedSinger = new ModifiedSinger() { NewItem = singer, OldItem = sInDB };
                      if (modifiedSingers.ContainsKey(sInDB))
                         modifiedSingers[sInDB] = modifiedSinger;
                      else
                         modifiedSingers.Add(sInDB, modifiedSinger);
                   }
                }
             }

             foreach (KTVType type in updateDatabase.KTVType)
             {
                if (MasterDatabase.KTVType.FirstOrDefault(t => t.ID == type.ID) == null)
                {
                   MasterDatabase.KTVType.InsertOnSubmit(OkeDBHelper.CloneEntity(type) as KTVType);
                }
             }

             #region Add new singers to master DB
             if (newSingers.Count > 0)
             {
                string connectionString = MasterDatabase.Connection.ConnectionString;

                SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                if (targetConnection.State != ConnectionState.Open)
                   targetConnection.Open();

                bool modified;
                string message;

                SqlCeCommand writerCmd = new SqlCeCommand("Singer", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (Singer singer in newSingers)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }

                targetConnection.Close();
             }
             #endregion

             MasterDatabase.SubmitChanges();

             //group updated ktv by ktvID
             Dictionary<Guid, List<KTV>> updatedKTVs = new Dictionary<Guid, List<KTV>>();
             foreach (KTV ktv in updateDatabase.KTV)
             {
                List<KTV> ktvs = null;
                if (!updatedKTVs.TryGetValue(ktv.ID.Value, out ktvs))
                {
                   ktvs = new List<KTV>();
                   updatedKTVs.Add(ktv.ID.Value, ktvs);
                }
                ktvs.Add(ktv);
             }

             foreach (var pair in updatedKTVs)
             {
                //used to skip ktv in the same list that has new singer
                bool idCheckedInMasterDB = false;

                foreach (KTV ktv in pair.Value)
                {
                   if ((ktv.SongName.HasChineseChar() && ignoreDBUpdateInChinese) ||
                      !ktv.SingerID.HasValue ||
                      ignoredSingerIDs.Contains(ktv.SingerID.Value))
                      continue;

                   #region update myokedb

                   List<KTV> kInDB = FindKTVByID(Database, ktv.ID.Value);

                   if (kInDB != null && kInDB.Count > 0)
                   {
                      KTV kWithSameSinger = kInDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                      if (kWithSameSinger != null)
                      {
                         if (!ktv.EqualsInChinese(kWithSameSinger))
                         {
                            ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = OkeDBHelper.CloneEntity(ktv) as KTV, OldItem = kWithSameSinger };
                            if (modifiedKTVs.ContainsKey(kWithSameSinger))
                               modifiedKTVs[kWithSameSinger] = modifiedKTV;
                            else
                               modifiedKTVs.Add(kWithSameSinger, modifiedKTV);
                         }
                      }
                      else
                      {
                         //no need to fix this. the method is only used by dbupdatemanager, in which myokedb is not used.

                         //modify the singer of first ktv by default, could be not correct
                         ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = OkeDBHelper.CloneEntity(ktv) as KTV, OldItem = kInDB[0] };
                         if (modifiedKTVs.ContainsKey(kInDB[0]))
                            modifiedKTVs[kInDB[0]] = modifiedKTV;
                         else
                            modifiedKTVs.Add(kInDB[0], modifiedKTV);
                      }
                   }
                   #endregion

                   #region update ktv in masterdb
                   List<KTV> kInMasterDB = FindKTVByID(MasterDatabase, ktv.ID.Value);

                   if (kInMasterDB != null && kInMasterDB.Count > 0)
                   {
                      KTV kWithSameSinger = kInMasterDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                      if (kWithSameSinger != null)
                      {
                         if (!ktv.EqualsInChinese(kWithSameSinger))
                         {
                            kWithSameSinger.UpdateBy(ktv);
                         }
                      }
                      else
                      {
                         if (!idCheckedInMasterDB)
                         {
                            idCheckedInMasterDB = true;
                            List<Guid> singerIDsInUpdates = (from k in pair.Value where k.SingerID != null select k.SingerID.Value).ToList();

                            List<KTV> ktvsInMasterDBWithDiffSingerID = (from k in kInMasterDB
                                                                        where k.SingerID != null && !singerIDsInUpdates.Contains(k.SingerID.Value)
                                                                        select k).ToList();

                            List<Guid> newSingerIDs = (from id in singerIDsInUpdates
                                                       where kInMasterDB.FirstOrDefault(k => k.SingerID != null && singerIDsInUpdates.Contains(k.SingerID.Value)) == null
                                                       select id).ToList();

                            if (ktvsInMasterDBWithDiffSingerID.Count > 0)
                            {
                               int modifiedNumber = 0;
                               if (ktvsInMasterDBWithDiffSingerID.Count >= newSingerIDs.Count)
                               {
                                  modifiedNumber = newSingerIDs.Count;
                               }
                               else
                               {
                                  modifiedNumber = ktvsInMasterDBWithDiffSingerID.Count;
                               }

                               for (int i = 0; i < modifiedNumber; i++)
                               {
                                  ktvsInMasterDBWithDiffSingerID[i].UpdateBy(pair.Value.First(k =>k.SingerID != null && k.SingerID.Value == newSingerIDs[i]));
                               }

                               if (modifiedNumber < newSingerIDs.Count)
                               {
                                  for (int i = modifiedNumber; i < newSingerIDs.Count; i++)
                                  {
                                     KTV newKTV = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV;
                                     newKTVs.Add(newKTV);
                                  }
                               }
                            }
                            else
                            {
                               for (int i = 0; i < newSingerIDs.Count; i++)
                               {
                                  KTV newKTV = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV;
                                  newKTVs.Add(newKTV);
                               }
                            }
                         }
                      }
                   }
                   else
                   {
                      newKTVs.Add(ktv);
                   }
                   #endregion
                }
             }

             #region add ktv in master db
             if (newKTVs.Count > 0)
             {
                string connectionString = MasterDatabase.Connection.ConnectionString;

                SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                if (targetConnection.State != ConnectionState.Open)
                   targetConnection.Open();

                bool modified;
                string message;

                SqlCeCommand writerCmd = new SqlCeCommand("KTV", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (KTV ktv in newKTVs)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateKTVRecord(ref record, ktv, false, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }

                targetConnection.Close();
             }
             #endregion

             MasterDatabase.SubmitChanges();
          }
          finally
          {
             //clear cache flag
             UseMyOkeDBKTVCache = false;
             UseMasterDBKTVCache = false;
             UseMyOkeDBSingerCache = false;
             UseMasterDBSingerCache = false;
          }
       }

       public void UpdateMasterDatabase(
          Dictionary<Guid, List<KTV>> updatedKTVs,
          Dictionary<Guid, Singer> updatedSingers,
          Dictionary<Guid, KTVType> updatedKTVTypes,
          ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
          ref Dictionary<Singer, ModifiedSinger> modifiedSingers,
          bool ignoreDBUpdateInChinese)
       {
          try
          {
             //update master database
             List<KTV> newKTVs = new List<KTV>();
             List<Singer> newSingers = new List<Singer>();

             List<Guid> ignoredSingerIDs = new List<Guid>();
             bool useSingerCache = updatedSingers.Values.Count() > 100;
             bool useKTVCache = updatedKTVs.Values.Count() > 100;

             #region build cache
             if (useKTVCache)
             {
                BuildMyOkeDBKTVCache();
                BuildMasterDBKTVCache();
             }
             else
             {
                UseMyOkeDBKTVCache = false;
                UseMasterDBKTVCache = false;
             }

             if (useSingerCache)
             {
                BuildMyOkeDBSingerCache();
                BuildMasterDBSingerCache();
             }
             else
             {
                UseMyOkeDBSingerCache = false;
                UseMasterDBSingerCache = false;
             }
             #endregion

             foreach (Singer singer in updatedSingers.Values)
             {
                if (singer.Name.HasChineseChar() && ignoreDBUpdateInChinese)
                {
                   ignoredSingerIDs.Add(singer.ID);
                   continue;
                }

                Singer sInMaster = FindSingerByID(MasterDatabase, singer.ID);

                if (sInMaster == null)
                {
                   newSingers.Add(singer);
                }
                else
                {
                   if (!sInMaster.EqualsInChinese(singer))
                   {
                      sInMaster.UpdateBy(singer);
                   }
                }

                Singer sInDB = FindSingerByID(Database, singer.ID);

                if (sInDB != null)
                {
                   if (!sInDB.EqualsInChinese(singer))
                   {
                      ModifiedSinger modifiedSinger = new ModifiedSinger() { NewItem = singer, OldItem = sInDB };
                      if (modifiedSingers.ContainsKey(sInDB))
                         modifiedSingers[sInDB] = modifiedSinger;
                      else
                         modifiedSingers.Add(sInDB, modifiedSinger);
                   }
                }
             }

             foreach (KTVType type in updatedKTVTypes.Values)
             {
                if (MasterDatabase.KTVType.FirstOrDefault(t => t.ID == type.ID) == null)
                {
                   MasterDatabase.KTVType.InsertOnSubmit(OkeDBHelper.CloneEntity(type) as KTVType);
                }
             }

             MasterDatabase.SubmitChanges();

             #region Add new singers to master DB
             if (newSingers.Count > 0 )
             {
                string connectionString = MasterDatabase.Connection.ConnectionString;

                SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                if (targetConnection.State != ConnectionState.Open)
                   targetConnection.Open();

                bool modified;
                string message;

                SqlCeCommand writerCmd = new SqlCeCommand("Singer", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (Singer singer in newSingers)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                   set.Insert(record);
                }
                
                targetConnection.Close();
             }
             #endregion

             foreach (var pair in updatedKTVs)
             {
                //used to skip ktv in the same list that has new singer
                bool idChecked = false;
                bool idCheckedInMasterDB = false;

                foreach (KTV ktv in pair.Value)
                {
                   if ((ktv.SongName.HasChineseChar() && ignoreDBUpdateInChinese) ||
                      ktv.SingerID == null ||
                      ignoredSingerIDs.Contains(ktv.SingerID.Value))
                      continue;

                   List<KTV> kInDB = FindKTVByID(Database, ktv.ID.Value);

                   if (kInDB != null && kInDB.Count > 0)
                   {
                      KTV kWithSameSinger = kInDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                      if (kWithSameSinger != null)
                      {
                         if (!ktv.EqualsInChinese(kWithSameSinger))
                         {
                            ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = OkeDBHelper.CloneEntity(ktv) as KTV, OldItem = kWithSameSinger };
                            if (modifiedKTVs.ContainsKey(kWithSameSinger))
                               modifiedKTVs[kWithSameSinger] = modifiedKTV;
                            else
                               modifiedKTVs.Add(kWithSameSinger, modifiedKTV);
                         }
                      }
                      else
                      {
                         if (!idChecked)
                         {
                            idChecked = true;
                            List<Guid> singerIDsInMasterDB = (from k in pair.Value where k.SingerID != null select k.SingerID.Value).ToList();

                            List<KTV> ktvsInDBWithDiffSingerID = (from k in kInDB
                                                                  where k.SingerID != null && !singerIDsInMasterDB.Contains(k.SingerID.Value) 
                                                                  select k).ToList();

                            List<Guid> newSingerIDs = (from id in singerIDsInMasterDB
                                                      where kInDB.FirstOrDefault(k => k.SingerID != null && singerIDsInMasterDB.Contains(k.SingerID.Value)) == null
                                                      select id).ToList();

                            if (ktvsInDBWithDiffSingerID.Count > 0)
                            {
                               int modifiedNumber = 0;
                               if (ktvsInDBWithDiffSingerID.Count >= newSingerIDs.Count)
                               {
                                  modifiedNumber = newSingerIDs.Count;
                               }
                               else
                               {
                                  modifiedNumber = ktvsInDBWithDiffSingerID.Count;
                               }

                               for (int i = 0; i < modifiedNumber; i++)
                               {
                                  ModifiedKTV modifiedKTV = new ModifiedKTV()
                                  {
                                     NewItem = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV,
                                     OldItem = ktvsInDBWithDiffSingerID[i]
                                  };

                                  if (modifiedKTVs.ContainsKey(ktvsInDBWithDiffSingerID[i]))
                                     modifiedKTVs[ktvsInDBWithDiffSingerID[i]] = modifiedKTV;
                                  else
                                     modifiedKTVs.Add(ktvsInDBWithDiffSingerID[i], modifiedKTV);
                               }

                               if (modifiedNumber < newSingerIDs.Count)
                               {
                                  for (int i = modifiedNumber; i < newSingerIDs.Count; i++)
                                  {
                                     ModifiedKTV modifiedKTV = new ModifiedKTV()
                                     {
                                        NewItem = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV,
                                        OldItem = null,
                                     };

                                     modifiedKTVs.Add(modifiedKTV.NewItem, modifiedKTV);
                                  }
                               }
                            }
                            else
                            {
                               for (int i = 0; i < newSingerIDs.Count; i++)
                               {
                                  ModifiedKTV modifiedKTV = new ModifiedKTV()
                                  {
                                     NewItem = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV,
                                     OldItem = null,
                                  };

                                  modifiedKTVs.Add(modifiedKTV.NewItem, modifiedKTV);
                               }
                            }
                         }
                      }
                   }

                   //update ktv in masterdb
                   List<KTV> kInMasterDB = FindKTVByID(MasterDatabase, ktv.ID.Value);

                   if (kInMasterDB != null && kInMasterDB.Count > 0)
                   {
                      KTV kWithSameSinger = kInMasterDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                      if (kWithSameSinger != null)
                      {
                         if (!ktv.EqualsInChinese(kWithSameSinger))
                         {  
                            kWithSameSinger.UpdateBy(ktv);
                         }
                      }
                      else
                      {
                         if (!idCheckedInMasterDB)
                         {
                            idCheckedInMasterDB = true;
                            List<Guid> singerIDsInUpdates = (from k in pair.Value where k.SingerID != null select k.SingerID.Value).ToList();

                            List<KTV> ktvsInMasterDBWithDiffSingerID = (from k in kInMasterDB
                                                                  where k.SingerID != null && !singerIDsInUpdates.Contains(k.SingerID.Value)
                                                                  select k).ToList();

                            List<Guid> newSingerIDs = (from id in singerIDsInUpdates
                                                       where kInMasterDB.FirstOrDefault(k => k.SingerID != null && singerIDsInUpdates.Contains(k.SingerID.Value)) == null
                                                       select id).ToList();

                            if (ktvsInMasterDBWithDiffSingerID.Count > 0)
                            {
                               int modifiedNumber = 0;
                               if (ktvsInMasterDBWithDiffSingerID.Count >= newSingerIDs.Count)
                               {
                                  modifiedNumber = newSingerIDs.Count;
                               }
                               else
                               {
                                  modifiedNumber = ktvsInMasterDBWithDiffSingerID.Count;
                               }

                               for (int i = 0; i < modifiedNumber; i++)
                               {
                                  ktvsInMasterDBWithDiffSingerID[i].UpdateBy(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i]));
                               }

                               if (modifiedNumber < newSingerIDs.Count)
                               {
                                  for (int i = modifiedNumber; i < newSingerIDs.Count; i++)
                                  {
                                     KTV newKTV = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV;
                                     newKTVs.Add(newKTV);
                                  }
                               }
                            }
                            else
                            {
                               for (int i = 0; i < newSingerIDs.Count; i++)
                               {
                                  KTV newKTV = OkeDBHelper.CloneEntity(pair.Value.First(k => k.SingerID != null && k.SingerID.Value == newSingerIDs[i])) as KTV;
                                  newKTVs.Add(newKTV);
                               }
                            }
                         }
                      }
                   }
                   else
                   {
                      newKTVs.Add(ktv);
                   }
                }
             }

             #region Add new KTV to master db             
             if (newKTVs.Count > 0)
             {
                string connectionString = MasterDatabase.Connection.ConnectionString;

                SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                if (targetConnection.State != ConnectionState.Open)
                   targetConnection.Open();

                bool modified;
                string message;

                SqlCeCommand writerCmd = new SqlCeCommand("KTV", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (KTV ktv in newKTVs)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateKTVRecord(ref record, ktv, false, out modified, out message);

                   set.Insert(record);
                }

                targetConnection.Close();
             }
             #endregion

             MasterDatabase.SubmitChanges();
          }
          finally
          {
             //clear cache flag
             UseMyOkeDBKTVCache = false;
             UseMasterDBKTVCache = false;
             UseMyOkeDBSingerCache = false;
             UseMasterDBSingerCache = false;
          }
       }

       public void UpdateMyOkeDatabase(
          ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
          ref Dictionary<Singer, ModifiedSinger> modifiedSingers)
       {
          //update myoke database
          lock (this)
          {
             bool singerAdded = false;
             //Database.Refresh(RefreshMode.OverwriteCurrentValues, Database.KTV);
             //Database.Refresh(RefreshMode.OverwriteCurrentValues, Database.Singer);
             //Database.Refresh(RefreshMode.OverwriteCurrentValues, Database.KTVType);

             //update singers
             foreach (ModifiedSinger modifiedSinger in modifiedSingers.Values.Where(m => m.Accepted))
             {
                modifiedSinger.OldItem.UpdateBy(modifiedSinger.NewItem);
             }

             //add new types
             var typeIDs = from m in modifiedKTVs.Values.Where(m => m.Accepted)
                           where m.NewItem.Type.HasValue
                           select m.NewItem.Type.Value;

             List<Guid> existingTypeIDs = (from t in Database.KTVType select t.ID).ToList();
             List<KTVType> newTypes = new List<KTVType>();
             foreach (Guid missingID in typeIDs.Except(existingTypeIDs))
             {
                KTVType newType = MasterDatabase.KTVType.First(t => t.ID == missingID);
                newTypes.Add(OkeDBHelper.CloneEntity(newType) as KTVType);
             }
             if (newTypes.Count > 0)
             {
                Database.KTVType.InsertAllOnSubmit(newTypes);
             }

             //add new singers
             var singerIDs = from m in modifiedKTVs.Values.Where(m => m.Accepted)
                             where m.NewItem.SingerID.HasValue
                             select m.NewItem.SingerID.Value;

             List<Guid> existingSingerIDs = (from t in Database.Singer select t.ID).ToList();
             List<Singer> newSingers = new List<Singer>();
             foreach (Guid missingID in singerIDs.Except(existingSingerIDs))
             {
                Singer newSinger = MasterDatabase.Singer.First(t => t.ID == missingID);
                newSingers.Add(OkeDBHelper.CloneEntity(newSinger) as Singer);
             }
             if (newSingers.Count > 0)
             {
                Database.Singer.InsertAllOnSubmit(newSingers);
                singerAdded = true;
             }

             //update ktvs
             foreach (ModifiedKTV modifiedKTV in modifiedKTVs.Values.Where(m => m.Accepted))
             {
                modifiedKTV.OldItem.UpdateBy(modifiedKTV.NewItem);
             }

             Database.SubmitChanges();
             if(singerAdded)
               TriggerSingerAddedRemovedEvent();
          }
       }

       /// <summary>
       /// used by db update manager to merge db changes
       /// </summary>
       /// <param name="updateDatabase"></param>
       /// <param name="modifiedKTVs"></param>
       /// <param name="modifiedSingers"></param>
       /// <param name="allTypes"></param>
       /// <param name="singerMapping"></param>
       /// <param name="contributor"></param>
       /// <param name="updateIgnored"></param>
       public void GetMasterDatabaseChanges(OkeDB updateDatabase,
         ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
         ref Dictionary<Singer, ModifiedSinger> modifiedSingers,
         ref List<KTVType> allTypes,
         ref Dictionary<Guid, Guid> singerMapping,
         string contributor,
         Guid source,
         out bool updateIgnored,
         out bool updateBlocked)
       {
          lock (this)
          {
             updateIgnored = false;
             updateBlocked = false;

             HashSet<Guid> ignoredSingerIDs = new HashSet<Guid>();

             //clean up records that song name and singer name are the same
             Singer unknownSinger = updateDatabase.Singer.FirstOrDefault(s=>s.ID == OkeDBHelper.UnknowSingerID);
             if(unknownSinger == null)
             {
                unknownSinger = new Singer()
                {
                   ID = OkeDBHelper.UnknowSingerID,
                };
                updateDatabase.Singer.InsertOnSubmit(unknownSinger);
             }

             if (null != updateDatabase.KTV.FirstOrDefault(k => SqlMethods.Like(k.Language, "%indonesia%")))
             {
                updateIgnored = true;
                return;
             }

             if (null != updateDatabase.KTV.FirstOrDefault(k => SqlMethods.Like(k.SongName, "id")))
             {
                updateIgnored = true;
                return;
             }

             if (null != updateDatabase.Singer.FirstOrDefault(s => SqlMethods.Like(s.Name, "%indonesia%")))
             {
                updateIgnored = true;
                return;
             }

             if (null != updateDatabase.Singer.FirstOrDefault(s => SqlMethods.Like(s.Name, "%#%")))
             {
                updateIgnored = true;
                return;
             }

             bool newSingerAdded = false;

             //ignore singer with name in numbers
             foreach (Singer singer in updateDatabase.Singer.ToList())
             {
                if (singer.Name == null)
                {
                   updateBlocked = true;
                   return;
                }
                else
                {
                   if (singer.Name.StartsWith(" ") || singer.Name.EndsWith(" "))
                   {
                      newSingerAdded = true;
                      singer.Name = singer.Name.Trim();
                   }

                   foreach (char c in singer.Name)
                   {
                      if(Char.IsDigit(c))
                      {
                         updateBlocked = true;
                         return;
                      }
                   }
                }

                if (singer.Acronym == null)
                {
                   updateBlocked = true;
                   return;
                }
                else
                {
                   foreach (char c in singer.Acronym.ToUpperInvariant())
                   {

                      if ( c < 'A' || c > 'Z')
                      {
                         updateBlocked = true;
                         return;
                      }
                   }
                }


                bool ignoreSinger = false;
                int number;
                if (int.TryParse(singer.Name, out number))
                {
                   if (!OkeDBHelper.SingerWithNumberName.Contains( number))
                   {
                      ignoreSinger = true;
                   }
                }

                if (singer.Name.Length == 1 && singer.Name.ToUpperInvariant()[0] <= 'Z' && singer.Name.ToUpperInvariant()[0] >= 'A')
                {
                   ignoreSinger = true;
                }

                if(singer.Name == "未知" || singer.Name == "匿名")
                   ignoreSinger = true;

                if (ignoreSinger)
                {
                   if (!ignoredSingerIDs.Contains(singer.ID))
                      ignoredSingerIDs.Add(singer.ID);
                }
             }

             foreach (KTV ktv in updateDatabase.KTV.ToList())
             {
                if (ktv.Singer == null)
                {
                   ktv.Singer = unknownSinger;
                }
                else if (ignoredSingerIDs.Contains(ktv.SingerID.Value))
                {
                   ktv.Singer = unknownSinger;
                }
                else if (ktv.Singer != null &&
                   ktv.SongName == ktv.Singer.Name)
                {
                   if (!ignoredSingerIDs.Contains(ktv.SingerID.Value))
                      ignoredSingerIDs.Add(ktv.Singer.ID);
                   ktv.Singer = unknownSinger;

                   //for now
                   updateIgnored = true;
                   return;
                }
             }

             //handle name with contains _ vs              
             Dictionary<string, Singer> existingSingers = new Dictionary<string,Singer>(StringComparer.InvariantCultureIgnoreCase);
             foreach (Singer singer in updateDatabase.Singer.ToList())
             {
                if(ignoredSingerIDs.Contains(singer.ID))
                   continue;

                if (!existingSingers.ContainsKey(singer.Name))
                   existingSingers.Add(singer.Name, singer);
             }
             foreach (Singer singer in updateDatabase.Singer.ToList())
             {
                if (ignoredSingerIDs.Contains(singer.ID))
                   continue;

                if (singer.ID == OkeDBHelper.UnknowSingerID)
                {
                   singer.Name = string.Empty;
                   singer.Acronym = string.Empty;
                   singer.Type = null;
                }

                if (singer.Name.HasChineseChar() &&
                   (singer.Name.IndexOfAny(new char[] { '_', '/', ',', '&', '^', '+', ' ' }) >= 0 ||
                   singer.Name.ToUpperInvariant().Contains("VS") ||
                   singer.Name.Contains("、") ||
                   singer.Name.Contains("／")))
                {
                   //break name into a list of singer names
                   List<string> names = singer.Name.Split(new string[] { "_", "/", ",", "&", "+", "vs", "VS", "^", "、", "／", " " },
                      StringSplitOptions.RemoveEmptyEntries).ToList();
                   names = (from name in names
                            where !string.IsNullOrEmpty(name.Trim())
                            select name.Trim()).ToList();
                   
                   List<Singer> singers = new List<Singer>();
                   foreach (string name in names)
                   {                      
                      if (!existingSingers.ContainsKey(name))
                      {
                         Singer newSinger = OkeDBHelper.CloneEntity(singer) as Singer;
                         newSinger.Name = name;
                         updateDatabase.Singer.InsertOnSubmit(newSinger);
                         singers.Add(newSinger);
                         newSingerAdded = true;
                      }
                      else
                      {
                         singers.Add(existingSingers[name]);
                      }
                   }

                   List<KTV> ktvs = updateDatabase.KTV.Where(k => k.SingerID == singer.ID).ToList();
                   foreach (KTV ktv in ktvs)
                   {
                      List<KTV> newKTVs = new List<KTV>();
                      foreach (Singer s in singers)
                      {
                         KTV k = OkeDBHelper.CloneEntity(ktv) as KTV;
                         k.SingerID = s.ID;
                         newKTVs.Add(k);
                      }
                      updateDatabase.KTV.InsertAllOnSubmit(newKTVs);
                   }
                   updateDatabase.KTV.DeleteAllOnSubmit(ktvs);
                }
                else if (singer.Name.Contains("-") && 
                   singer.Name.HasChineseChar())
                {
                   string[] names = singer.Name.Split('-');
                   string name = names[0].Trim();
                   if (!string.IsNullOrEmpty(name))
                   {
                      Singer sInMaster = FindSingerByName(MasterDatabase, name.ToSimplifiedChinese());
                      if (sInMaster != null)
                      {
                         singer.Name = name;
                         //to force to SubmitChanges
                         newSingerAdded = true;
                      }
                   } 
                }
             }
             if (newSingerAdded)
             {
                updateDatabase.SubmitChanges();
             }

             List<Singer> singersTobeDeleted = new List<Singer>();
             foreach (Singer singer in updateDatabase.Singer.ToList())
             {
                if (ignoredSingerIDs.Contains(singer.ID))
                   continue;

                if (singer.ID == OkeDBHelper.UnknowSingerID)
                   singer.Name = string.Empty;

                Singer sInMaster = FindSingerByID(MasterDatabase, singer.ID);
                if (sInMaster == null)
                {
                   sInMaster = FindSingerByName(MasterDatabase, singer.Name.ToSimplifiedChinese());
                   if (sInMaster != null && !singerMapping.ContainsKey(singer.ID))
                      singerMapping.Add(singer.ID, sInMaster.ID);
                }

                //Singer sInModifiedSingers = modifiedSingers.Keys.FirstOrDefault(s => s.ID == singer.ID);

                Singer clonedSinger = OkeDBHelper.CloneEntity(singer) as Singer;
                clonedSinger.ConvertToSimplifiedChinese();
                clonedSinger.Note = contributor;
                if (sInMaster == null)
                {
                   //check singer in modifiedSingers
                   Singer sInModified = modifiedSingers.Keys.FirstOrDefault(s => s.EqualsInChinese(clonedSinger));
                   if (sInModified != null)
                   {
                      if (sInModified.ID != clonedSinger.ID)
                      {
                         clonedSinger.ID = sInModified.ID;

                         List<KTV> ktvs = updateDatabase.KTV.Where(k => k.SingerID == clonedSinger.ID).ToList();
                         updateDatabase.Singer.InsertOnSubmit(clonedSinger);
                         ktvs.ForEach(k => k.SingerID = clonedSinger.ID);
                         singersTobeDeleted.Add(singer);
                      }
                   }
                   else
                   {
                      ModifiedSinger modifiedSinger = new ModifiedSinger() { NewItem = clonedSinger, OldItem = null, Source = source };
                      if (!string.IsNullOrEmpty(contributor))
                         modifiedSinger.NewItem.Note = contributor;
                      modifiedSingers.Add(clonedSinger, modifiedSinger);
                   }
                }
                else
                {
                   if (!sInMaster.EqualsInChinese(singer))
                   {
                      if (!(sInMaster.Type != 10 && clonedSinger.Type == 10) &&
                         !(sInMaster.Type <= 10 && (clonedSinger.Type == null || clonedSinger.Type > 3)))
                      {
                         ModifiedSinger modifiedSinger = new ModifiedSinger() { NewItem = clonedSinger, OldItem = OkeDBHelper.CloneEntity(sInMaster) as Singer, Source = source };
                         if (modifiedSinger.OldItem.Name.HasChineseChar() != modifiedSinger.NewItem.Name.HasChineseChar())
                         {
                            updateBlocked = true;
                            return;
                         }
                         if (!string.IsNullOrEmpty(modifiedSinger.OldItem.Acronym) &&
                            string.IsNullOrEmpty(modifiedSinger.NewItem.Acronym))
                         {
                            updateBlocked = true;
                            return;
                         }

                         if (!string.Equals(modifiedSinger.OldItem.Name, modifiedSinger.NewItem.Name, StringComparison.InvariantCultureIgnoreCase))
                         {
                            if (!string.IsNullOrEmpty(contributor))
                               modifiedSinger.NewItem.Note = contributor;
                            modifiedSingers.Add(clonedSinger, modifiedSinger);
                         }
                      }
                   }
                }
             }
             if (singersTobeDeleted.Count > 0)
             {
                updateDatabase.Singer.DeleteAllOnSubmit(singersTobeDeleted);
                updateDatabase.SubmitChanges();
             }

             foreach (KTVType type in updateDatabase.KTVType)
             {
                KTVType existingType = allTypes.FirstOrDefault(t => t.ID == type.ID);
                if (existingType == null)
                {
                   allTypes.Add(OkeDBHelper.CloneEntity(type) as KTVType);
                }
             }

             //build dict
             Dictionary<string, KTV> existingKTVs = new Dictionary<string, KTV>();
             
             foreach (KTV ktv in modifiedKTVs.Keys)
             {
                if (ktv.ID == null || ktv.SingerID == null)
                   continue;

                string idString =string.Format("{0} {1}", ktv.ID.Value, ktv.SingerID.Value);
                if (!existingKTVs.ContainsKey(idString))                
                {
                   existingKTVs.Add(idString, ktv);
                }
             }

             List<string> addedIDStrings = new List<string>();
             foreach (KTV ktv in updateDatabase.KTV.ToList())
             {
                if (ktv.Length == null && ktv.Width == null && ktv.Height == null)
                   continue;

                if (!ktv.SingerID.HasValue)
                   continue;

                if (!MediaFileIdentifier.ValidateLID(ktv.ID.Value))
                   continue;

                if (ktv.SingerID.HasValue && ignoredSingerIDs.Contains(ktv.SingerID.Value))
                   continue;

                if (string.Equals(ktv.Language, "zh-hans", StringComparison.InvariantCultureIgnoreCase))
                {
                   ktv.Language = "zh-cn";
                }
                
                string idString = string.Format("{0} {1}", ktv.ID, ktv.SingerID);
                if (existingKTVs.ContainsKey(idString))
                {
                   modifiedKTVs.Remove(existingKTVs[idString]);
                }
                else if (addedIDStrings.Contains(idString))
                   continue;
                else
                   addedIDStrings.Add(idString);
                
                //update ktv in masterdb
                KTV cloneKTV = OkeDBHelper.CloneEntity(ktv) as KTV;
                cloneKTV.ConvertToSimplifiedChinese();

                List<KTV> kInDB = FindKTVByID(MasterDatabase, ktv.ID.Value);
                if (kInDB != null && kInDB.Count > 0)
                {
                   KTV kWithSameSinger = kInDB.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                   
                   if (kWithSameSinger != null)
                   {
                      if (!ktv.EqualsInChinese(kWithSameSinger))
                      {
                         if (ktv.SongName == kWithSameSinger.SongName &&
                            !ktv.SongName.HasChineseChar() &&
                            ktv.Language != kWithSameSinger.Language &&
                            string.Equals(ktv.Language, "zh-CN", StringComparison.InvariantCultureIgnoreCase))
                            continue;

                         ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = cloneKTV, OldItem = OkeDBHelper.CloneEntity(kInDB[0]) as KTV, Source = source };
                         if (!string.IsNullOrEmpty(contributor))
                            modifiedKTV.NewItem.Note = contributor;

                         int number;
                         if (int.TryParse(modifiedKTV.NewItem.SongName, out number))
                         {
                            modifiedKTV.Accepted = false;
                         }

                         modifiedKTVs.Add(modifiedKTV.NewItem, modifiedKTV);
                      }
                   }
                   else
                   {
                      //modify the singer of first ktv by default, could be not correct
                      ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = cloneKTV, OldItem = OkeDBHelper.CloneEntity(kInDB[0]) as KTV, Source = source };
                      if (!string.IsNullOrEmpty(contributor))
                         modifiedKTV.NewItem.Note = contributor;

                      int number;
                      if (int.TryParse(modifiedKTV.NewItem.SongName, out number))
                      {
                         modifiedKTV.Accepted = false;
                      }

                      if(modifiedKTV.NewItem.SingerID == unknownSinger.ID &&
                         modifiedKTV.OldItem.SingerID != unknownSinger.ID)
                         modifiedKTV.Accepted = false;

                      modifiedKTVs.Add(modifiedKTV.NewItem, modifiedKTV);
                   }
                }
                else
                {
                   ModifiedKTV modifiedKTV = new ModifiedKTV() { NewItem = cloneKTV, OldItem = null, Source = source };
                   if (!string.IsNullOrEmpty(contributor))
                      modifiedKTV.NewItem.Note = contributor;

                   int number;
                   if (int.TryParse(modifiedKTV.NewItem.SongName, out number))
                   {
                      modifiedKTV.Accepted = false;
                   }

                   modifiedKTVs.Add(modifiedKTV.NewItem, modifiedKTV);
                }
             }             
          }
       }

       public void BuildMasterOkeDatabaseChanges(
          ref Dictionary<KTV, ModifiedKTV> modifiedKTVs,
          ref Dictionary<Singer, ModifiedSinger> modifiedSingers,
          ref List<KTVType> allTypes,
          ref Dictionary<Guid, Guid> singerMapping)
       {
          List<Singer> singers = new List<Singer>();
          List<KTVType> types = new List<KTVType>();
          List<KTV> ktvs = new List<KTV>();

          //update master database
          lock (this)
          {
             //update singers
             foreach (Singer singer in from item in modifiedSingers.Values.Where(m => m.Accepted) select item.NewItem)
             {
                Singer existSinger = singers.FirstOrDefault(s => s.ID == singer.ID);
                if (existSinger != null)
                {
                   singers.Remove(existSinger);
                }
                singers.Add(singer);
             }
             //singers.AddRange(from m in modifiedSingers.Values where m.Accepted select m.NewItem);
             
             //add new types
             var typeIDs = (from m in modifiedKTVs.Values
                           where m.Accepted && m.NewItem.Type.HasValue
                           select m.NewItem.Type.Value).Distinct();

             foreach (Guid typeID in typeIDs)
             {
                types.Add(allTypes.First(t => t.ID == typeID));
             }

             //update ktvs
             ktvs.AddRange(from m in modifiedKTVs.Values where m.Accepted select m.NewItem);
             foreach (KTV ktv in ktvs)
             {
                 Guid idInMasterDB;
                 if (ktv.SingerID != null &&
                    singerMapping.TryGetValue(ktv.SingerID.Value, out idInMasterDB))
                 {
                    ktv.SingerID = idInMasterDB;
                 }
                
             }

             var allSingers = (from k in ktvs
                               where k.SingerID != null
                               select k.SingerID.Value).Distinct();

             foreach (Guid singerID in allSingers)
             {
                if (singers.FirstOrDefault(s => s.ID == singerID) == null)
                {
                   Singer singer;

                   Guid idInMasterDB;
                   if (singerMapping.TryGetValue(singerID, out idInMasterDB))
                      singer = FindSingerByID(MasterDatabase, idInMasterDB);
                   else
                     singer = FindSingerByID(MasterDatabase, singerID);

                   if (singer == null)
                      singer = modifiedSingers.Keys.FirstOrDefault(item => item.ID == singerID);

                   if (singer == null)
                   {
                      KTV ktv = ktvs.FirstOrDefault(k => k.SingerID == singerID);
                      throw new Exception(string.Format("can't find singer for ktv {0}", ktv.SongName));
                   }

                   singers.Add(singer);
                }
             }

             //delete unknown singer, which is added in okedbaccessor ctor
             Singer unknowsinger = Database.Singer.FirstOrDefault(s => s.ID == OkeDBHelper.UnknowSingerID);
             if (unknowsinger != null)
                Database.Singer.DeleteOnSubmit(unknowsinger);

             //Database.Singer.InsertAllOnSubmit(singers);
             Database.KTVType.InsertAllOnSubmit(types);
             //Database.KTV.InsertAllOnSubmit(ktvs);

             Database.SubmitChanges();

             if (singers.Count > 0 || ktvs.Count > 0)
             {
                #region insert new singer and ktvs
                string connectionString = Database.Connection.ConnectionString;

                SqlCeConnection targetConnection = new SqlCeConnection(connectionString);
                if (targetConnection.State != ConnectionState.Open)
                   targetConnection.Open();

                bool modified;
                string message;

                SqlCeCommand writerCmd = new SqlCeCommand("Singer", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                SqlCeResultSet set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (Singer singer in singers)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateSingerRecord(ref record, singer, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }

                writerCmd = new SqlCeCommand("KTV", targetConnection);
                writerCmd.CommandType = CommandType.TableDirect;
                set = writerCmd.ExecuteResultSet(ResultSetOptions.Updatable);
                foreach (KTV ktv in ktvs)
                {
                   SqlCeUpdatableRecord record = set.CreateRecord();
                   OkeDBHelper.UpdateKTVRecord(ref record, ktv, false, out modified, out message);

                   set.Insert(record);

                   if (modified)
                   {
                      LocalLog.WriteMessage(message);
                   }
                }

                targetConnection.Close();
                #endregion
             }
          }
       }

       /// <summary>
       /// merge updates in Database
       /// </summary>
       /// <param name="updatedKTVs"></param>
       /// <param name="updatedSingers"></param>
       /// <param name="updatedKTVTypes"></param>
       public void GetUpdates(
          ref Dictionary<Guid, List<KTV>> updatedKTVs,
          ref Dictionary<Guid, Singer> updatedSingers,
          ref Dictionary<Guid, KTVType> updatedKTVTypes)
       {
          foreach (Singer singer in Database.Singer)
          {
             if (updatedSingers.ContainsKey(singer.ID))
                updatedSingers[singer.ID] = singer;
             else
                updatedSingers.Add(singer.ID, singer);
          }

          foreach (KTVType type in Database.KTVType)
          {
             if (updatedKTVTypes.ContainsKey(type.ID))
                updatedKTVTypes[type.ID] = type;
             else
                updatedKTVTypes.Add(type.ID, type);
          }

          foreach (KTV ktv in Database.KTV)
          {
             List<KTV> ktvs;
             if (!updatedKTVs.TryGetValue(ktv.ID.Value, out ktvs))
             {
                ktvs = new List<KTV>();
                updatedKTVs.Add(ktv.ID.Value, ktvs);
             }
             if (ktvs.Count > 0)
             {
                KTV kWithSameSinger = ktvs.FirstOrDefault(k => k.SingerID == ktv.SingerID);
                if (kWithSameSinger != null)
                {
                   ktvs.Remove(kWithSameSinger);
                }
                //potential issue with multiple singers                
             }
             ktvs.Add(ktv);             
          }
       }

       public KTVTag CreateKTVTag(Guid ktvID, int singerCount)
       {
          Tag tag = null;
          if (singerCount == 2)
          {
             tag = Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_Twosome);
          }
          else if (singerCount == 3)
          {
             tag = Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_Threesome);
          }
          else
          {
             tag = Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_MultipleSingers);
          }

          if (tag != null)
          {
             KTVTag tagging = new KTVTag()
             {
                KTVID = ktvID,
                OkerID = CurrentOker.ID,
                TagID = tag.ID,
             };
             return tagging;
          }

          return null;
       }

       public void BuildMyOkeDBSingerCache()
       {
          BuildSingerCache(Database, ref _singerByNameCacheMyOkeDB, ref _singerByIDCacheMyOkeDB);
          UseMyOkeDBSingerCache = true;
       }

       public void BuildMultiSingerMapping()
       {
          try
          {
             var ids = Database.KTV
                 .Select(k => new { SongID = k.ID, SingID = k.SingerID })
                 .Where(v => v.SongID.HasValue && v.SingID.HasValue)
                 .OrderBy(v => v.SongID.GetValueOrDefault(Guid.Empty))
                 .ToList();
             SongWithMultiSingerMapping = new Dictionary<Guid, List<Guid>>();

             if (ids.Count > 0)
             {
                int i = 0;
                List<Guid> singerIDs = new List<Guid>();
                Guid? currentSongID = ids[0].SongID;
                while (i < ids.Count - 1)
                {
                   i++;
                   if (currentSongID == null)
                   {
                      currentSongID = ids[i].SongID.Value;
                      singerIDs = new List<Guid>();
                      singerIDs.Add(ids[i].SingID.Value);
                   }
                   else if (currentSongID == ids[i].SongID.Value)
                   {
                      singerIDs.Add(ids[i].SingID.Value);
                   }
                   else
                   {
                      if (singerIDs.Count > 1)
                      {
                         SongWithMultiSingerMapping[currentSongID.Value] = singerIDs;
                      }
                      currentSongID = null;
                   }
                }
             }
          }
          catch (Exception ex)
          {
             SongWithMultiSingerMapping = new Dictionary<Guid, List<Guid>>();
             ExceptionHandler.HandleException(ex);
          }
       }

       public void UpdateMultiSingerMapping(Guid oldKTVID, Guid ktvID, List<Guid> singerIDs)
       {
          if (SongWithMultiSingerMapping.ContainsKey(oldKTVID))
             SongWithMultiSingerMapping.Remove(oldKTVID);

          if (singerIDs == null)
          {
             singerIDs = (from k in Database.KTV.Where(k => k.ID == ktvID) where k.SingerID != null select k.SingerID.Value).ToList();
          }

          if (singerIDs.Count > 1)
             SongWithMultiSingerMapping[ktvID] = singerIDs;
       }

       public void SaveKTVSingerChange(KTV ktv, List<Singer> singers)
       {
          List<KTV> existingKTVs = Database.KTV.Where(k => k.ID == ktv.ID).ToList();
          List<Guid> existingSingerIDs = (from k in existingKTVs where k.SingerID != null select k.SingerID.Value).ToList();
          List<Guid> newSingerIDs = (from s in singers select s.ID).ToList();

          List<Guid> singersTobeRemoved = existingSingerIDs.Except(newSingerIDs).ToList();
          List<Guid> singersTobeAdded = newSingerIDs.Except(existingSingerIDs).ToList();

          if (singersTobeAdded.Count == 0 && singersTobeRemoved.Count == 0)
             return;

          if (singersTobeRemoved.Count > 0)
          {
             foreach (KTV k in existingKTVs)
             {
                if (singersTobeRemoved.Contains(k.SingerID.Value))
                   Database.KTV.DeleteOnSubmit(k);
             }
          }

          if (singersTobeAdded.Count > 0)
          {
             foreach (Guid singerID in singersTobeAdded)
             {
                Singer singer = Database.Singer.FirstOrDefault(s => s.ID == singerID);
                //check if database has the singer
                if (singer == null)
                {
                   singer = singers.First(s => s.ID == singerID);

                   singer = AddSinger(singer);
                }

                KTV newKTV = OkeDBHelper.CloneEntity(ktv) as KTV;
                newKTV.Singer = singer;

                Database.KTV.InsertOnSubmit(newKTV);                
             }
             Database.SubmitChanges();
          }

          UpdateMultiSingerMapping(ktv.ID.Value, ktv.ID.Value, newSingerIDs);
       }

       public Singer AddSinger(Singer singer, bool submitChange = true, bool skipClone = false)
       {
          if (!skipClone)
             singer = OkeDBHelper.CloneEntity(singer) as Singer;
          Database.Singer.InsertOnSubmit(singer);
          if (submitChange)
             Database.SubmitChanges();

          //update singer cache
          _singerByIDCacheMyOkeDB[singer.ID] = singer;
          _singerByNameCacheMyOkeDB[singer.Name] = singer;
          return singer;
       }

       public void BuildMasterDBSingerCache()
       {
          BuildSingerCache(MasterDatabase, ref _singerByNameCacheMasterDB, ref _singerByIDCacheMasterDB);
          UseMasterDBSingerCache = true;
       }

       public void BuildMyOkeDBKTVCache()
       {
          BuildKTVCache(Database, ref _ktvByIDCacheMyOkeDB);
          UseMyOkeDBKTVCache = true;
       }

       public void BuildMasterDBKTVCache()
       {
          BuildKTVCache(MasterDatabase, ref _ktvByIDCacheMasterDB);
          UseMasterDBKTVCache = true;          
       }

       public void BuildMyOkeDBKTVTypeCache()
       {          
          BuildKTVTypeCache(Database, ref _ktvTypeByIDCacheMyOkeDB, ref _ktvTypeByNameCacheMyOkeDB);
          UseMyOkeDBKTVTypeCache = true;
       }

       public void BuildMasterDBKTVTypeCache()
       {
          BuildKTVTypeCache(MasterDatabase, ref _ktvTypeByIDCacheMasterDB, ref _ktvTypeByNameCacheMasterOkeDB);
          UseMasterDBKTVTypeCache = true;
       }

       private void BuildSingerCache(OkeDB database, 
          ref Dictionary<string, Singer> cacheByName, 
          ref Dictionary<Guid, Singer> cacheByID)
       {
          cacheByName.Clear();
          cacheByID.Clear();
          foreach (Singer singer in database.Singer.ToList())
          {
             string n1 = singer.Name.ToSimplifiedChinese();
             if (n1 == null)
                n1 = singer.Name;                

             string n2 = singer.Name.ToTraditionalChinese();
             if (n2 == null)
                n2 = singer.Name;

             if (n1 != null && !cacheByName.ContainsKey(n1))
             {
                cacheByName.Add(n1, singer);
                if (n1 != n2 && n2 != null && !cacheByName.ContainsKey(n2))
                {
                   cacheByName.Add(n2, singer);
                }
             }

             cacheByID.Add(singer.ID, singer);
          }
       }

       private void BuildKTVCache(OkeDB database,
          ref Dictionary<Guid, List<KTV>> cacheByID)
       {
          cacheByID.Clear();
          foreach (KTV ktv in database.KTV.ToList())
          {
             List<KTV> ktvs;
             if (!cacheByID.TryGetValue(ktv.ID.Value, out ktvs))
             {
                ktvs = new List<KTV>();
                cacheByID.Add(ktv.ID.Value, ktvs);
             }
             ktvs.Add(ktv);
          }
       }

       private void BuildKTVTypeCache(OkeDB database,
          ref Dictionary<Guid, KTVType> cacheByID,
          ref Dictionary<string, KTVType> cacheByName)
       {
          cacheByID.Clear();
          foreach (KTVType type in database.KTVType)
          {
             cacheByID.Add(type.ID, type);
             cacheByName[type.Name] = type;
          }
       }

       public Singer FindSingerByID(OkeDB databse, Guid id)
       {
          if (databse == null)
             return null;

          Singer singer = null;
          if (databse == Database)
          {
             if (UseMyOkeDBSingerCache)
                _singerByIDCacheMyOkeDB.TryGetValue(id, out singer);
             else
                singer = Q_FindSingerByID(databse, id);
          }
          else
          {
             if (UseMasterDBSingerCache)
                _singerByIDCacheMasterDB.TryGetValue(id, out singer);
             else
                singer = Q_FindSingerByID(databse, id);
          }

          return singer;
       }

       public string GetSingerNameByID(OkeDB databse, Guid id)
       {
          Singer singer = FindSingerByID(databse, id);
          if (singer == null)
             return id.ToString();
          else
             return singer.Name;
       }

       public List<KTV> FindKTVByID(OkeDB databse, Guid id)
       {
          if (databse == null)
             return null;

          List<KTV> ktvs = null;
          
          if (databse == Database)
          {
             if (UseMyOkeDBKTVCache)
                _ktvByIDCacheMyOkeDB.TryGetValue(id, out ktvs);
             else
                ktvs = Q_FindKTVsByID(databse, id).ToList();
          }
          else
          {
             if (UseMasterDBKTVCache)
                _ktvByIDCacheMasterDB.TryGetValue(id, out ktvs);
             else
                ktvs = Q_FindKTVsByID(databse, id).ToList();
          }

          return ktvs;
       }

       public KTVType FindKTVTypeByID(OkeDB databse, Guid id)
       {
          KTVType type = null;
          if (databse == Database)
          {
             if (UseMyOkeDBKTVTypeCache)
                _ktvTypeByIDCacheMyOkeDB.TryGetValue(id, out type);
             else
                type = databse.KTVType.FirstOrDefault(t => t.ID == id);
          }
          else
          {
             if (UseMasterDBKTVTypeCache)
                _ktvTypeByIDCacheMasterDB.TryGetValue(id, out type);
             else
                type = databse.KTVType.FirstOrDefault(t => t.ID == id);
          }

          return type;

       }

       public void ClearAllCache()
       {
          UseMasterDBKTVCache = false;
          UseMasterDBKTVTypeCache = false;
          UseMasterDBSingerCache = false;
          UseMyOkeDBKTVCache = false;
          UseMyOkeDBKTVTypeCache = false;
          UseMyOkeDBSingerCache = false;
       }

       public void ReloadMasterDB()
       {
          if (MasterDatabase != null)
          {
             try
             {
                MasterDatabase.Connection.Close();
                MasterDatabase.Dispose();
                MasterDatabase = null;
             }
             catch { }
          }

          MasterDatabase = new OkeDB(MasterDBConnectionString);

          BuildMasterDBKTVCache();
          BuildMasterDBKTVTypeCache();
          BuildMasterDBSingerCache();
       }

       public void ReloadMyDB(bool submit = true, string newDBFile = null, bool triggerUIUpdateEvent = true)
       {
          if (submit)
          {
             try
             {
                Database.SubmitChanges();
             }
             catch (Exception ex)
             {
                if (ex.Message != "Row not found or changed.")
                   ExceptionHandler.HandleException(ex);
             }
          }

          KTVSearchCache.Clear();

          if(!string.IsNullOrEmpty(newDBFile))
             MyDBConnectionString = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(newDBFile).Replace("'", "''"));

          Database = new OkeDB(MyDBConnectionString);

          BuildMyOkeDBKTVCache();
          BuildMyOkeDBKTVTypeCache();
          BuildMyOkeDBSingerCache();

          if (_currentOker != null)
          {
             _currentOker = Database.Oker.FirstOrDefault(o => o.ID == _currentOker.ID);
             if (_currentOker == null)
             {
                LocalLog.WriteMessage("current user is null after reloading database!");
             }
          }

          _tagMyFavorite = null;

          BuildMyFavoriteKTVCache();
          BuildMyFavoriteMediaClipCache();
          BuildMyFavoriteMyPerformanceCache();
          BuildMyFavoriteSingerCache();

          if (triggerUIUpdateEvent)
             TriggerDatabaseRebuiltdEvent();
       }

       public void DeleteSelectedKTVs(List<KTV> selectedKTVs)
       {
          bool deleteOnSubmitCalled = false;

          List<KTVPick> picks = new List<KTVPick>();
          List<KTVTag> tags = new List<KTVTag>();
          List<KTVRating> ratings = new List<KTVRating>();

          if (selectedKTVs.Count == Database.KTV.Count())
          {
             picks.AddRange(Database.KTVPick);
             tags.AddRange(Database.KTVTag);
             ratings.AddRange(Database.KTVRating);
          }
          else if (selectedKTVs.Count > 50)
          {
             bool hasPicks = Database.KTVPick.Count() > 0;
             bool hasRatings = Database.KTVRating.Count() > 0;

             //build tag dictionary
             Dictionary<Guid, List<KTVTag>> allTags = new Dictionary<Guid, List<KTVTag>>();
             foreach (KTVTag tag in Database.KTVTag)
             {
                List<KTVTag> taglist;
                if (!allTags.TryGetValue(tag.KTVID, out taglist))
                {
                   taglist = new List<KTVTag>();
                   allTags.Add(tag.KTVID, taglist);
                }
                taglist.Add(tag);
             }

             foreach (KTV k in selectedKTVs)
             {
                if (hasPicks)
                   picks.AddRange(Database.KTVPick.Where(r => r.KTVID == k.ID.Value).ToList());

                List<KTVTag> taglist;
                if (k.ID.HasValue && allTags.TryGetValue(k.ID.Value, out taglist))
                   tags.AddRange(taglist);

                if (hasRatings)
                   ratings.AddRange(Database.KTVRating.Where(t => t.KTVID == k.ID.Value).ToList());
             }
          }
          else
          {
             bool hasPicks = Database.KTVPick.Count() > 0;
             bool hasRatings = Database.KTVRating.Count() > 0;

             foreach (KTV k in selectedKTVs)
             {
                if (hasPicks)
                   picks.AddRange(Database.KTVPick.Where(r => r.KTVID == k.ID.Value).ToList());

                tags.AddRange(Database.KTVTag.Where(t => t.KTVID == k.ID.Value).ToList());

                if (hasRatings)
                   ratings.AddRange(Database.KTVRating.Where(t => t.KTVID == k.ID.Value).ToList());
             }

             tags = tags.Distinct().ToList();
          }

          //delete tag and pick
          bool rebuildDBPending = false;
          if (picks.Count > 0)
          {
             deleteOnSubmitCalled = true;
             Database.KTVPick.DeleteAllOnSubmit(picks);
          }
          if (tags.Count > 0)
          {
             deleteOnSubmitCalled = true;
             Database.KTVTag.DeleteAllOnSubmit(tags);
          }
          if (ratings.Count > 0)
          {
             deleteOnSubmitCalled = true;
             Database.KTVRating.DeleteAllOnSubmit(ratings);
          }
          
          if (selectedKTVs.Count > 0)
          {
             if (selectedKTVs.Count >= 1)
             {
                List<int> sids = (from k in selectedKTVs
                                  select k.SID).OrderBy(id => id).ToList();

                rebuildDBPending = true;
                string sqlCmdEqual = @"DELETE from KTV where SID={0}";
                string sqlCmdBetween = @"DELETE from KTV where SID>={0} AND SID<={1}";

                int min = sids[0];
                int max = sids[0];
                int index = 0;
                while (index < sids.Count)
                {
                   while (index < sids.Count - 1 &&
                      max == sids[index])
                   {
                      index++;
                      max = sids[index];                      
                   }

                   if (min == max)
                      Database.ExecuteCommand(string.Format(sqlCmdEqual, min));
                   else
                      Database.ExecuteCommand(string.Format(sqlCmdBetween, min, max));

                   index++;
                   if (index < sids.Count)
                   {
                      min = sids[index];
                      max = sids[index];                      
                   }
                }

                //removed, as it might take long time. db will be reloaded later anyway
                //Database.Refresh(RefreshMode.KeepChanges, Database.KTV);
             }
             else
             {
                //this will never be called, used to have error "Cannot remove an entity that has not been attached"
                Database.KTV.DeleteAllOnSubmit(selectedKTVs);
                deleteOnSubmitCalled = true;

             }
          }
          try
          {
             if (deleteOnSubmitCalled)
                Database.SubmitChanges();

             LuceneSearchKTV.DeleteDocs((from k in selectedKTVs select k.SID).ToList());

             if (rebuildDBPending)
             {
                ReloadMyDB();
             }
          }
          catch (Exception ex)
          {
             try
             {
                selectedKTVs.ForEach(k =>
                    Database.Refresh(System.Data.Linq.RefreshMode.KeepChanges, k));
                Database.SubmitChanges();
             }
             catch
             {
                ExceptionHandler.HandleException(ex);
             }
          }

          TriggerKTVAddedRemovedEvent();
       }

       public void DeleteSelectedKTVsAndFiles(List<KTV> ktvs, out int deletedFileCount)
       {
          List<string> files = (from k in ktvs select k.Path).ToList();
          DeleteSelectedKTVs(ktvs);

          deletedFileCount = 0;

          foreach (string file in files)
          {
             if (string.IsNullOrEmpty(file) || !File.Exists(file))
             {
                LocalLog.WriteMessage(string.Format("File does not exists: {0}", file));
                continue;
             }

             try
             {
                File.Delete(file);
                string kscFile = file.Substring(0, file.Length - Path.GetExtension(file).Length) + ".ksc";
                if (File.Exists(kscFile))
                   File.Delete(kscFile);

                deletedFileCount++;
             }
             catch (Exception ex)
             {
                LocalLog.WriteMessage(ex);
             }
          }
       }

       public void DeleteKTVType(KTVType type)
       {
          Database.ExecuteCommand(string.Format(@"UPDATE KTV SET Type = NULL WHERE Type='{0}'", type.ID));
          Database.ExecuteCommand(string.Format(@"DELETE from KTVType where ID='{0}'", type.ID));
       }

       #region AirRemote related updates
       public void AddDBUpdate(KTV modifiedKV, MediaClip modifiedMediaClip, MyPerformance modifiedMyPerf, Singer modifiedSinger)
       {
          lock (_dbUpdateLock)
          {
             foreach (DBUpdate update in DBUpdates.Values)
             {
                if (modifiedKV != null)
                   update.UpdatedKTVs.Add(new KTVContract(modifiedKV));
                if (modifiedMediaClip != null)
                   update.UpdatedMediaClips.Add(new MediaClipContract(modifiedMediaClip));
                if (modifiedMyPerf != null)
                   update.UpdatedMyPerformances.Add(new MyPerformanceContract(modifiedMyPerf));
                if (modifiedSinger != null)
                   update.UpdatedSingers.Add(new SingerContract(modifiedSinger));
             }
          } 
       }

       public DBUpdate GetDBUpdate(Guid systemID)
       {
          DBUpdate update = new DBUpdate();
          lock (_dbUpdateLock)
          {
             if (DBUpdates.ContainsKey(systemID))
             {
                update.UpdatedKTVs.AddRange(DBUpdates[systemID].UpdatedKTVs);
                update.UpdatedSingers.AddRange(DBUpdates[systemID].UpdatedSingers);
                update.UpdatedMediaClips.AddRange(DBUpdates[systemID].UpdatedMediaClips);
                update.UpdatedMyPerformances.AddRange(DBUpdates[systemID].UpdatedMyPerformances);
             }
          }

          return update;
       }

       public void ClearDBUpdates(Guid systemID)
       {
          lock (_dbUpdateLock)
          {
             if (DBUpdates.ContainsKey(systemID))
                DBUpdates[systemID].ClearAll();
          }
       }

       public void Signup4DBUpdate(Guid systemID)
       {
          lock (_dbUpdateLock)
          {
             if (!DBUpdates.ContainsKey(systemID))
             {
                DBUpdates.Add(systemID, new DBUpdate());
             }
          }
       }

       public bool HasDBUpdate(Guid systemID)
       {
          bool hasUpdate = false;
          lock (_dbUpdateLock)
          {
             if (DBUpdates.ContainsKey(systemID))
             {
                hasUpdate = DBUpdates[systemID].HasUpdate();
             }
          }

          return hasUpdate;
       }

       public void UpdateKTVWithContract(KTVContract contract)
       {
          KTV ktv = Database.KTV.FirstOrDefault(k => k.SID == contract.SID);
          if (ktv == null)
          {
             ktv = new KTV();
             Database.KTV.InsertOnSubmit(ktv);
          }

          ktv.ID = contract.ID;
          ktv.AidAcc = contract.AidAcc;
          ktv.AidOrg = contract.AidOrg;
          ktv.AudioDelay = contract.AudioDelay;
          ktv.AudioTrackNum = contract.AudioTrackNum;
          ktv.Codec = contract.Codec;
          ktv.DateCreated = contract.DateCreated;
          ktv.DateLastHit = contract.DateLastHit;
          ktv.FPS = contract.FPS;
          ktv.GUID = contract.GUID;
          ktv.Height = contract.Height;
          ktv.HitCount = contract.HitCount;
          ktv.Language = contract.Language;
          ktv.Length = contract.Length;
          ktv.Modified = contract.Modified;
          ktv.Note = contract.Note;
          ktv.Path = contract.Path;
          ktv.Rating = contract.Rating;

          if (contract.SingerID != null)
          {
             Singer singer = Database.Singer.FirstOrDefault(s => s.ID == contract.SingerID.Value);
             if (singer != null)
                ktv.Singer = singer;
          }

          ktv.SongAcronym = contract.SongAcronym;
          ktv.SongName = contract.SongName;
          //ktv.Type = contract.Type;
          ktv.Version = contract.Version;
          ktv.VolumeAdjust = contract.VolumeAdjust;
          ktv.Width = contract.Width;
          ktv.AudioTracks = contract.AudioTracks;

          //check if Type exists
          if (ktv.Type != contract.Type && contract.Type.HasValue)
          {
             KTVType type = Database.KTVType.FirstOrDefault(t => t.ID == contract.Type.Value);
             if (type != null)
                ktv.Type = contract.Type;
          }

          Database.SubmitChanges();
       }

       public void UpdateMediaClipWithContract(MediaClipContract contract)
       {
          MediaClip mediaClip = Database.MediaClip.FirstOrDefault(k => k.SID == contract.SID);
          if (mediaClip == null)
          {
             mediaClip = new MediaClip();
             mediaClip.SID = contract.SID;
             Database.MediaClip.InsertOnSubmit(mediaClip);
          }

          mediaClip.Acronym = contract.Acronym;
          mediaClip.Alias = contract.Alias;
          mediaClip.AudioDelay = contract.AudioDelay;
          mediaClip.AudioTracks = contract.AudioTracks;
          mediaClip.Codec = contract.Codec;
          mediaClip.DateLastHit = contract.DateLastHit;
          mediaClip.DateRecorded = contract.DateRecorded;
          mediaClip.GUID = contract.GUID;
          mediaClip.Height = contract.Height;
          mediaClip.HitCount = contract.HitCount;
          mediaClip.ID = contract.ID;
          mediaClip.Language = contract.Language;
          mediaClip.Length = contract.Length;
          mediaClip.Modified = contract.Modified;
          mediaClip.Name = contract.Name;
          mediaClip.Note = contract.Note;
          mediaClip.Path = contract.Path;
          mediaClip.Rating = contract.Rating;
          mediaClip.Type = contract.Type;
          mediaClip.Version = contract.Version;
          mediaClip.VolumeAdjust = contract.VolumeAdjust;
          mediaClip.Width = contract.Width;

          Database.SubmitChanges();
       }

       public void UpdateSingerWithContract(SingerContract contract)
       {
          bool singerAdded = false;
          Singer singer = Database.Singer.FirstOrDefault(k => k.ID == contract.ID);
          if (singer == null)
          {
             singer = new Singer();
             singer.ID = contract.ID;
             Database.Singer.InsertOnSubmit(singer);
             singerAdded = true;
          }

          singer.Acronym = contract.Acronym;
          singer.Alias = contract.Alias;
          singer.Modified = contract.Modified;
          singer.Name = contract.Name;
          singer.Note = contract.Note;
          singer.Type = contract.Type;
          singer.Version = contract.Version;

          Database.SubmitChanges();
          if (singerAdded)
             TriggerSingerAddedRemovedEvent();
       }

       public void UpdateMyPerformanceWithContract(MyPerformanceContract contract)
       {
          MyPerformance myperf = Database.MyPerformance.FirstOrDefault(k => k.ID == contract.ID);
          if (myperf == null)
          {
             myperf = new MyPerformance();
             myperf.ID = contract.ID;
             Database.MyPerformance.InsertOnSubmit(myperf);
          }

          myperf.DateLastHit = contract.DateLastHit;
          myperf.DateRecorded = contract.DateRecorded;
          myperf.HitCount = contract.HitCount;
          myperf.KTVID = contract.KTVID;
          myperf.Length = contract.Length;
          myperf.Note = contract.Note;
          myperf.OkerID = contract.OkerID;
          myperf.Path = contract.Path;
          myperf.Rating = contract.Rating;
          myperf.Uploaded = contract.Uploaded;
          myperf.Url = contract.Url;
          myperf.VideoPath = contract.VideoPath;

          Database.SubmitChanges();
       }
       
       #endregion

       public bool IsMyFavorite(Singer singer)
       {
          //Tag myFavSingerTag = Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_MyFavorite &&
          //   t.OkerID == _currentOker.ID);
          //if (myFavSingerTag == null)
          //   return false;
                    
          //if (Database.SingerTag.FirstOrDefault(t => t.SingerID == singer.ID && t.TagID == myFavSingerTag.ID) != null)
          //   return true;
          //else
          //   return false;

          //TODO: possible threading issue
          return MyFavoriteSingerCache.ContainsKey(singer.ID);
       }

       #region data for myfav
       public Tag TagMyFavorite
       {
          get
          {
             if (!_tagMyFavoriteExammed)
             {
                try 
                {
                   lock (this)
                   {
                      _tagMyFavorite = Database.Tag.FirstOrDefault(t => t.Name == OkeDBHelper.N_MyFavorite &&
                              t.OkerID == _currentOker.ID);
                      _tagMyFavoriteExammed = true;
                   }
                }
                catch { }
             }
             return _tagMyFavorite; 
          }
          set 
          {
             _tagMyFavorite = value;
          }
       }
       private Tag _tagMyFavorite;
       private bool _tagMyFavoriteExammed = false;

       #region MyFavorite cache
       public Dictionary<Guid, string> MyFavoriteSingerCache = new Dictionary<Guid, string>();
       public Dictionary<Guid, string> MyFavoriteKTVCache = new Dictionary<Guid, string>();
       public Dictionary<Guid, string> MyFavoriteMediaClipCache = new Dictionary<Guid, string>();
       public Dictionary<Guid, string> MyFavoriteMyPerformanceCache = new Dictionary<Guid, string>();

       public void BuildMyFavoriteSingerCache()
       {
          lock (MyFavoriteSingerCache)
          {
             MyFavoriteSingerCache.Clear();
                          
             if (TagMyFavorite == null)
                return;

             MyFavoriteSingerCache = (from singerTag in Database.SingerTag
                                      where singerTag.TagID == TagMyFavorite.ID
                                      select singerTag.SingerID).Distinct().ToDictionary(id => id, id => "");
          }
       }

       public void BuildMyFavoriteKTVCache()
       {
          lock (MyFavoriteKTVCache)
          {
             MyFavoriteKTVCache.Clear(); 

             if (TagMyFavorite == null)
                return;

             MyFavoriteKTVCache = (from ktvTag in Database.KTVTag
                                   where ktvTag.TagID == TagMyFavorite.ID
                                   select ktvTag.KTVID).Distinct().ToDictionary(id => id, id => "");
          }
       }

       public void BuildMyFavoriteMyPerformanceCache()
       {
          lock (MyFavoriteMyPerformanceCache)
          {
             MyFavoriteMyPerformanceCache.Clear();

             if (TagMyFavorite == null)
                return;

             MyFavoriteMyPerformanceCache = (from MyPerformanceTag in Database.MyPerformanceTag
                                   where MyPerformanceTag.TagID == TagMyFavorite.ID
                                   select MyPerformanceTag.MyPerformanceID).Distinct().ToDictionary(id => id, id => "");
          }
       }

       public void BuildMyFavoriteMediaClipCache()
       {
          lock (MyFavoriteMediaClipCache)
          {
             MyFavoriteMediaClipCache.Clear();

             if (TagMyFavorite == null)
                return;

             MyFavoriteMediaClipCache = (from MediaClipTag in Database.MediaClipTag
                                   where MediaClipTag.TagID == TagMyFavorite.ID
                                   select MediaClipTag.MediaClipID).Distinct().ToDictionary(id => id, id => "");
          }
       }

       public void UpdateMyFavoriteMyPerformanceCache(List<Guid> ids, bool remove = false)
       {
          if (MyFavoriteMyPerformanceCache == null ||
             ids == null)
             return;

          lock (MyFavoriteMyPerformanceCache)
          {
             if (remove)
             {
                foreach (Guid id in ids)
                {
                   if (MyFavoriteMyPerformanceCache.ContainsKey(id))
                      MyFavoriteMyPerformanceCache.Remove(id);
                }
             }
             else
             {
                foreach (Guid id in ids)
                {
                   MyFavoriteMyPerformanceCache[id] = "";
                }
             }
          }
       }

       public void TryUpdateMyFavKTVID(Guid oldID, Guid newID)
       {
          if (MyFavoriteKTVCache == null)
             return;

          lock (MyFavoriteKTVCache)
          {
             if (MyFavoriteKTVCache.ContainsKey(oldID))
             {
                MyFavoriteKTVCache.Remove(oldID);
                MyFavoriteKTVCache[newID] = "";
             }
          }
       }

       public void TryUpdateMyFavMediaClipID(Guid oldID, Guid newID)
       {
          if (MyFavoriteMediaClipCache == null)
             return;

          lock (MyFavoriteMediaClipCache)
          {
             if (MyFavoriteMediaClipCache.ContainsKey(oldID))
             {
                MyFavoriteMediaClipCache.Remove(oldID);
                MyFavoriteMediaClipCache[newID] = "";
             }
          }
       }

       public void UpdateMyFavoriteMediaClipCache(List<Guid> ids, bool remove = false)
       {
          if (MyFavoriteMediaClipCache == null ||
             ids == null)
             return;

          lock (MyFavoriteMediaClipCache)
          {
             if (remove)
             {
                foreach (Guid id in ids)
                {
                   if (MyFavoriteMediaClipCache.ContainsKey(id))
                      MyFavoriteMediaClipCache.Remove(id);
                }
             }
             else
             {
                foreach (Guid id in ids)
                {
                   MyFavoriteMediaClipCache[id] = "";
                }
             }
          }
       }
      #endregion

       public void AddSingerTags(List<Singer> singers, Tag tag)
       {
          List<SingerTag> singerTags = new List<SingerTag>();
          foreach (Singer singer in singers)
          {
             SingerTag singerTag = new SingerTag()
             {
                OkerID = CurrentOker.ID,
                SingerID = singer.ID,
                TagID = tag.ID,
             };
             singerTags.Add(singerTag);
          }
          Database.SingerTag.InsertAllOnSubmit(singerTags);
          Database.SubmitChanges();

          //update cache
          if (TagMyFavorite!=null && 
             tag.ID == TagMyFavorite.ID)
          {
             singers.ForEach(s => MyFavoriteSingerCache[s.ID] = null);
          }
       }

       public void RemoveSingerTags(List<Singer> singers, Tag tag)
       {
          List<SingerTag> singerTags = new List<SingerTag>();

          foreach (Singer singer in singers)
          {
             var existedTagging = Database.SingerTag.Where(
                 tagging => tagging.SingerID == singer.ID && tagging.OkerID ==  CurrentOker.ID && tagging.TagID == tag.ID);
             if (existedTagging.Count() == 0)
                continue;
             singerTags.AddRange(existedTagging);
          }
           Database.SingerTag.DeleteAllOnSubmit(singerTags);
          Database.SubmitChanges();

          //update cache
          if (TagMyFavorite != null &&
             tag.ID == TagMyFavorite.ID)
          {
             foreach (Singer singer in singers)
             {
                if (MyFavoriteSingerCache.ContainsKey(singer.ID))
                   MyFavoriteSingerCache.Remove(singer.ID);
             }
          }
       }

       public bool IsSongIDInMyFavorite(Guid id)
       {
          //TODO: possible threading issue
          return MyFavoriteKTVCache.ContainsKey(id);
       }

       public bool IsMediaClipIDInMyFavorite(Guid id)
       {
          //TODO: possible threading issue
          return MyFavoriteMediaClipCache.ContainsKey(id);
       }

       public bool IsMyPerformanceIDInMyFavorite(Guid id)
       {
          //TODO: possible threading issue
          return MyFavoriteMyPerformanceCache.ContainsKey(id);
       }

       public void AddKTVTags(List<KTV> ktvs, Tag tag)
       {
          List<KTVTag> ktvTags = new List<KTVTag>();
          foreach (KTV ktv in ktvs)
          {
             var existedTagging = Database.KTVTag.Where(
                 tagging => tagging.KTVID == ktv.ID && tagging.OkerID == CurrentOker.ID && tagging.TagID == tag.ID);

             var existedTagging2 = Database.KTVTag.Where(
                 tagging => tagging.KTVID == ktv.ID && tagging.TagID == tag.ID).ToList();

             if (existedTagging.Count() > 0 ||
                existedTagging2.Count() > 0)
                continue;

             KTVTag ktvTag = new KTVTag()
             {
                Oker = CurrentOker,
                Tag = tag,
                //OkerID = CurrentOker.ID,
                KTVID = ktv.ID.Value,
                //TagID = tag.ID,
             };
             ktvTags.Add(ktvTag);
          }
          Database.KTVTag.InsertAllOnSubmit<KTVTag>(ktvTags);
          Database.SubmitChanges();

          //update cache
          if (TagMyFavorite != null &&
             tag.ID == TagMyFavorite.ID)
          {
             ktvs.ForEach(s => MyFavoriteKTVCache[s.ID.Value] = null);
          }
       }

       public void RemoveKTVTags(List<KTV> ktvs, Tag tag)
       {
          List<KTVTag> ktvTags = new List<KTVTag>();

          foreach (KTV ktv in ktvs)
          {
             var existedTagging =  Database.KTVTag.Where(
                 tagging => tagging.KTVID == ktv.ID && tagging.OkerID == CurrentOker.ID && tagging.TagID == tag.ID);
             if (existedTagging.Count() == 0)
                continue;
             ktvTags.AddRange(existedTagging);
          }
          if (ktvTags.Count > 0)
          {
             Database.KTVTag.DeleteAllOnSubmit(ktvTags);
             Database.SubmitChanges();
          }

          //update cache
          if (TagMyFavorite != null &&
             tag.ID == TagMyFavorite.ID)
          {
             foreach (KTV ktv in ktvs)
             {
                if (MyFavoriteKTVCache.ContainsKey(ktv.ID.Value))
                   MyFavoriteKTVCache.Remove(ktv.ID.Value);
             }
          }
       }
       #endregion

       /// <summary>
       /// Compact database in case it's getting too big and fragmented
       /// </summary>
       /// <param name="isMasterDB"></param>
       /// <param name="error"></param>
       /// <returns></returns>
       public bool CompactDB(bool isMasterDB, bool triggerUIUpdateEvent, out string error)
       {
          bool success = false;
          error = null;

          OkeDB database = isMasterDB ? MasterDatabase : Database;
          string connString = (isMasterDB ? MasterDBConnectionString : MyDBConnectionString);
          string dbFileName = (isMasterDB ? "MasterOkeDB.sdf" : "MyOkeDB.sdf");
          string tempFileName = Path.GetRandomFileName().Replace(".", "") + ".sdf";
          string dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
          string tempFilePath = Path.Combine(dataFolder, tempFileName);

          try
          {
             System.Data.SqlServerCe.SqlCeEngine eng = new System.Data.SqlServerCe.SqlCeEngine(connString);
             eng.Compact(connString.ToUpperInvariant().Replace(dbFileName.ToUpperInvariant(), tempFileName));
             eng.Dispose();

             database.Connection.Close();
             database.Dispose();
             database = null;

             File.Delete(Path.Combine(dataFolder, dbFileName));
             File.Move(tempFilePath, Path.Combine(dataFolder, dbFileName));

             if (!isMasterDB)
             {
                ReloadMyDB(false, null, false);
             }
             else
             {
                ReloadMasterDB();
             }

             success = true;
          }
          catch (Exception ex)
          {
             error = string.Format("{0}\n{1}", ex.Message, ex.StackTrace);
             success = false;
          }
          finally
          {
             if (File.Exists(tempFilePath))
             {
                try 
                {
                   File.Delete(tempFilePath);
                }
                catch { }
             }
          }

          return success;
       }

       public void ClearHitCount()
       {
          string sqlCmd = @"UPDATE KTV SET HitCount = NULL";
          Database.ExecuteCommand(sqlCmd);
       }
    }
}
