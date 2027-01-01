using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using OkeOke.Common;

namespace OkeOke.Net
{
   class LuceneSearchHelper
   {
      /// <summary>
      /// min index upgrade, increase this to force to rebuild index after upgrade
      /// </summary>
      public static int MinIndexUpgradeTried = 9;

      static public void RebuildIndex()
      {
         if (StaticAccessor.KTVRoom == null || StaticAccessor.KTVRoom.BusyModel == null ||
            StaticAccessor.OkeDBAccessor == null || StaticAccessor.OkeDBAccessor.Database == null)
            return;

         BackgroundWorker worker = new BackgroundWorker();
         worker.DoWork += delegate(object s, DoWorkEventArgs e2)
            {
               List<KTVTextData> data = null;
               Execute.OnUIThread(new Action(() =>
               {
                  StaticAccessor.KTVRoom.BusyModel.IsBusy = true;
                  StaticAccessor.KTVRoom.BusyModel.BusyMessage = Properties.Resources.N_BuildingKTVIndex;
                  data = LuceneSearchKTV.BuildTextData(StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable());
                  //data = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
                  //        select new KTVTextData()
                  //        {
                  //           SID = k.SID,
                  //           Name = string.Format("{0} {1}", k.SongName, LanguageHelper.Map(k.SongName)),
                  //           Acronym = k.SongAcronym,
                  //           SingerName = k.Singer != null ? k.Singer.Name : string.Empty,
                  //           SingerAcronym = k.Singer != null ? k.Singer.Acronym : string.Empty,
                  //           KTVType = k.Type,
                  //           Language = k.Language,
                  //           SingerID = k.SingerID,
                  //           SingerType = k.Singer == null ? null : k.Singer.Type,
                  //           //WordCount = k.SongName.Contains(' ') ? k.SongName.Count(i => i == ' ') + 1 : k.SongName.Length,
                  //        }).ToList();
                  //for (int i = 0; i < data.Count; i++)
                  //{
                  //   var d = data[i];

                  //   if (string.Equals(d.Name.Replace(" ", ""), d.Acronym, StringComparison.InvariantCultureIgnoreCase))
                  //      d.Acronym = string.Empty;

                  //   if (string.Equals(d.SingerName.Replace(" ", ""), d.SingerAcronym, StringComparison.InvariantCultureIgnoreCase))
                  //      d.SingerAcronym = string.Empty;

                  //   if (d.Name.Contains(' '))
                  //      //d.WordCount = d.Name.Count(c => c == ' ') + 1;
                  //      d.WordCount = d.Name.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries).Length;
                  //   else if (d.Name.HasOnlyLetter())
                  //      d.WordCount = 1;
                  //   else
                  //      d.WordCount = d.Name.Length;
                  //}
               }));
               LuceneSearchKTV.RebuildIndex(data);

               List<SingerTextData> data2 = null;
               Execute.OnUIThread(new Action(() =>
               {
                  try
                  {
                     if (StaticAccessor.KTVRoom != null &&
                        StaticAccessor.KTVRoom.BusyModel != null)
                     {
                        StaticAccessor.KTVRoom.BusyModel.IsBusy = true;
                        StaticAccessor.KTVRoom.BusyModel.BusyMessage = Properties.Resources.N_BuildingSingerIndex;
                     }

                     data2 = LuceneSearchSinger.BuildTextData(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable());
                     //data2 = (from singer in StaticAccessor.OkeDBAccessor.Database.Singer
                     //         select new SingerTextData()
                     //         {
                     //            ID = singer.ID,
                     //            Name = singer.Name,
                     //            Acronym = singer.Acronym,
                     //            Type = singer.Type,
                     //         }).ToList();

                     //foreach (var d in data2)
                     //{
                     //   if (string.Equals(d.Name.Replace(" ", ""), d.Acronym, StringComparison.InvariantCultureIgnoreCase))
                     //      d.Acronym = string.Empty;

                     //   if (d.Name.Contains(' '))
                     //      //d.WordCount = d.Name.Count(c => c == ' ') + 1;
                     //      d.WordCount = d.Name.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries).Length;
                     //   else if (d.Name.HasOnlyLetter())
                     //      d.WordCount = 1;
                     //   else
                     //      d.WordCount = d.Name.Length;
                     //}
                  }
                  catch (Exception ex)
                  {
                     ExceptionHandler.HandleException(ex);
                  }
               }));

               LuceneSearchSinger.RebuildIndex(data2);

               if (LuceneSearchKTV.SearcherInitialized && LuceneSearchSinger.SearcherInitialized)
               {
                  StaticAccessor.Configuration.IndexUpgradeTried = LuceneSearchHelper.MinIndexUpgradeTried;
                  StaticAccessor.Configuration.Save();
               }
            };
         worker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e2)
            {
               Execute.OnUIThread(new Action(() =>
                  {
                     if (StaticAccessor.KTVRoom != null &&
                        StaticAccessor.KTVRoom.BusyModel != null)
                        StaticAccessor.KTVRoom.BusyModel.IsBusy = false;
                  }));
            };

         worker.RunWorkerAsync();
      }
   }
}
