using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.IO;
using System.ComponentModel;
using OkeOke.Common;
using OkeOke.ZMPlayer;
using System.Runtime.Serialization;

namespace OkeOke.Net
{
   [DataContract]
   public class DuplicatedKTVs
   {
      [DataMember]
      public string SongName { get; private set; }

      [DataMember]
      public List<KTVItem> KTVItems { get; private set; }

      public DuplicatedKTVs(string songName, List<KTVContract> ktvs)
      {
         SongName = songName;
         KTVItems = new List<KTVItem>();
         ktvs.ForEach(k => KTVItems.Add(new KTVItem(songName, k)));

         var ktvGroups = from k in KTVItems
                         group k by k.FullPathUpperCase into g
                         select new { Path = g.Key, KTVs = g };

         List<KTVItem> itemsToBeRemoved = new List<KTVItem>();
         foreach (var g in ktvGroups)
         {
            KTVItem firstItem = g.KTVs.First();
            string singerNames = firstItem.KTV.SingerName;
            firstItem.KTVsWithSameFile.Add(firstItem.KTV);
            foreach (var ktv in g.KTVs.Skip(1))
            {
               firstItem.KTVsWithSameFile.Add(ktv.KTV);
               itemsToBeRemoved.Add(ktv);
               singerNames += ", " +  ktv.KTV.SingerName;
            }

            firstItem.SingerNames = singerNames;
         }
         itemsToBeRemoved.ForEach(k => KTVItems.Remove(k));

         RefreshDeleteFlag();

         //KTVItem itemNotDelete = null;

         //if (!string.IsNullOrEmpty(StaticAccessor.Configuration.KeepFileInFolder))
         //{
         //   List<KTVItem> items = (from k in KTVItems
         //                          where k.FullPathUpperCase.StartsWith(StaticAccessor.Configuration.KeepFileInFolder.ToUpperInvariant())
         //                          select k).ToList();
         //   if (items.Count > 0)
         //   {
         //      long maxSize = (from k in items
         //                      select k.FileSize).Max();
         //      itemNotDelete = items.First(k => k.FileSize == maxSize);
         //   }
         //}

         //if (itemNotDelete == null)
         //{
         //   long maxSize = (from k in KTVItems
         //                   select k.FileSize).Max();
         //   itemNotDelete = KTVItems.First(k => k.FileSize == maxSize);
         //}

         //bool fileCanPlay = false;
         //if (!MediaFileIdentifier.ValidateLID(itemNotDelete.KTV.ID.Value))
         //{
         //   MediaInfo info = new MediaInfo();
         //   info.Path = itemNotDelete.KTV.Path;
         //   if (MediaFileHelper.GetVideoInfo(ref info))
         //   {
         //      fileCanPlay = info.CanPlay();
         //   }
         //}
         //else
         //{
         //   fileCanPlay = itemNotDelete.KTV.CanPlay();
         //}

         //if (!fileCanPlay)
         //{
         //   #region rescan for file to keep
         //   List<KTVItem> playbleItems = new List<KTVItem>();
         //   foreach (KTVItem item in KTVItems)
         //   {
         //      if (item == itemNotDelete)
         //         continue;

         //      if (!MediaFileIdentifier.ValidateLID(itemNotDelete.KTV.ID.Value))
         //      {
         //         MediaInfo info = new MediaInfo();
         //         info.Path = itemNotDelete.KTV.Path;
         //         if (MediaFileHelper.GetVideoInfo(ref info))
         //         {
         //            fileCanPlay = info.CanPlay();
         //         }
         //      }
         //      else
         //      {
         //         fileCanPlay = itemNotDelete.KTV.CanPlay();
         //      }

         //      if (fileCanPlay)
         //         playbleItems.Add(item);
         //   }

         //   if (playbleItems.Count > 0)
         //   {
         //      if (!string.IsNullOrEmpty(StaticAccessor.Configuration.KeepFileInFolder))
         //      {
         //         List<KTVItem> items = (from k in playbleItems
         //                                where k.FullPathUpperCase.StartsWith(StaticAccessor.Configuration.KeepFileInFolder.ToUpperInvariant())
         //                                select k).ToList();
         //         if (items.Count > 0)
         //         {
         //            long maxSize = (from k in items
         //                            select k.FileSize).Max();
         //            itemNotDelete = items.First(k => k.FileSize == maxSize);
         //         }
         //      }

         //      if (itemNotDelete == null)
         //      {
         //         long maxSize = (from k in playbleItems
         //                         select k.FileSize).Max();
         //         itemNotDelete = playbleItems.First(k => k.FileSize == maxSize);
         //      }
         //   }
         //   #endregion
         //}

         //foreach (KTVItem item in KTVItems.Except(new List<KTVItem>(new KTVItem[] { itemNotDelete })))
         //{
         //   item.Delete = true;
         //}
      }

      public void RefreshDeleteFlag()
      {
         KTVItems.ForEach(k => k.Delete = false);

         KTVItem itemNotDelete = null;
         KTVItem itemNotDeletePossible = null;
         if (!string.IsNullOrEmpty(StaticAccessor.Configuration.KeepFileInFolder))
         {
            List<KTVItem> items = (from k in KTVItems
                                   where k.FullPathUpperCase.StartsWith(StaticAccessor.Configuration.KeepFileInFolder.ToUpperInvariant())
                                   select k).ToList();
            if (items.Count > 0)
            {
               long maxSize = (from k in items
                               select k.FileSize).Max();
               itemNotDelete = items.First(k => k.FileSize == maxSize);
            }
         }

         if (itemNotDelete == null)
         {
            long maxSize = (from k in KTVItems
                            select k.FileSize).Max();
            itemNotDelete = KTVItems.First(k => k.FileSize == maxSize);
         }

         itemNotDeletePossible = itemNotDelete;

         bool hasMultipleAID = false;
         bool fileCanPlay = FileCanPlay(itemNotDelete.KTV, out hasMultipleAID);

         if (!fileCanPlay || !hasMultipleAID)
         {
            itemNotDelete = null;

            #region rescan for file to keep
            List<KTVItem> playbleItems = new List<KTVItem>();
            List<KTVItem> itemsWithMultipleAID = new List<KTVItem>();
            foreach (KTVItem item in KTVItems)
            {
               if (item == itemNotDelete)
                  continue;

               fileCanPlay = FileCanPlay(item.KTV, out hasMultipleAID);

               if (fileCanPlay)
                  playbleItems.Add(item);

               if (hasMultipleAID)
                  itemsWithMultipleAID.Add(item);
            }

            if (playbleItems.Count > 0)
            {
               if (!string.IsNullOrEmpty(StaticAccessor.Configuration.KeepFileInFolder))
               {
                  List<KTVItem> items = (from k in playbleItems
                                         where k.FullPathUpperCase.StartsWith(StaticAccessor.Configuration.KeepFileInFolder.ToUpperInvariant())
                                         select k).ToList();
                  if (items.Count > 0)
                  {
                     if (itemsWithMultipleAID.Count > 0)
                     {
                        foreach (var item in items.OrderByDescending(k => k.FileSize))
                        {
                           if (itemsWithMultipleAID.Contains(item))
                           {
                              itemNotDelete = item;
                              break;
                           }
                        }
                     }

                     if (itemNotDelete == null)
                     {
                        foreach (var item in items.OrderByDescending(k => k.FileSize))
                        {
                           itemNotDelete = item;
                           break;
                        }
                     }
                  }
               }

               if (itemNotDelete == null)
               {
                  if (itemsWithMultipleAID.Count > 0)
                  {
                     foreach (var item in itemsWithMultipleAID.OrderByDescending(k => k.FileSize))
                     {
                        itemNotDelete = item;
                        break;
                     }
                  }
                  else
                  {
                     foreach (var item in playbleItems.OrderByDescending(k => k.FileSize))
                     {
                        itemNotDelete = item;
                        break;
                     }
                  }
               }
            }
            #endregion
         }

         if (itemNotDelete == null)
         {
            if (itemNotDeletePossible != null)
               itemNotDelete = itemNotDeletePossible;
            else
               itemNotDelete = KTVItems[0];
         }

         itemNotDelete.Delete = false;
         foreach (KTVItem item in KTVItems.Except(new List<KTVItem>(new KTVItem[] { itemNotDelete })))
         {
            item.Delete = true;
         }
      }

      private bool FileCanPlay(KTVContract ktv, out bool hasMultipleAID)
      {
         hasMultipleAID = false;
         bool fileCanPlay = false;
         try
         {
            if (!MediaFileIdentifier.ValidateLID(ktv.ID.Value))
            {
               bool infoLoaded = false;

               MediaInfo info = new MediaInfo();
               if (!MediaInfoCache.Instance.Data.TryGetValue(ktv.Path, out info))
               {
                  info = new MediaInfo();
                  info.Path = ktv.Path;
                  if (MediaFileHelper.GetVideoInfo(ref info))
                  {
                     infoLoaded = true;
                     MediaInfoCache.Instance.Data[info.Path] = info;
                  }
               }
               else
                  infoLoaded = true;

               if (infoLoaded)
               {
                  fileCanPlay = info.CanPlay();
                  hasMultipleAID = info.AudioTracks.Count > 1;
               }
            }
            else
            {
               fileCanPlay = ktv.CanPlay();
               hasMultipleAID = ktv.AidAcc.HasValue && ktv.AidAcc.Value >= 0 &&
                  ktv.AidOrg.HasValue && ktv.AidOrg.Value >= 0 &&
                  ktv.AidOrg.Value != ktv.AidAcc.Value;
            }
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#endif
         }
         return fileCanPlay;
      }
   }

   [DataContract]
   public class KTVItem : INotifyPropertyChanged
   {
      [DataMember]
      public string SongName { get; set; }

      [DataMember]
      public string SingerNames { get; set; }

      [DataMember]
      public KTVContract KTV { get; set; }

      [DataMember]
      public string FullPath { get; set; }

      [DataMember]
      public string FullPathUpperCase { get; set; }

      [DataMember]
      public bool Delete 
      {
         get { return _delete; }
         set
         {
            _delete = value;
            OnPropertyChanged("Delete");
         }
      } bool _delete;

      [DataMember]
      /// <summary>
      /// Byte
      /// </summary>
      public long FileSize { get; set; }

      [DataMember]
      public List<KTVContract> KTVsWithSameFile { get; set; }

      public KTVItem(string songName, KTVContract ktv)
      {
         SongName = songName;
         KTV = ktv;
         FullPath = System.IO.Path.GetFullPath(ktv.Path);
         FullPathUpperCase = FullPath.ToUpperInvariant();
         KTVsWithSameFile = new List<KTVContract>();
         Delete = false;

         try
         {
            FileInfo finfo = new FileInfo(FullPath);
            FileSize = finfo.Length;// / 1024 / 1024;
         }
         catch 
         {
            //default to max to make it not to be deleted
            FileSize = int.MaxValue;
         }
      }

      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      protected void OnPropertyChanged(string name)
      {
         PropertyChangedEventHandler handler = PropertyChanged;

         if (handler != null)
         {
            handler(this, new PropertyChangedEventArgs(name));
         }
      }
      #endregion
   }
}
