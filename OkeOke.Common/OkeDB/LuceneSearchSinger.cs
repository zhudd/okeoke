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

namespace OkeOke.Common
{
   public class LuceneSearchSinger
   {
      static string _searcherLock = string.Empty;
      static IndexSearcher _searcher;
      static IndexWriter _writer;

      static public bool SearcherInitialized { get { return _searcher != null; } }

      static LuceneSearchSinger()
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
         if (_searcher != null)
         {
            try
            {
               _searcher.Close();
            }
            catch { }
         }

         string indexFileLocation = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Index", "Singer"));
         _searcher = new Lucene.Net.Search.IndexSearcher(indexFileLocation, true);
      }

      static private void InitWriter(bool createNew = false)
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

         string indexFileLocation = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("Index", "Singer"));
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

      static public void RebuildIndex(List<SingerTextData> singerTextData)
      {
         if (_searcher != null)
            _searcher.Close();

         if (_writer != null)
            _writer.Close();

         //delete current files
         InitWriter(true);

         AddDocs(singerTextData);
      }

      static public List<Guid> Find(List<string> filters, int? wordCount, int? type, int maxCount)
      {
         EnsureIndexReader();

         filters = (from f in filters
                    select LuceneIndexHelper.FormatContentWithNumbers(f)).ToList();

         List<SingerTextData> results;

         Stopwatch watch = new Stopwatch();
         watch.Start();
         List<Guid> results1 = Find(filters,  wordCount, type, maxCount, true, true, out results);
         watch.Stop();
         Console.WriteLine("time used to search from start {0}ms ({1})", watch.ElapsedMilliseconds, results1.Count);

         if (results1.Count < maxCount)
         {
            watch.Reset();
            watch.Start();
            List<Guid> results2 = Find(filters, wordCount, type, maxCount, false, true, out results);
            watch.Stop();
            Console.WriteLine("time used to search {0}ms ({1})", watch.ElapsedMilliseconds, results2.Count);

            watch.Reset();
            watch.Start();
            results1 = results1.Union(results2).ToList();
            watch.Stop();
            Console.WriteLine("time used to merge list {0}ms ({1})", watch.ElapsedMilliseconds, results1.Count);
         }

         if (results1.Count < maxCount)
         {
            watch.Reset();
            watch.Start();
            List<Guid> results2 = Find(filters, wordCount, type, maxCount, false, false, out results);
            watch.Stop();
            Console.WriteLine("time used to search {0}ms ({1})", watch.ElapsedMilliseconds, results2.Count);

            watch.Reset();
            watch.Start();
            results1 = results1.Union(results2).ToList();
            watch.Stop();
            Console.WriteLine("time used to merge list {0}ms ({1})", watch.ElapsedMilliseconds, results1.Count);
         }

         return results1.Take(maxCount).ToList();
      }

      static public List<Guid> Find(List<string> filters, int? wordCount, int? type, int maxCount, bool exactMatch, bool searchFromStart, out List<SingerTextData> results)
      {
         EnsureIndexReader();

         if (_searcher == null)
            throw new Exception("_singerSearcher cannot be null");

         List<Guid> ids = new List<Guid>();
         results = new List<SingerTextData>();

         Analyzer analyzer = new SimpleAnalyzer();

         //build a query object
         Query[] queries = new Query[filters.Count];

         BooleanQuery topQuery = new BooleanQuery();
         for (int i = 0; i < filters.Count; i++)
         {
            string filter = filters[i].ToLowerInvariant();
            string filterw = filter.EndsWith("*") ? filter : filter + "*";
            string wfilterw = filter.StartsWith("*") ? filterw : "*" + filterw;

            bool useWildcardQuery = !exactMatch;
            if (filter.Contains(' '))
            {
               filter = string.Format("\"\"{0}\"\"", filter).Replace(' ', '+');
               filterw = filter;
               wfilterw = filterw;

               useWildcardQuery = false;
            }

            string adjustedFilter = exactMatch? filter : (searchFromStart ? filterw : wfilterw);

            Query[] subqueries = new Query[2];
            Lucene.Net.Index.Term searchTerm = new Lucene.Net.Index.Term("Name", adjustedFilter);
            if (useWildcardQuery)
               subqueries[0] = new WildcardQuery(searchTerm);
            else
            {
               try
               {
                  QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "Name", analyzer);
                  subqueries[0] = parser.Parse(filter);
               }
               catch
               {
                  subqueries[0] = new WildcardQuery(searchTerm);
               }
            }

            searchTerm = new Lucene.Net.Index.Term("Acronym", adjustedFilter);
            if (useWildcardQuery)
               subqueries[1] = new WildcardQuery(searchTerm);
            else
            {
               //subqueries[1] = null;
               try
               {
                  QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "Acronym", analyzer);
                  subqueries[1] = parser.Parse(filter);
               }
               catch
               {
                  subqueries[1] = new WildcardQuery(searchTerm);
               }
            }

            BooleanQuery q = new BooleanQuery();
            for (int j = 0; j < 2; j++)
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

         if (wordCount != null)
         {
            Lucene.Net.Analysis.Standard.StandardAnalyzer ana = new Lucene.Net.Analysis.Standard.StandardAnalyzer();
            QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "WordCount", ana);
            topQuery.Add(parser.Parse(char.ConvertFromUtf32('a' + wordCount.Value).ToString()), BooleanClause.Occur.MUST);
         }

         if (type != null)
         {
            Lucene.Net.Analysis.Standard.StandardAnalyzer ana = new Lucene.Net.Analysis.Standard.StandardAnalyzer();
            QueryParser parser = new QueryParser(Lucene.Net.Util.Version.LUCENE_29, "Type", ana);
            topQuery.Add(parser.Parse(char.ConvertFromUtf32('a' + type.Value).ToString()), BooleanClause.Occur.MUST);
         }

         //execute the query
         Hits hits = _searcher.Search(topQuery);

         //iterate over the results.
         for (int i = 0; i < hits.Length() && i < maxCount; i++)
         {
            Document doc = hits.Doc(i);
            Guid id = new Guid(doc.Get("ID"));
            ids.Add(id);

#if DEBUG
            results.Add(new SingerTextData()
            {
               ID = id,
               Name = doc.Get("NameAndAcronym"),
               Acronym = doc.Get("Acronym"),
            });
#endif
         }

         return ids;
      }

      static private Document CreateDoc(SingerTextData data)
      {
         //create a document, add in a single field
         Document doc = new Document();

         Field fldContent =
           new Field("ID",
           data.ID.ToString(),
           Field.Store.YES,
         Field.Index.NOT_ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("Name",
           LuceneIndexHelper.FormatContentWithNumbers(data.Name.ToLowerInvariant()), //data.Name,
           Field.Store.YES,
            Field.Index.ANALYZED,
         Field.TermVector.YES);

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
           new Field("WordCount",
           char.ConvertFromUtf32('a' + (data.WordCount > 8 ? 9 : data.WordCount)).ToString(),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         fldContent =
           new Field("Type",
            data.Type == null ? "" : char.ConvertFromUtf32('a' + data.Type.Value).ToString(),
           Field.Store.YES,
         Field.Index.ANALYZED,
         Field.TermVector.YES);

         doc.Add(fldContent);

         return doc;
      }

      static public void DeleteDocs(List<SingerTextData> singers)
      {
         DeleteDocs((from s in singers select s.ID).ToList());
      }

      static public void DeleteDocs(List<Guid> singerIDs)
      {
         if (_writer == null)
            InitWriter();

         List<Term> terms = new List<Term>();
         foreach (var data in singerIDs)
         {
            BooleanQuery query = new BooleanQuery();
            Term t = new Term("ID", data.ToString());
            terms.Add(t);
         }

         _writer.DeleteDocuments(terms.ToArray());
         _writer.Commit();

         InitSearcher();
      }

      static public void AddSingers(List<Singer> singers)
      {
         Reload(singers, false);
      }

      static public void AddDocs(List<SingerTextData> singers)
      {
         if (_writer == null)
            InitWriter();

         foreach (var data in singers)
         {
            _writer.AddDocument(CreateDoc(data));
         }

         //_writer.Optimize();
         _writer.Commit();

         InitSearcher();
      }

      static public void Reload(List<Singer> singers, bool deleteExisting = true)
      {
         if (singers == null || singers.Count == 0)
            return;

         List<SingerTextData> singerTextData = BuildTextData(singers);

         if (deleteExisting)
            DeleteDocs(singerTextData);
         AddDocs(singerTextData);
      }

      static public List<SingerTextData> BuildTextData(IEnumerable<Singer> singers)
      {
         if (singers == null || singers.Count() == 0)
            return new List<SingerTextData>();

         List<SingerTextData> singerTextData = (from s in singers
                                                select new SingerTextData()
                                                {
                                                   ID = s.ID,
                                                   Name = s.Name,
                                                   Acronym = s.Acronym,
                                                   Type = s.Type,
                                                }).ToList();

         foreach (var d in singerTextData)
         {
            if (string.Equals(d.Name.Replace(" ", ""), d.Acronym, StringComparison.InvariantCultureIgnoreCase))
               d.Acronym = string.Empty;

            if (d.Name.Contains(' '))
               //d.WordCount = d.Name.Count(c => c == ' ') + 1;
               d.WordCount = d.Name.Split(new string[]{" "}, StringSplitOptions.RemoveEmptyEntries).Length;
            else if (d.Name.HasOnlyLetter())
               d.WordCount = 1;
            else
               d.WordCount = d.Name.Length;

            string mappedName = LanguageHelper.Map(d.Name);
            if (!string.Equals(mappedName, d.Name, StringComparison.InvariantCultureIgnoreCase))
               d.Name = string.Format("{0} {1}", d.Name, mappedName);
         }

         return singerTextData;
      }

      static void EnsureIndexReader()
      {
         bool initPending = false;
         try
         {
            if (!_searcher.GetIndexReader().IsCurrent())
               initPending = true;

            //if (!_searcher.GetIndexReader().IsCurrent)
            //   initPending = true;
         }
         catch
         {
            initPending = true;
         }

         if (initPending)
         {
            InitSearcher();
         }
      }
   }

   public class SingerTextData
   {
      public Guid ID;
      public string Name;
      public string Acronym;
      public int WordCount;
      public byte? Type;
   }
}
