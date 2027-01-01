//http://www.codeproject.com/KB/library/IntroducingLucene.aspx
//http://incubator.apache.org/lucene.net/code.html
//http://beta.codeproject.com/KB/cs/lucene_analysis.aspx

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Lucene.Net.Index;
using Lucene.Net.Documents;
using System.IO;
using Lucene.Net.Search;
using Lucene.Net.QueryParsers;
using System.Diagnostics;
using Lucene.Net.Analysis;
using OkeOke.Common.Data;
using System.Globalization;

namespace OkeOke.Common
{
   public class LuceneSearchKTV
   {
      static string _searcherLock = string.Empty;
      static IndexSearcher _searcher;

      static IndexWriter _writer;

      static public bool SearcherInitialized { get { return _searcher != null; } }

      static LuceneSearchKTV()
      {
         try
         {
            InitWriter();

            InitSearcher();
         }
         catch { }
      }

      static private void InitSearcher()
      {
         try
         {
            if (_searcher != null)
            {
               try
               {
                  _searcher.Close();
               }
               catch { }
            }

            string indexFileLocation = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Index", "KTV"));
            try
            {
               _searcher = new Lucene.Net.Search.IndexSearcher(indexFileLocation, true);
            }
            catch 
            {
               _searcher = new Lucene.Net.Search.IndexSearcher(indexFileLocation, true);
            }
         }
         catch (Exception ex)
         {
            Exception newEx = new Exception("Index is corrupted, rebuild pending!", ex);
            throw newEx;
         }
      }

      static private void InitWriter(bool createNew = false)
      {
         try
         {
            if (_searcher != null)
            {
               _searcher.Close();
            }

            if (_writer != null)
            {
               _writer.Close();
               _writer = null;
            }

            string indexFileLocation = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Index", "KTV"));
            Lucene.Net.Store.Directory dir = Lucene.Net.Store.FSDirectory.GetDirectory(indexFileLocation, createNew);

            bool isLocked = IndexWriter.IsLocked(indexFileLocation);

            if (isLocked)
               IndexWriter.Unlock(dir);

            //create an analyzer to process the text
            Lucene.Net.Analysis.Analyzer analyzer = new SimpleAnalyzer();
            //new Lucene.Net.Analysis.Standard.StandardAnalyzer();

            _writer = new Lucene.Net.Index.IndexWriter(new FileInfo(indexFileLocation), analyzer,
               /*true to create a new index*/ createNew);
         }
         catch (Exception ex)
         {
            Exception newEx = new Exception("Index is corrupted, rebuild pending!", ex);
            throw newEx;
         }
      }

      static public void RebuildIndex(List<KTVTextData> ktvTextData)
      {
         if (_searcher != null)
            _searcher.Close();

         if (_writer != null)
            _writer.Close();

         //delete current files
         InitWriter(true);

         AddDocs(ktvTextData);
      }
      
      static public List<int> Find(List<string> filters,
        Guid? ktvType,
         string language,
         int? wordCount,
         int? singerType,
         Guid? selectedSingerID,
         int maxCount,
         bool returnSingerID, 
         out Dictionary<Guid, List<int>> singerKTVDict,
         out Dictionary<int, bool> isExactMatchDict,
         out int allResultCount,
         bool songOnly = false)
      {
         EnsureIndexReader();

         filters = (from f in filters
                    where !string.Equals(f, "s=", StringComparison.InvariantCultureIgnoreCase) && !string.Equals(f, "singer=", StringComparison.InvariantCultureIgnoreCase) 
                    select LuceneIndexHelper.FormatContentWithNumbers(f)).ToList();

         if (filters.Count == 0)
            filters.Add("*");

         isExactMatchDict = new Dictionary<int, bool>();
         List<KTVTextData> results;
         List<int> exactMatchResults = new List<int>();
         
         Stopwatch watch = new Stopwatch();
         watch.Start();
         List<int> results1;
         if (filters.Count > 1 ||
            (filters.Count == 1 && filters[0] == "*"))
         {
            results1 = Find(filters, ktvType, language, wordCount, singerType, selectedSingerID, maxCount, true, out results, returnSingerID, out singerKTVDict, out allResultCount, false, songOnly);
         }
         else
         {
            int c1;
            exactMatchResults = Find(filters, ktvType, language, wordCount, singerType, selectedSingerID, maxCount, true, out results, returnSingerID, out singerKTVDict, out c1, true, songOnly);
            int c2;
            List<int> r2 = Find(filters, ktvType, language, wordCount, singerType, selectedSingerID, maxCount, true, out results, returnSingerID, out singerKTVDict, out c2, false, songOnly);
            results1 = exactMatchResults.Union(r2).ToList();
            allResultCount = c1 + c2;
         }

         watch.Stop();
         Console.WriteLine("time used to search from start {0}ms ({1})", watch.ElapsedMilliseconds, results1.Count);

         if (results1.Count < maxCount)
         {
            watch.Reset();
            watch.Start();
            Dictionary<Guid, List<int>> singerKTVDict2;
            int c1;
            List<int> results2 = Find(filters, ktvType, language, wordCount, singerType, selectedSingerID, maxCount, false, out results, returnSingerID, out singerKTVDict2, out c1, false, songOnly);
            watch.Stop();
            Console.WriteLine("time used to search {0}ms ({1})", watch.ElapsedMilliseconds, results2.Count);
            
            watch.Reset();
            watch.Start();
            results1 = results1.Union(results2).ToList();
            watch.Stop();

            allResultCount += c1;

            //merge singerKTVDict and singerKTVDict2
            if (returnSingerID)
            {
               foreach (Guid singerID in singerKTVDict.Keys.ToList())
               {
                  List<int> ids1 = singerKTVDict[singerID];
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

            Console.WriteLine("time used to merge list {0}ms ({1})", watch.ElapsedMilliseconds, results1.Count);
         }
         
         results1 = results1.Take(maxCount).ToList();
         isExactMatchDict = (from id in exactMatchResults
                             select id).Distinct().ToDictionary((id)=>id, (id)=>true);

         foreach (int id in results1.Except(exactMatchResults))
         {
            isExactMatchDict[id] = false;
         }

         return results1;
      }

      //static public HashSet<int> FindKTV(List<string> filters, int maxCount)
      //{
      //   List<KTVTextData> results;
      //   return FindKTV(filters, maxCount, out results);
      //}

      static public List<int> Find(List<string> filters,
         Guid? ktvType,
         string language,
         int? wordCount,
         int? singerType,
         Guid? selectedSingerID,
         int maxCount, bool searchFromStart, out List<KTVTextData> results,
         bool returnSingerID, out Dictionary<Guid, List<int>> singerKTVDict,
         out int allResultCount,
         bool exactMatch = false,
         bool songOnly = false)
      {
         EnsureIndexReader();

         if (_searcher == null)
            throw new Exception("_ktvSearcher cannot be null");

         try
         {
            Analyzer analyzer = new SimpleAnalyzer();
            // new Lucene.Net.Analysis.Standard.StandardAnalyzer(); //

            //value is the song name/acronym (if chinese), used for sorting
            Dictionary<int, string> sids = new Dictionary<int,string>();
            //true if any char in the first song name is chinese
            bool? sortByAcronym = null;

            results = new List<KTVTextData>();
            singerKTVDict = new Dictionary<Guid, List<int>>();

            BooleanQuery topQuery = new BooleanQuery();

            if (!(filters.Count == 1 && filters[0] == "*"))
            {
               for (int i = 0; i < filters.Count; i++)
               {
                  string filter = filters[i].ToLowerInvariant();

                  bool singerFilterOnly = false;
                  if (filter.StartsWith("s=") || filter.StartsWith("singer="))
                  {
                     if (filter.EndsWith("="))
                        continue;

                     singerFilterOnly = true;
                     filter = filter.Substring(filter.IndexOf('=') + 1);
                  }

                  string filterw = filter.EndsWith("*") ? filter : filter + "*";
                  string wfilterw = filter.StartsWith("*") ? filterw : "*" + filterw;

                  bool useWildcardQuery = true;
                  if (filter.Contains(' '))
                  {
                     string quotedfilter = string.Format("\"\"{0}\"\"", filter).Replace(' ', '+');
                     filterw = quotedfilter;
                     wfilterw = filterw;

                     useWildcardQuery = false;
                  }

                  string adjustedFilter = searchFromStart ? filterw : wfilterw;

                  Query[] subqueries = new Query[4];
                  Lucene.Net.Index.Term searchTerm;

                  QueryParser parser;

                  if (!singerFilterOnly)
                  {
                     parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "Name", analyzer);
                     //if (filterw.HasChineseChar())
                     //   parser.SetLocale(new CultureInfo("zh-hans"));
                     if (useWildcardQuery)
                     {
                        if (exactMatch)
                        {
                           searchTerm = new Lucene.Net.Index.Term("Name", filter);
                           subqueries[0] = new TermQuery(searchTerm);
                        }
                        else
                        {
                           searchTerm = new Lucene.Net.Index.Term("Name", adjustedFilter);
                           subqueries[0] = new WildcardQuery(searchTerm);
                        }
                        //subqueries[0] = parser.Parse(adjustedFilter.TrimStart('*'));
                     }
                     else
                     {
                        try
                        {
                           subqueries[0] = parser.Parse(filterw);
                        }
                        catch
                        {
                           searchTerm = new Lucene.Net.Index.Term("Name", adjustedFilter);
                           subqueries[0] = new WildcardQuery(searchTerm);
                        }
                     }

                     parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "Acronym", analyzer);
                     if (useWildcardQuery)
                     {
                        if (exactMatch)
                        {
                           searchTerm = new Lucene.Net.Index.Term("Acronym", filter);
                           subqueries[1] = new TermQuery(searchTerm);
                        }
                        else
                        {
                           searchTerm = new Lucene.Net.Index.Term("Acronym", adjustedFilter);
                           subqueries[1] = new WildcardQuery(searchTerm);
                        }
                     }
                     else
                     {
                        try
                        {
                           subqueries[1] = parser.Parse(filterw);
                        }
                        catch
                        {
                           searchTerm = new Lucene.Net.Index.Term("Acronym", adjustedFilter);
                           subqueries[1] = new WildcardQuery(searchTerm);
                        }
                     }
                  }

                  if (!songOnly && !selectedSingerID.HasValue)
                  {
                     parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "SingerName", analyzer);
                     //if (filterw.HasChineseChar())
                     //   parser.SetLocale(new CultureInfo("zh-hans"));
                     if (useWildcardQuery)
                     {
                        //searchTerm = new Lucene.Net.Index.Term("SingerName", adjustedFilter);
                        //subqueries[2] = new WildcardQuery(searchTerm);
                        if (exactMatch)
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerName", filter);
                           subqueries[2] = new TermQuery(searchTerm);
                        }
                        else
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerName", adjustedFilter);
                           subqueries[2] = new WildcardQuery(searchTerm);
                        }
                     }
                     else
                     {
                        try
                        {
                           subqueries[2] = parser.Parse(filterw);
                        }
                        catch
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerName", adjustedFilter);
                           subqueries[2] = new WildcardQuery(searchTerm);
                        }
                     }

                     parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "SingerAcronym", analyzer);
                     if (useWildcardQuery)
                     {
                        //searchTerm = new Lucene.Net.Index.Term("SingerAcronym", adjustedFilter);
                        //subqueries[3] = new WildcardQuery(searchTerm);
                        if (exactMatch)
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerAcronym", filter);
                           subqueries[3] = new TermQuery(searchTerm);
                        }
                        else
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerAcronym", adjustedFilter);
                           subqueries[3] = new WildcardQuery(searchTerm);
                        }
                     }
                     else
                     {
                        try
                        {
                           subqueries[3] = parser.Parse(filterw);
                        }
                        catch
                        {
                           searchTerm = new Lucene.Net.Index.Term("SingerAcronym", adjustedFilter);
                           subqueries[3] = new WildcardQuery(searchTerm);
                        }
                     }
                  }

                  BooleanQuery q = new BooleanQuery();
                  for (int j = 0; j < subqueries.Length; j++)
                  {
                     if (subqueries[j] != null)
                     {
                        BooleanClause clause = new BooleanClause(subqueries[j], BooleanClause.Occur.SHOULD);
                        q.Add(clause);
                     }
                  }

                  BooleanClause c2 = new BooleanClause(q, BooleanClause.Occur.MUST);
                  topQuery.Add(c2);
               }
            }

            if (ktvType != null)
            {
               Term t = new Term("KTVType", ktvType.Value.ToString());
               TermQuery q = new TermQuery(t);
               BooleanClause c2 = new BooleanClause(q, BooleanClause.Occur.MUST);
               topQuery.Add(c2);
            }

            if (language != null)
            {
               if (string.Equals(language, "en-us", StringComparison.InvariantCultureIgnoreCase))
                  language = "en";
               Term t = new Term("Language", language.ToLowerInvariant().Replace("-", ""));
               TermQuery q = new TermQuery(t);
               BooleanClause c2 = new BooleanClause(q, BooleanClause.Occur.MUST);
               topQuery.Add(c2);
            }

            if (wordCount != null)
            {               
               Lucene.Net.Analysis.Standard.StandardAnalyzer ana = new Lucene.Net.Analysis.Standard.StandardAnalyzer();
               QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "WordCount", ana);
               topQuery.Add(parser.Parse(char.ConvertFromUtf32('a' + wordCount.Value).ToString()), BooleanClause.Occur.MUST);
            }

            if (singerType != null)
            {
               Lucene.Net.Analysis.Standard.StandardAnalyzer ana = new Lucene.Net.Analysis.Standard.StandardAnalyzer();
               QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "SingerType", ana);
               topQuery.Add(parser.Parse(char.ConvertFromUtf32('a' + singerType.Value).ToString()), BooleanClause.Occur.MUST);
            }

            if (selectedSingerID != null)
            {
               Lucene.Net.Analysis.Standard.StandardAnalyzer ana = new Lucene.Net.Analysis.Standard.StandardAnalyzer();
               QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "SingerID", ana);
               topQuery.Add(parser.Parse(selectedSingerID.Value.ToString()), BooleanClause.Occur.MUST);
            }

            //execute the query
            Hits hits = _searcher.Search(topQuery);

            allResultCount = hits.Length();

            //iterate over the results.
            if (maxCount > hits.Length())
               maxCount = hits.Length();

            for (int i = 0; i < maxCount; i++)
            {
               Document doc = hits.Doc(i);
               int sid = ConvertString2Int(doc.Get("SID"));
               string value;
               if (!sortByAcronym.HasValue)
               {
                  try
                  {
                     string songName = doc.Get("Name");
                     sortByAcronym = string.IsNullOrEmpty(songName) || songName.HasChineseChar();
                  }
                  catch
                  {
                     sortByAcronym = false;
                  }
               }

               if(sortByAcronym.Value)
                  value = doc.Get("Acronym");
               else
                  value = doc.Get("Name");

               sids[sid] = value;

               if (returnSingerID)
               {
                  Guid singerID = new Guid(doc.Get("SingerID"));
                  List<int> sidList;
                  if (!singerKTVDict.TryGetValue(singerID, out sidList))
                  {
                     sidList = new List<int>();
                     singerKTVDict[singerID] = sidList;
                  }
                  sidList.Add(sid);
               }

#if DEBUG
               results.Add(new KTVTextData()
               {
                  SID = sid,
                  Name = doc.Get("Name"),
                  Acronym = doc.Get("Acronym"),
                  SingerName = doc.Get("SingerName"),
                  SingerAcronym = doc.Get("SingerAcronym"),
                  //WordCount = Convert.ToInt32(doc.Get("WordCount")),
                  Language = doc.Get("Language"),
               });
#endif
            }

            if (filters.Count == 1)
            {
               var startwithList = (from p in sids where p.Value.StartsWith(filters[0]) orderby p.Value select p.Key).ToList();
               var others = (from p in sids where !p.Value.StartsWith(filters[0]) orderby p.Value select p.Key).ToList();
               startwithList.AddRange(others);
               return startwithList;
            }
            else
               return (from p in sids orderby p.Value select p.Key).ToList();
         }
         catch (Exception ex)
         {
            Exception newEx = new Exception("Index is corrupted, rebuild pending!", ex);
            throw newEx;
         }
      }

      static private Document CreateDoc(KTVTextData data)
      {
         //create a document, add in a single field
         Document doc = new Document();

         Field fldContent =
           new Field("SID",
           ConvertInt2String(data.SID),
           Field.Store.YES,
         Field.Index.NOT_ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("Name",
              LuceneIndexHelper.FormatContentWithNumbers(data.Name.ToLowerInvariant()),//data.Name.ToLowerInvariant(),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.WITH_POSITIONS_OFFSETS);

         doc.Add(fldContent);

         fldContent =
           new Field("Acronym",
           LuceneIndexHelper.FormatContentWithNumbers(string.Equals(data.Name.Replace(" ", ""), data.Acronym, StringComparison.InvariantCultureIgnoreCase) ? string.Empty :
           (data.Acronym != null ? data.Acronym.ToLowerInvariant() : string.Empty)),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
          new Field("SingerID",
             data.SingerID.ToString(),
          Field.Store.YES,
        Field.Index.NOT_ANALYZED,
        Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent = new Field("SingerName",
            LuceneIndexHelper.FormatContentWithNumbers(data.SingerName.ToLowerInvariant()),
           Field.Store.YES,
            Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("SingerAcronym",
          LuceneIndexHelper.FormatContentWithNumbers(string.Equals(data.SingerName.Replace(" ", ""), data.SingerAcronym, StringComparison.InvariantCultureIgnoreCase) ? string.Empty :
          (data.SingerAcronym != null ? data.SingerAcronym.ToLowerInvariant() : string.Empty)),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("KTVType",
          data.KTVType == null ? string.Empty : data.KTVType.ToString(),
           Field.Store.YES,
         Field.Index.NOT_ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("Language",
          data.Language == null ? string.Empty :
            (string.Equals(data.Language, "en-us", StringComparison.InvariantCultureIgnoreCase) ? "en" : data.Language).ToLowerInvariant().Replace("-", ""),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
         new Field("WordCount",
         char.ConvertFromUtf32('a' + (data.WordCount > 8 ? 9 : data.WordCount)).ToString(),
         Field.Store.YES,
       Field.Index.ANALYZED,
       Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
         new Field("SingerType",
        data.SingerType == null ? "" : char.ConvertFromUtf32('a' + data.SingerType.Value).ToString(),
         Field.Store.YES,
       Field.Index.ANALYZED,
       Field.TermVector.YES);

         doc.Add(fldContent);

         return doc;
      }

      static public void DeleteDocs(List<KTVTextData> ktvs)
      {
         DeleteDocs((from k in ktvs select k.SID).ToList());
      }

      static public void DeleteDocs(List<int> ktvSIDs)
      {
         if (_writer == null)
            InitWriter();

         List<Term> terms = new List<Term>();
         foreach (var sid in ktvSIDs)
         {
            BooleanQuery query = new BooleanQuery();
            Term t = new Term("SID", ConvertInt2String(sid));
            terms.Add(t);
         }

         _writer.DeleteDocuments(terms.ToArray());
         _writer.Commit();

         InitSearcher();
      }

      static public void AddKTVs(List<KTV> ktvs)
      {
         Reload(ktvs, false);
      }

      static public void AddDocs(List<KTVTextData> ktvs)
      {
         if (_writer == null)
            InitWriter();

         foreach (var data in ktvs)
         {
            _writer.AddDocument(CreateDoc(data));
         }

         //_writer.Optimize();
         _writer.Commit();

         InitSearcher();
      }

      static public void Reload(List<KTV> ktvs, bool deleteExisting = true)
      {
         if (ktvs == null || ktvs.Count == 0)
            return;

         List<KTVTextData> ktvTextData = BuildTextData(ktvs);

         if (deleteExisting)
            DeleteDocs(ktvTextData);
         AddDocs(ktvTextData);
      }

      static public List<KTVTextData> BuildTextData(IEnumerable<KTV> ktvs)
      {
         if (ktvs == null || ktvs.Count() == 0)
            return new List<KTVTextData>();

         List<KTVTextData> ktvTextData = (from k in ktvs
                                          where k != null
                                          select new KTVTextData()
                                          {
                                             SID = k.SID,
                                             Name = k.SongName,
                                             //Name = string.Format("{0} {1}", k.SongName, LanguageHelper.Map(k.SongName)),
                                             Acronym = k.SongAcronym,
                                             SingerName = k.SingerID != null && k.Singer != null ? k.Singer.Name : "",
                                             SingerAcronym = k.SingerID != null && k.Singer != null ? k.Singer.Acronym : "",
                                             KTVType = k.Type,
                                             Language = k.Language,
                                             SingerID = k.SingerID,
                                             SingerType = k.SingerID != null && k.Singer != null ? k.Singer.Type : null,
                                          }).ToList();

         foreach (var d in ktvTextData)
         {
            if (string.Equals(d.Name.Replace(" ", ""), d.Acronym, StringComparison.InvariantCultureIgnoreCase))
               d.Acronym = string.Empty;

            if (string.Equals(d.SingerName.Replace(" ", ""), d.SingerAcronym, StringComparison.InvariantCultureIgnoreCase))
               d.SingerAcronym = string.Empty;

            if (d.Name.Contains(' '))
               //d.WordCount = d.Name.Count(c => c == ' ') + 1;
               d.WordCount = d.Name.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries).Length;
            else if (d.Name.HasOnlyLetter())
               d.WordCount = 1;
            else
               d.WordCount = d.Name.Length;

            string mappedName = LanguageHelper.Map(d.Name);
            if (!string.Equals(mappedName, d.Name, StringComparison.InvariantCultureIgnoreCase))
               d.Name = string.Format("{0} {1}", d.Name, mappedName);

            mappedName = LanguageHelper.Map(d.SingerName);
            if (!string.Equals(mappedName, d.SingerName, StringComparison.InvariantCultureIgnoreCase))
               d.SingerName = string.Format("{0} {1}", d.SingerName, mappedName);
         }

         return ktvTextData;
      }

      static string ConvertInt2String(int sid)
      {
         StringBuilder result = new StringBuilder();
         string intString = sid.ToString();
         for (int i = 0; i < intString.Length; i++)
         {
            result.Append(char.ConvertFromUtf32('a' + intString[i] - '0'));
         }

         return result.ToString();
      }

      static int ConvertString2Int(string sidString)
      {
         try
         {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < sidString.Length; i++)
            {
               result.Append((sidString[i] - 'a').ToString());
            }

            return Convert.ToInt32(result.ToString());
         }
         catch
         {
            throw;
         }
      }

      static void EnsureIndexReader()
      {
         bool initPending = false;
         try
         {
            if (!_searcher.GetIndexReader().IsCurrent())
               initPending = true;
         }
         catch
         {
            initPending = true;
         }

         if(initPending)
         {
            InitSearcher();
         }
      }
   }

   public class KTVTextData
   {
      public int SID;
      public string Name;
      public string Acronym;
      public Guid? SingerID;
      public string SingerName;
      public string SingerAcronym;
      public Guid? KTVType;
      public string Language;
      public int WordCount;
      public byte? SingerType;      
   }
}
