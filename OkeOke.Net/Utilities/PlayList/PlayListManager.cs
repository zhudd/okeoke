using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.IO;
using System.Linq;
using System.Xml;
using OkeOke.Net.Utilities;
using OkeOke.Net.Converters;
using System.Windows.Threading;
using System.Timers;
using System.Threading;
using System.Windows;
using OkeOke.ZMPlayer;
using System.Windows.Controls;

namespace OkeOke.Net
{
   public class PlayListManager
   {
      private DispatcherTimer _skipTimer;
      private int _skipTimerLock = 0;

      private DispatcherTimer _addItemTimer;
      private int _addItemTimerLock = 0;

      private int _playNextLock = 0;

      public Dispatcher Dispatcher { get; private set; }
      
      public bool IsPlayListLocked
      {
         get { return _isPlayListLocked; }
         set { _isPlayListLocked = value; }
      }private bool _isPlayListLocked;

      public int Current
      {
         get { return _current; }
         set
         {
            if (StaticAccessor.Player != null)
               StaticAccessor.Player.Stop();

            _current = value;

            lock (this)
            {
               if (PlayList != null)
               {
                  foreach (PlayItem item in PlayList)
                     item.IsPlaying = false;
               }

               if (CurrentItem != null)
                  CurrentItem.IsPlaying = true;
            }

            if (StaticAccessor.Configuration.SelectedAudioFilterSetting != null &&
               StaticAccessor.Configuration.ResetPitchBeforePlaying)
               StaticAccessor.Configuration.SelectedAudioFilterSetting.PitchOffset = 0;
            if (StaticAccessor.AdjustAudioFilterControl != null && 
               StaticAccessor.Configuration.ResetPitchBeforePlaying)
               StaticAccessor.AdjustAudioFilterControl.AudioFilterSetting.PitchOffset = 0;

            RebuildCacheIDs();

            RaisePlayListChangedEvent(new PlayListChangedEventArgs(PlayListChange.RefreshCurrent, CurrentItem));

            if (CurrentItem != null)
               CurrentItem.StartPosition = 0;

            if (!StaticAccessor.Configuration.IsAirRemoteClient)
               PlayCurrent();

            if (CurrentPlayingChanged != null)
            {
               CurrentPlayingChanged(this, null);
            }
         }
      }private int _current;

      public bool SetCurrentInEventHandler { get; set; }

      public PlayItem CurrentItem
      {
         get
         {
            if (PlayList == null)
               return null;

            return _current >= 0 && _current < PlayList.Count ? PlayList[_current] : null;
         }
      }

      /// <summary>
      /// obsoleted
      /// </summary>
      public AudioFilterSetting AudioFilterSetting { get; set; }

      /// <summary>
      /// only apply EqualizerSetting for this item
      /// </summary>
      public object ItemWithEqualizerSetting { get; set; }

      public ObservableCollection<PlayItem> PlayList { get; private set; }

      public PlayListPage Page { get; private set; }

      public PlayListLoadHistory PlayListLoadHistory { get; set; }

      public int SkipCount = 0;

      public List<PlayItem> PendingPlayItems = new List<PlayItem>();

      public event EventHandler CurrentPlayingChanged;
      public event EventHandler<PlayListChangedEventArgs> PlayListChanged;

      public event EventHandler PlayListLoadHistoryChanged;

      public PlayListManager(Dispatcher dispatcher)
      {
         Dispatcher = dispatcher;

         PlayList = new ObservableCollection<PlayItem>();

         Page = new PlayListPage();
         Page.AllItems = PlayList;

         PlayListLoadHistory = new PlayListLoadHistory();

         //Current = -1;
         _current = -1;

         _skipTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Normal, _skipTimer_Elapsed, Dispatcher);
         _skipTimer.Start();

         _addItemTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(200), DispatcherPriority.Normal, _addItemTimer_Elapsed, Dispatcher);
         _addItemTimer.Start();
      }

      public void ReloadDatabaseObjects()
      {
         lock (this)
         {
            foreach (PlayItem item in PlayList)
            {
               if (item.KTV != null)
               {
                  item.KTV = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k=>k.SID == item.KTV.SID);
               }

               if (item.MediaClip != null)
               {
                  item.MediaClip = StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(k => k.SID == item.MediaClip.SID);
               }

               if (item.MyPerformance != null)
               {
                  item.MyPerformance = StaticAccessor.OkeDBAccessor.Database.MyPerformance.FirstOrDefault(k => k.ID == item.MyPerformance.ID);
               }

               if (item.Oker != null)
               {
                  item.Oker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(k => k.ID == item.Oker.ID);
               }
            }
         }
      }

      void _skipTimer_Elapsed(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _skipTimerLock, 1, 0))
            {
               try
               {
                  _skipTimerWorker();
               }
               finally
               {
                  _skipTimerLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _skipTimerWorker()
      {
         int skipCount = 0;
         lock (this)
         {
            string msg = string.Format("{0}: Clear SkipCount {1}", DateTime.Now.ToLongTimeString(), SkipCount);
            //LocalLog.WriteMessage(msg);
            skipCount = SkipCount;
            SkipCount = 0;
            _skipTimer.Stop();
         }

         if (skipCount > 0)
         {
            if (StaticAccessor.Player != null)
            {
               //stop has a bug, as it triggers playing the next song
               //StaticAccessor.Player.Stop();
               StaticAccessor.Player.Pause(true);
            }
            int current = Current;
            switch (StaticAccessor.Configuration.PlayMode)
            {
               case PlayMode.Karaoke:
               case PlayMode.OrderedReplay:
                  if (current >= 0)
                  {
                     if (_isPlayListLocked && CurrentItem != null && !CurrentItem.IsRandomSelected)
                     {
                        current += skipCount;
                        if (current >= PlayList.Count)
                        {
                           current = current % PlayList.Count;
                        }
                     }
                     else
                     {
                        if (skipCount >= PlayList.Count)
                        {
                           PlayList.Clear();
                           current = -1;
                        }
                        else
                        {
                           //in case playlist was locked before
                           PlayList.RemoveAt(current);
                           for (int i = 0; i < skipCount - 1; i++)
                              PlayList.RemoveAt(0);
                           current = 0;
                        }
                     }
                  }
                  else
                  {
                     if (PlayList.Count > 0)
                        current = 0;
                  }
                  break;
               //case PlayMode.OrderedReplay:
               //   current += skipCount;
               //   if (current >= PlayList.Count)
               //   {
               //      current = current % PlayList.Count;
               //   }
               //   break;
               case PlayMode.RandomReplay:
                  Random rn = new Random(DateTime.Now.Millisecond + DateTime.Now.Second * 1000);
                  current = rn.Next(0, PlayList.Count);
                  break;
            }

            Current = current;
         }
      }

      void _addItemTimer_Elapsed(object sender, EventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _addItemTimerLock, 1, 0))
            {
               try
               {
                  _addItemTimerWorker();
               }
               finally
               {
                  _addItemTimerLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void _addItemTimerWorker()
      {
         List<PlayItem> pendingPlayItems = null;
         lock (this)
         {
            //validate each item
            List<PlayItem> invalidItems = new List<PlayItem>();
            StringBuilder unlocatedPath = new StringBuilder();
            foreach (PlayItem item in PendingPlayItems)
            {
               string path;
               if (!ValidatePlayItem(item, out path))
               {
                  unlocatedPath.AppendLine(path);
                  invalidItems.Add(item);
               }
            }

            if (invalidItems.Count > 0)
            {
               invalidItems.ForEach(item => PendingPlayItems.Remove(item));
               Execute.OnUIThread(() =>
                  {
                     MessageBox.Show(string.Format(Properties.Resources.EP_CannotFindFiles, unlocatedPath), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  });
               if (PendingPlayItems.Count == 0)
                  return;
            }

            if (PlayList.Count == 0 && PendingPlayItems.Count > 1)
            {
               pendingPlayItems = new List<PlayItem>();
               pendingPlayItems.Add(PendingPlayItems[0]);
               PendingPlayItems.RemoveAt(0);
            }
            else
            {
               if (PendingPlayItems.Count > 0)
               {
                  pendingPlayItems = PendingPlayItems.ToList();
                  PendingPlayItems.Clear();
               }
               _addItemTimer.Stop();
            }
         }

         if (pendingPlayItems == null ||
            pendingPlayItems.Count == 0)
            return;

         bool playFirst = CurrentItem == null && PlayList.Count == 0;
         foreach (PlayItem item in pendingPlayItems)
         {
            PlayList.Add(item);
         }

         RebuildCacheIDs();

         if (pendingPlayItems.Count > 1)
            RaisePlayListChangedEvent(new PlayListChangedEventArgs(PlayListChange.AddToEnd, null));

         if (StaticAccessor.Configuration.IsAirRemoteClient)
         {
            AirRemoteClientWrapper.AddToPlayListAsync(pendingPlayItems);
         }
         else
         {
            Action<object[]> action = ValidatePlayItems;
            action.BeginInvoke(new object[] 
               {
                  pendingPlayItems,
                  playFirst,
               }, null, null);           
         }

         RaisePlayListChangedEvent(new PlayListChangedEventArgs(PlayListChange.AddToEnd, null));
      }

      private void ValidatePlayItems(object[] args)
      {
         if (args == null || args.Length != 2 ||
           !(args[0] is List<PlayItem>) ||
           args[1].GetType() != typeof(bool))
            return;

         List<PlayItem> items = (List<PlayItem>)(args[0]);
         bool playFirst = (bool)(args[1]);

         if (items.Count == 0)
            return;

         foreach (PlayItem item in items)
         {
            try
            {
               //update ktv/mediaclip detail if LID is not validated
               if (item.KTV != null && (
                  !MediaFileIdentifier.ValidateLID(item.KTV.ID.Value) || item.KTV.Length == null))
               {
                  Guid actualID = MediaFileIdentifier.GetID(item.KTV.Path);

                  Execute.OnUIThread(() =>
                  {
                     try
                     {
                        DBManageHelper.UpdateKTVDetails(item.KTV, StaticAccessor.OkeDBAccessor, actualID);
                        //force to refresh _ktvID
                        item.KTV = item.KTV;
                        DBUpdateManager.ChangeMade();

                        //force playitem UI binding refresh
                        item.OnPropertyChanged("Duration");

                        //update playitem
                        if (item.KTV.AidAcc != null)
                        {
                           if (item.KTV.AidAcc.Value >= 0)
                           {
                              if (item.AudioTracks == null)
                                 item.AudioTracks = new List<int>();
                              if (!item.AudioTracks.Contains(item.KTV.AidAcc.Value))
                                 item.AudioTracks.Add(item.KTV.AidAcc.Value);

                              item.SelectedAudioTrack = item.KTV.AidAcc.Value;
                           }
                        }

                        if (item.KTV.AidOrg != null)
                        {
                           if (item.KTV.AidOrg.Value >= 0)
                           {
                              if (item.AudioTracks == null)
                                 item.AudioTracks = new List<int>();
                              if (!item.AudioTracks.Contains(item.KTV.AidOrg.Value))
                                 item.AudioTracks.Add(item.KTV.AidOrg.Value);
                           }
                        }

                        if (item.KTV.AidAcc != null && item.KTV.AidAcc < 0)
                        {
                           if (item.KTV.AidAcc.HasValue && item.KTV.AidAcc.Value != -3)
                           {
                              item.SelectedAudioChannel = (OkeOke.ZMPlayer.AudioChannel)(item.KTV.AidAcc.Value);
                           }
                        }
                     }
                     catch (Exception ex)
                     {
                        LocalLog.WriteMessage(ex);
                     }
                  });
               }
               else if (item.MediaClip != null &&
                  (item.MediaClip.ID == null || !MediaFileIdentifier.ValidateLID(item.MediaClip.ID.Value)))
               {
                  Execute.OnUIThread(() =>
                  {
                     try
                     {
                        DBManageHelper.UpdateMediaClipDetails(item.MediaClip, StaticAccessor.OkeDBAccessor);
                        //force to refresh _mediaClipID
                        item.MediaClip = item.MediaClip;
                     }
                     catch (Exception ex)
                     {
                        LocalLog.WriteMessage(ex);
                     }
                  });
               }

               Execute.OnUIThread(() =>
               {
                  try
                  {
                     if (item.MyPerformance != null)
                        StaticAccessor.OkeDBAccessor.UpdateHitCount(item.MyPerformance);
                     else if (item.KTV != null)
                        StaticAccessor.OkeDBAccessor.UpdateHitCount(item.KTV);
                     else
                        StaticAccessor.OkeDBAccessor.UpdateHitCount(item.MediaClip);
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                  }
               });
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }

         //make sure player can play this item
         string path;
         if (ValidatePlayItem(items[0], out path) && playFirst)
         {
            Execute.OnUIThread(() =>
               {
                  Current = 0;
               });
         }
      }

      public void IncrementSkipCount()
      {
         lock (this)
         {
            SkipCount++;
            string msg = string.Format("{0}: SkipCount {1}", DateTime.Now.ToLongTimeString(), SkipCount);
            //LocalLog.WriteMessage(msg);
            _skipTimer.Stop();
            _skipTimer.Start();
         }
      }

      public void AddPendingPlayItems(List<PlayItem> items, int insertIndex = -1)
      {
         lock (this)
         {
            if (insertIndex < 0)
            {
               PendingPlayItems.AddRange(items);
               items.ForEach(item => _cacheIDs.Add(item.MediaID));
               _addItemTimer.Stop();
               _addItemTimer.Start();
            }
            else
            {
               if (insertIndex == 0 && PlayList.Count > 0)
               {
                  if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke && !this.IsPlayListLocked)
                  {
                     //karaoke mode and play list not locked, the current is always at index 0, can't add items before that
                     insertIndex = 1;
                  }
               }

               PlayItem currentItem = CurrentItem;
               items.Reverse();
               items.ForEach(item => PlayList.Insert(insertIndex, item));
               if (currentItem != null)
                  _current = PlayList.IndexOf(currentItem);
            }
         }
      }

      public void MovePlayItems(List<PlayItem> items, int insertIndex)
      {
         lock (this)
         {
            List<PlayItem> itemsTobeMoved = items.Intersect(PlayList).ToList();
            PlayItem currentItem = CurrentItem;

            if (insertIndex < 0)
            {
               //move to end
               itemsTobeMoved.ForEach(item => PlayList.Remove(item));
               itemsTobeMoved.ForEach(item => PlayList.Add(item));
               _current = PlayList.IndexOf(currentItem);
            }
            else
            {
               if (insertIndex == 0)
               {
                  if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke && !this.IsPlayListLocked)
                  {
                     //karaoke mode and play list not locked, the current is always at index 0, can't move items before that
                     return;
                  }
               }

               itemsTobeMoved.ForEach(item => PlayList.Remove(item));
               itemsTobeMoved.Reverse();
               itemsTobeMoved.ForEach(item => PlayList.Insert(insertIndex, item));
               _current = PlayList.IndexOf(currentItem);
            }
         }
      }

      private void RaisePlayListChangedEvent(PlayListChangedEventArgs e)
      {
         if (PlayListChanged != null)
         {
            PlayListChanged(this, e);
         }

         if (StaticAccessor.Configuration.AutoSaveCurrentPlayList)
            SaveCurrentList();
      }

      /// <summary>
      /// manually set current to -1 in UI
      /// </summary>
      public void PlayingStopped()
      {
         _current = -1;
      }

      public void PlayFirst()
      {
         lock (this)
         {
            Current = 0;
         }
      }

      public void PlayNext()
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _playNextLock, 1, 0))
            {
               try
               {
                  PlayNext_DoWork();
               }
               finally
               {
                  _playNextLock = 0;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private void PlayNext_DoWork()
      {
         lock (this)
         {
            if (StaticAccessor.Player != null)
               StaticAccessor.Player.Stop();
            int next;
            switch (StaticAccessor.Configuration.PlayMode)
            {
               case PlayMode.Karaoke:
               case PlayMode.OrderedReplay:
                  if (Current >= 0)
                  {
                     if (_isPlayListLocked && CurrentItem != null && !CurrentItem.IsRandomSelected)
                     {
                        next = _current + 1;
                        if (next < 0 || next >= PlayList.Count)
                        {
                           next = 0;
                        }
                        Current = next;
                     }
                     else
                     {
                        Dispatcher.Invoke(new Action(() =>
                        {
                           //remove current
                           if (PlayList.Count > Current && Current >= 0)
                           {
                              PlayList.RemoveAt(Current);
                           }
                           //set current playing
                           if (PlayList.Count > 0)
                           {
                              if (PlayList.Count <= _current)
                                 Current = 0;
                              else
                                 Current = _current;
                           }
                           else
                           {
                              Current = -1;
                           }
                        }));
                     }
                  }
                  else
                  {
                     if (PlayList.Count > 0)
                     {
                        Current = 0;
                     }
                  }
                  break;               
               case PlayMode.RandomReplay:
                  Random rn = new Random(DateTime.Now.Millisecond + DateTime.Now.Second * 1000);
                  Current = rn.Next(0, PlayList.Count);
                  break;
            }            
         }
      }

      /// <summary>
      /// obsoleted
      /// </summary>
      /// <param name="item"></param>
      #region old add method
      //private void Add(PlayItem item)
      //{
      //   lock (this)
      //   {
      //      try
      //      {
      //         Dispatcher.Invoke(new Action(() =>
      //          {
      //             PlayList.Add(item);

      //             RaisePlayListChangedEvent(new PlayListChangedEventArgs(PlayListChange.AddToEnd, item));
      //          }));

      //         //update ktv/mediaclip detail if LID is not validated
      //         if (item.KTV != null && !MediaFileIdentifier.ValidateLID(item.KTV.ID.Value))
      //         {
      //            DBManageHelper.UpdateKTVDetails(item.KTV, StaticAccessor.OkeDBAccessor);
      //            DBUpdateManager.ChangeMade();

      //            //update playitem
      //            if (item.KTV.AidAcc != null)
      //            {
      //               if (item.KTV.AidAcc.Value >= 0)
      //               {
      //                  item.AudioTracks.Add(item.KTV.AidAcc.Value);

      //                  item.SelectedAudioTrack = item.KTV.AidAcc.Value;
      //               }
      //            }

      //            if (item.KTV.AidOrg != null)
      //            {
      //               if (item.KTV.AidOrg.Value >= 0)
      //                  item.AudioTracks.Add(item.KTV.AidOrg.Value);
      //            }

      //            if (item.KTV.AidAcc != null && item.KTV.AidAcc < 0 && item.KTV.AidAcc != -3)
      //            {
      //               item.SelectedAudioChannel = (OkeOke.ZMPlayer.AudioChannel)(item.KTV.AidAcc.Value);
      //            }
      //         }
      //         else if (item.MediaClip != null &&
      //            (item.MediaClip.ID == null || !MediaFileIdentifier.ValidateLID(item.MediaClip.ID.Value)))
      //         {
      //            DBManageHelper.UpdateMediaClipDetails(item.MediaClip, StaticAccessor.OkeDBAccessor);
      //         }

      //         if (item.MyPerformance != null)
      //            StaticAccessor.OkeDBAccessor.UpdateHitCount(item.MyPerformance);
      //         else if (item.KTV != null)
      //            StaticAccessor.OkeDBAccessor.UpdateHitCount(item.KTV);
      //         else
      //            StaticAccessor.OkeDBAccessor.UpdateHitCount(item.MediaClip);
      //      }
      //      catch (Exception ex)
      //      {
      //         LocalLog.WriteMessage(ex);
      //      }
      //   }
      //}
      #endregion

      public void RemoveAt(int index)
      {
         lock (this)
         {
            if (index == Current)
               return;

            if (index >= 0 && index < PlayList.Count)
            {
               if (index == Current)
               {
                  Current = -1;
                  if (CurrentPlayingChanged != null)
                  {
                     CurrentPlayingChanged(this, null);
                  }
               }

               Dispatcher.Invoke(new Action(() =>
              {
                 if (_current > index)
                    _current--;
                 if (index >= 0 && index < PlayList.Count)
                    PlayList.RemoveAt(index);
                 RebuildCacheIDs();
                 RaisePlayListChangedEvent(null);
              }));

            }
         }
      }

      public void MoveUp(int index)
      {
         lock (this)
         {
            if (index == _current)
               return;

            if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke && (index == 1))
               return;

            if (index == 0)
               return;

            if (index > 0 && index < PlayList.Count)
            {
               if (index - 1 == _current)
               {
                  int next = _current + 1;
                  if (next < 0 || next >= PlayList.Count)
                  {
                     next = 0;
                  }
                  _current = next;
               }
               else if (index == _current)
               {
                  int next = _current - 1;
                  if (next < 0 || next >= PlayList.Count)
                  {
                     next = 0;
                  }
                  _current = next;
               }

               PlayItem item = PlayList[index];
               Dispatcher.Invoke(new Action(() =>
                {
                   PlayList.RemoveAt(index);
                   PlayList.Insert(index - 1, item);
                   RebuildCacheIDs();
                   RaisePlayListChangedEvent(null);
                }));
            }
         }
      }

      public void MoveDown(int index)
      {
         lock (this)
         {
            if (index == Current)
               return;

            if (index == PlayList.Count - 1)
               return;

            if (index >= 0 && index < PlayList.Count - 1)
            {
               if (index + 1 == _current)
               {
                  int next = _current - 1;
                  if (next < 0 || next >= PlayList.Count)
                  {
                     next = 0;
                  }
                  _current = next;
               }
               else if (index == _current)
               {
                  int next = _current + 1;
                  if (next < 0 || next >= PlayList.Count)
                  {
                     next = 0;
                  }
                  _current = next;
               }
               PlayItem item = PlayList[index];
               Dispatcher.Invoke(new Action(() =>
                {
                   PlayList.RemoveAt(index);
                   PlayList.Insert(index + 1, item);
                   RebuildCacheIDs();
                   RaisePlayListChangedEvent(null);
                }));
            }
         }
      }

      public int MoveToTop(int index)
      {
         lock (this)
         {
            if (index == _current || 
               index == _current + 1)
               return index;

            if (index >= 0 && index < PlayList.Count)
            {
               PlayItem item = PlayList[index];
               int newPosition = 0;
               if (index > _current)
                  newPosition = _current + 1;
               else
               {
                  newPosition = _current;
                  _current -= 1;
               }
               Dispatcher.Invoke(new Action(() =>
               {
                  PlayList.RemoveAt(index);
                  try
                  {
                     if (newPosition >= PlayList.Count || newPosition < 0)
                        newPosition = 0;
                     PlayList.Insert(newPosition, item);
                  }
                  catch 
                  {
                     PlayList.Insert(0, item);
                  }
                  RebuildCacheIDs();
                  RaisePlayListChangedEvent(null);
               }));

               return newPosition;
            }
            else
               return index;

            //if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke && (index == 1))
            //   return;

            //if (index == 0)
            //   return;

            //if (index > 0 && index < PlayList.Count)
            //{
            //   if (!IsPlayListLocked)
            //   {
            //      if (index != 1)
            //      {
            //         PlayItem item = PlayList[index];
            //         Dispatcher.Invoke(new Action(() =>
            //          {
            //             PlayList.RemoveAt(index);
            //             PlayList.Insert(1, item);
            //             RaisePlayListChangedEvent(null);
            //          }));
            //      }
            //   }
            //   else
            //   {
            //      if (index > Current)
            //      {
            //         int next = _current + 1;
            //         if (next < 0 || next >= PlayList.Count)
            //         {
            //            next = 0;
            //         }
            //         _current = next;
            //      }
            //      else if (index == Current)
            //      {
            //         _current = 0;
            //      }
            //      PlayItem item = PlayList[index];
            //      Dispatcher.Invoke(new Action(() =>
            //       {
            //          PlayList.RemoveAt(index);
            //          PlayList.Insert(0, item);
            //          RaisePlayListChangedEvent(null);
            //       }));
            //   }
            //}
         }
      }

      public void MoveToBottom(int index)
      {
         lock (this)
         {
            if (index > 0 && index < PlayList.Count)
            {
               if (index < _current)
               {
                  int next = _current + 1;
                  if (next < 0 || next >= PlayList.Count)
                  {
                     next = 0;
                  }
                  _current = next;
               }
               else if (index == Current)
               {
                  _current = PlayList.Count - 1;
               }
               PlayItem item = PlayList[index];
               Dispatcher.Invoke(new Action(() =>
                {
                   PlayList.RemoveAt(index);
                   PlayList.Insert(PlayList.Count, item);
                   RebuildCacheIDs();
                   RaisePlayListChangedEvent(null);
                }));
            }
         }
      }

      public void SaveCurrentListTo(string fileName)
      {
         if (string.IsNullOrEmpty(fileName))
            throw new ArgumentNullException();

         try
         {
            //error from system b997729e-8d8b-2171-338c-acfebd97e9f8
            foreach (PlayItem item in PlayList)
            {
               if (item.SelectedAudioChannel != OkeOke.ZMPlayer.AudioChannel.Left ||
                  item.SelectedAudioChannel != OkeOke.ZMPlayer.AudioChannel.Right)
                  item.SelectedAudioChannel = null;
            }

            try
            {
               using (FileStream stream = new FileStream(fileName, FileMode.Create, FileAccess.Write))
               {
                  SavedPlayList pl = new SavedPlayList()
                  {
                     PlayList = this.PlayList.ToList(),
                     Current = this.Current,
                  };
                  DataContractSerializer serializer = new DataContractSerializer(typeof(SavedPlayList));
                  serializer.WriteObject(stream, pl);
               }
            }
            catch 
            {
               //ignore any file access error
               return;
            }

            string name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            if (this.PlayListLoadHistory.PlayListLoaded.ContainsKey(name))
               this.PlayListLoadHistory.PlayListLoaded[name] = DateTime.Now;
            else
               this.PlayListLoadHistory.PlayListLoaded.Add(name, DateTime.Now);

            this.SavePlayListLoadHistory();
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      public void LoadPlayList(string fileName, out int current)
      {
         if (string.IsNullOrEmpty(fileName))
            throw new ArgumentNullException();

         current = -1;

         //stop player
         if (Current >= 0)
            Current = -1;

         SavedPlayList pl = null;
         using (FileStream fStream = new FileStream(fileName, FileMode.Open))
         {
            XmlReader reader = XmlReader.Create(fStream);
            DataContractSerializer serializer = new DataContractSerializer(typeof(SavedPlayList));
            pl = serializer.ReadObject(reader) as SavedPlayList;
         }

         if (pl != null)
         {
            //init ID
            foreach (PlayItem item in pl.PlayList)
            {
               if (item.ID == Guid.Empty)
                  item.ID = Guid.NewGuid();
            }

            Dispatcher.Invoke(new Action(() =>
             {
                PlayList.Clear();
                pl.PlayList.ForEach(item => PlayList.Add(item));
             }));
            current = pl.Current;
            if (current < 0 && PlayList.Count > 0)
               current = 0;
         }

         if (!string.Equals(System.IO.Path.GetFileName(fileName), "LastPlayList.tpl", StringComparison.InvariantCultureIgnoreCase))
         {
            string name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            if (this.PlayListLoadHistory.PlayListLoaded.ContainsKey(name))
               this.PlayListLoadHistory.PlayListLoaded[name] = DateTime.Now;
            else
               this.PlayListLoadHistory.PlayListLoaded.Add(name, DateTime.Now);
         }

         if (!fileName.ToUpperInvariant().EndsWith("LastPlayList.tpl".ToUpperInvariant()))
            this.SavePlayListLoadHistory();
      }

      public void SavePlayListLoadHistory()
      {
         try
         {
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(
               StaticAccessor.Configuration.IsAirRemoteClient ? "AirRemote" : "Data", "PlayList"));
            string file = System.IO.Path.Combine(path, "PlayListLoadedHistory.xml");

            if (!Directory.Exists(path))
               Directory.CreateDirectory(path);

            if (File.Exists(file))
               File.Delete(file);

            using (FileStream fStream = new FileStream(file, FileMode.Create, FileAccess.Write))
            {
               DataContractSerializer serializer = new DataContractSerializer(typeof(PlayListLoadHistory));
               serializer.WriteObject(fStream, PlayListLoadHistory);
            }

            if (PlayListLoadHistoryChanged != null)
               PlayListLoadHistoryChanged(this, null);
         }
         catch 
         {
            //hide possible exception when failed to overwrite the file
         }
      }

      public void LoadPlayListLoadHistory()
      {
         string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         string file = System.IO.Path.Combine(path, "PlayListLoadedHistory.xml");
         if (File.Exists(file))
         {
            using (FileStream fStream = new FileStream(file, FileMode.Open))
            {
               XmlReader reader = XmlReader.Create(fStream);
               DataContractSerializer serializer = new DataContractSerializer(typeof(PlayListLoadHistory));
               PlayListLoadHistory = serializer.ReadObject(reader) as PlayListLoadHistory;
            }
         }
      }

      public string GetQueueHint()
      {
         StringBuilder hint = new StringBuilder();
         if (CurrentItem == null)
            return string.Empty;

         string msg = GetHintString(CurrentItem);

         hint.Append(Properties.Resources.N_CurrentPlaying + ": " + msg);
         hint.Append("              ");

         PlayItem item = null;
         switch (StaticAccessor.Configuration.PlayMode)
         {
            case PlayMode.Karaoke:
            case PlayMode.OrderedReplay:
               if (PlayList.Count > _current + 1)
               {
                  item = PlayList[_current + 1];
                  hint.Append(Properties.Resources.N_NextItem + ": " + GetHintString(item));
               }
               break;
            case PlayMode.RandomReplay:
               hint.Append(Properties.Resources.N_NextItem + ": " + Properties.Resources.N_RandomItem);
               break;
         }

         return hint.ToString();
      }

      private string GetHintString(PlayItem item)
      {
         if (item == null)
            return string.Empty;

         string msg = string.Empty;
         if (item.MyPerformance != null && item.MyPerformance.Path != null)
            msg = string.Format("{0} - {1}{2}", item.MyPerformance.Oker == null ? Properties.Resources.N_Unknown : item.MyPerformance.Oker.Name,
               System.IO.Path.GetFileNameWithoutExtension(item.MyPerformance.Path),
               item.MyPerformance.Length.HasValue ? string.Format(" [{0}]", ConvertersHolder.DurationConverter.Convert(item.MyPerformance.Length.Value, null, null, null)) : string.Empty);
         else if (item.KTV != null)
         {
            if (item.KTV.Length == null &&
               MediaFileIdentifier.ValidateLID(item.KTV.ID.Value) &&
               (item.KTV.Path != null && System.IO.Path.GetExtension(item.KTV.Path).ToLowerInvariant() != ".zip" ))
            {
               msg = string.Format("{0}: {1}({2})", Properties.Resources.N_FailedToGetMediaFormat, item.KTV.SongName, item.KTV.Path);
            }
            else
            {
               msg = string.Format("{0} - {1}{2}", item.KTV.Singer == null ? Properties.Resources.N_Unknown : item.KTV.Singer.Name,
                  item.KTV.SongName,
                  item.KTV.Length.HasValue ? string.Format(" [{0}]", ConvertersHolder.DurationConverter.Convert(item.KTV.Length.Value, null, null, null)) : string.Empty);
            }
         }
         else if (item.MediaClip != null)
         {
            if (item.MediaClip.Length == null &&
               MediaFileIdentifier.ValidateLID(item.MediaClip.ID.Value) &&
               (item.MediaClip.Path != null && System.IO.Path.GetExtension(item.MediaClip.Path).ToLowerInvariant() != ".zip"))
            {
               msg = string.Format("{0}: {1}({2})", Properties.Resources.N_FailedToGetMediaFormat, item.MediaClip.Name, item.MediaClip.Path);
            }
            else
            {
               msg = string.Format("{0} [{1}]", item.MediaClip.Name,
                  item.MediaClip.Length.HasValue ? ConvertersHolder.DurationConverter.Convert(item.MediaClip.Length.Value, null, null, null) : 0);
            }
         }
         return msg;
      }

      public static bool ValidatePlayItem(PlayItem item, out string path)
      {
         path = null;

         //no need to check file existing on local machine if running as air remote client
         if (StaticAccessor.Configuration.IsAirRemoteClient)
            return true;

         if (item == null)
            return false;

         bool valid = false;

         string filePath = null;

         Execute.OnUIThread(() =>
            {
               if (item.KTV != null && item.MyPerformance == null)
               {
                  filePath = item.KTV.Path;
                  valid = FileSystemHelper.FileExist(item.KTV.Path);

                  if (!valid &&
                     AdminSetting.Instance.IsCommercialMode &&
                     AdminSetting.Instance.BackupSongDisks != null &&
                     AdminSetting.Instance.BackupSongDisks.Count > 0 &&
                     !string.IsNullOrEmpty(filePath) &&
                     filePath.Length > 1)
                  {
                     string fileRelativePath = filePath.Substring(1);

                     foreach (string disk in AdminSetting.Instance.BackupSongDisks)
                     {
                        //Test file access
                        if (FileSystemHelper.FileExist(disk + fileRelativePath))
                        {
                           item.KTV.Path = disk + fileRelativePath;
                           valid = true;
                           //LocalLog.WriteMessage(string.Format("File found: {0}", disk + fileRelativePath));
                           break;
                        }
                        else
                        {
                           //LocalLog.WriteMessage(string.Format("File NOT found: {0}", disk + fileRelativePath));
                        }
                     }
                  }

                  //adjust acc, org setting
                  bool changeMade = false;
                  DBManageHelper.AdjustKTVAudioSetting(item.KTV, out changeMade);
                  if (changeMade)
                  {
                     try
                     {
                        StaticAccessor.SubmitMyDBChanges();
                     }
                     catch (Exception ex)
                     {
                        ExceptionHandler.HandleException(ex);
                     }
                  }
               }
               else if (item.KTV != null && item.MyPerformance != null)
               {
                  if (string.IsNullOrEmpty(item.KTV.Path) || !FileSystemHelper.FileExist(item.KTV.Path))
                  {
                     item.KTV = null;
                     filePath = string.Format("{0}", item.MyPerformance.Path);
                     valid = (!string.IsNullOrEmpty(item.MyPerformance.Path) && FileSystemHelper.FileExist(item.MyPerformance.Path)) ||
                        (!string.IsNullOrEmpty(item.MyPerformance.VideoPath) && FileSystemHelper.FileExist(item.MyPerformance.VideoPath));
                  }
                  else
                  {
                     filePath = string.Format("{0}; {1}", item.KTV.Path, item.MyPerformance.Path);
                     valid = FileSystemHelper.FileExist(item.KTV.Path) && (
                        (!string.IsNullOrEmpty(item.MyPerformance.Path) && FileSystemHelper.FileExist(item.MyPerformance.Path)) ||
                        (!string.IsNullOrEmpty(item.MyPerformance.VideoPath) && FileSystemHelper.FileExist(item.MyPerformance.VideoPath)));
                  }
               }
               else if (item.KTV == null && item.MyPerformance != null)
               {
                  if (!string.IsNullOrEmpty(item.MyPerformance.VideoPath))
                     filePath = item.MyPerformance.VideoPath;
                  else
                     filePath = item.MyPerformance.Path;
                  valid = FileSystemHelper.FileExist(filePath);

                  
               }
               else if (item.KTV == null && item.MyPerformance == null && item.MediaClip != null)
               {
                  filePath = item.MediaClip.Path;
                  valid = FileSystemHelper.FileExist(item.MediaClip.Path);
               }
            });

         path = filePath;
         return valid;
      }

      public void PlayCurrent(double position = 0, bool autoSelectAudioTrack = true)
      {
         PlayItem currentItem = CurrentItem;

         if (currentItem == null || StaticAccessor.Player == null)
            return;

         currentItem.StartPosition = position;

         string path;
         if (!ValidatePlayItem(currentItem, out path))
         {
            if (currentItem != null)
            {
               string itemName = string.Empty;
               if (currentItem.KTV == null && currentItem.MediaClip == null && currentItem.MyPerformance == null)
               {
                  itemName = Properties.Resources.N_SelectedPlayItem;
               }
               else
                  itemName = currentItem.KTV != null ? currentItem.KTV.SongName :
                    currentItem.MediaClip != null ? currentItem.MediaClip.Name : currentItem.MyPerformance.Path;//Properties.Resources.N_MyPerformance;

               Execute.OnUIThread(() =>
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_PlayItemFailedMsg, itemName),
                      Properties.Resources.N_PlayItemFailed, MessageBoxButton.OK, MessageBoxImage.Error);
               });

               //remove item
               if (!IsPlayListLocked)
               {
                  PlayList.Remove(currentItem);
               }
            }

            //indicate nothing is playing            
            PlayNext();
            return;
         }
         else
         {
            if (!StaticAccessor.Player.Visible &&
               !StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StaticAccessor.Player.ShowHideUI(true);

               if (!StaticAccessor.Configuration.IntegratePlayerInMainUI)
               {
                  if (StaticAccessor.Configuration.IsPlayerNotTopMost)
                     StaticAccessor.Player.PlayerViewState = ViewState.Normal;
                  else
                     StaticAccessor.Player.PlayerViewState = ViewState.CompactMode;

                  if (StaticAccessor.Configuration.AutoMaxPlayer != DisplayOption.None)
                  {
                     StaticAccessor.Player.SetStartPosition(System.Windows.Forms.FormStartPosition.Manual);
                  }

                  if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Primary)
                  {
                     StaticAccessor.Player.SetLocation(System.Windows.Forms.Screen.AllScreens.First(screen => screen.Primary).WorkingArea.Location);
                  }
                  else if (StaticAccessor.Configuration.AutoMaxPlayer == DisplayOption.Secondary)
                  {
                     try
                     {
                        StaticAccessor.Player.SetLocation(System.Windows.Forms.Screen.AllScreens.First(screen => !screen.Primary).WorkingArea.Location);
                     }
                     catch
                     {
                        //no second display
                        StaticAccessor.Player.SetStartPosition(System.Windows.Forms.FormStartPosition.CenterScreen);
                        StaticAccessor.Player.SetWindowState(System.Windows.Forms.FormWindowState.Normal);
                     }
                  }

                  if (StaticAccessor.Configuration.AutoMaxPlayer != DisplayOption.None)
                  {
                     StaticAccessor.Player.ShowHideUI(true);
                     StaticAccessor.Player.PlayerViewState = ViewState.FullScreen;
                  }
               }

               StaticAccessor.Player.ShowHideUI(true);
            }

            //init
            StaticAccessor.Player.SelectedChannel = null;
            StaticAccessor.Player.SelectedTrack = null;

            string mediaFile = null;
            string extraAudio = null;
            MediaInfo mediaInfo = new MediaInfo();

            if (currentItem.KTV == null && currentItem.MediaClip == null)
            {
               if (!string.IsNullOrEmpty(currentItem.MyPerformance.VideoPath))
                  mediaFile = currentItem.MyPerformance.VideoPath;
               else
                  mediaFile = currentItem.MyPerformance.Path;
               mediaInfo.Path = mediaFile;
            }
            else if (currentItem.KTV != null)
            {
               mediaFile = currentItem.KTV.Path;
               if (currentItem.MyPerformance != null)
               {
                  if (!string.IsNullOrEmpty(currentItem.MyPerformance.VideoPath))
                  {
                     mediaFile = currentItem.MyPerformance.VideoPath;
                     mediaInfo.Path = mediaFile;
                  }
                  else
                  {
                     extraAudio = currentItem.MyPerformance.Path;

                     if (string.IsNullOrEmpty(mediaFile))
                     {
                        mediaFile = extraAudio;
                        mediaInfo.Path = mediaFile;
                     }
                  }
               }

               if (!(currentItem.MyPerformance != null &&
                  !string.IsNullOrEmpty(currentItem.MyPerformance.VideoPath)))
               {
                  mediaInfo.AidAcc = currentItem.KTV.AidAcc;
                  mediaInfo.AidOrg = currentItem.KTV.AidOrg;
                  mediaInfo.Codec = currentItem.KTV.Codec;
                  mediaInfo.Duration = currentItem.KTV.Length;
                  mediaInfo.Height = currentItem.KTV.Height;
                  mediaInfo.Width = currentItem.KTV.Width;
                  mediaInfo.Path = currentItem.KTV.Path;
                  mediaInfo.VolumeAdjust = currentItem.KTV.VolumeAdjust;
                  mediaInfo.FrameRate = currentItem.KTV.FPS;
                  mediaInfo.Note = currentItem.KTV.Note;
                  
                  if (AdminSetting.Instance.IsCommercialMode &&
                     AdminSetting.Instance.BackupSongDisks != null &&
                     AdminSetting.Instance.BackupSongDisks.Count > 0 &&
                     !string.IsNullOrEmpty(currentItem.KTV.Path) &&
                     currentItem.KTV.Path.Length > 1)
                  {
                     if (!FileSystemHelper.FileExist(currentItem.KTV.Path))
                     {
                        string fileRelativePath = currentItem.KTV.Path.Substring(1);

                        foreach (string disk in AdminSetting.Instance.BackupSongDisks)
                        {
                           //Test file access
                           if (FileSystemHelper.FileExist(disk + fileRelativePath))
                           {
                              mediaFile = disk + fileRelativePath;
                              mediaInfo.Path = mediaFile;
                              //LocalLog.WriteMessage(string.Format("Media File found: {0}", disk + fileRelativePath));
                              break;
                           }
                           else
                           {
                              //LocalLog.WriteMessage(string.Format("Media File NOT found: {0}", disk + fileRelativePath));
                           }
                        }
                     }
                  }

                  if (mediaInfo.AidAcc != null && mediaInfo.AidAcc.Value >= 0)
                     mediaInfo.AudioTracks.Add(mediaInfo.AidAcc.Value);

                  if (mediaInfo.AidOrg != null && mediaInfo.AidOrg.Value >= 0)
                     mediaInfo.AudioTracks.Add(mediaInfo.AidOrg.Value);

                  if (!string.IsNullOrEmpty(currentItem.KTV.AudioTracks))
                  {
                     //parse track ids
                     string[] idstrings = currentItem.KTV.AudioTracks.Split(',');
                     List<int> ids = new List<int>();
                     foreach (string s in idstrings)
                     {
                        int id;
                        if (int.TryParse(s, out id))
                        {
                           ids.Add(id);
                        }
                     }
                     ids = (from i in ids
                            orderby i
                            select i).ToList();
                     if (ids.Count > 1 &&
                        mediaInfo.AidAcc.HasValue &&
                        mediaInfo.AidOrg.HasValue &&
                        mediaInfo.AidAcc.Value >= 0 &&
                        mediaInfo.AidOrg.Value >= 0)
                     {
                        int oldAidAcc = mediaInfo.AidAcc.Value;
                        int oldAidOrg = mediaInfo.AidOrg.Value;
                        if (!ids.Contains(oldAidAcc))
                        {
                           if (oldAidAcc > oldAidOrg)
                              mediaInfo.AidAcc = ids[1];
                           else
                              mediaInfo.AidAcc = ids[0];
                        }

                        if (!ids.Contains(oldAidOrg))
                        {
                           if (oldAidAcc > oldAidOrg)
                              mediaInfo.AidOrg = ids[0];
                           else
                              mediaInfo.AidOrg = ids[1];
                        }
                     }
                  }
               }

               if (autoSelectAudioTrack)
               {
                  #region select audio track/channel
                  bool playOriginal = true;
                  if (currentItem.IsRandomSelected)
                  {
                     if (StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong)
                        playOriginal = false;
                  }
                  else
                  {
                     if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
                        playOriginal = false;
                  }

                  if (!playOriginal)
                  {
                     if (mediaInfo.AidAcc != null && mediaInfo.AidAcc.Value >= 0)
                     {
                        currentItem.SelectedAudioTrack = mediaInfo.AidAcc.Value;
                        currentItem.SelectedAudioChannel = null;
                        currentItem.VoiceRemoval = false;
                     }
                     else
                     {
                        if (mediaInfo.AidAcc != null && mediaInfo.AidAcc != -3)
                        {
                           if (mediaInfo.AidAcc <= 0)
                           {
                              currentItem.SelectedAudioChannel = (mediaInfo.AidAcc == null || mediaInfo.AidAcc.Value == (int)OkeOke.ZMPlayer.AudioChannel.Left) ?
                                 OkeOke.ZMPlayer.AudioChannel.Left : OkeOke.ZMPlayer.AudioChannel.Right;
                              currentItem.SelectedAudioTrack = null;
                           }
                           else
                           {
                              currentItem.SelectedAudioChannel = null;
                              currentItem.SelectedAudioTrack = mediaInfo.AidAcc;
                           }
                           currentItem.VoiceRemoval = false;
                        }
                        else
                        {
                           currentItem.SelectedAudioChannel = null;
                           if (mediaInfo.AidOrg != null && mediaInfo.AidOrg.Value >= 0)
                              currentItem.SelectedAudioTrack = mediaInfo.AidOrg.Value;
                           else
                           {
                              if (currentItem.MediaClip == null &&
                                 currentItem.MyPerformance == null)
                                 currentItem.SelectedAudioTrack = 0;
                           }

                           if (currentItem.MediaClip == null &&
                              currentItem.MyPerformance == null)
                              currentItem.VoiceRemoval = true;
                        }
                     }
                  }
                  else
                  {
                     if (mediaInfo.AidOrg != null && mediaInfo.AidOrg.Value >= 0)
                     {
                        currentItem.SelectedAudioTrack = mediaInfo.AidOrg.Value;
                        currentItem.SelectedAudioChannel = null;
                        currentItem.VoiceRemoval = false;
                     }
                     else
                     {
                        if (mediaInfo.AidOrg.HasValue && mediaInfo.AidOrg.Value != -3)
                        {
                           currentItem.SelectedAudioChannel = (mediaInfo.AidOrg == null || mediaInfo.AidOrg.Value == (int)OkeOke.ZMPlayer.AudioChannel.Left) ?
                              OkeOke.ZMPlayer.AudioChannel.Left : OkeOke.ZMPlayer.AudioChannel.Right;
                           currentItem.SelectedAudioTrack = null;
                           currentItem.VoiceRemoval = false;
                        }
                        else
                        {
                           currentItem.SelectedAudioChannel = null;
                           currentItem.SelectedAudioTrack = mediaInfo.AidOrg.HasValue ? mediaInfo.AidOrg : 0;
                           currentItem.VoiceRemoval = true;
                        }
                     }
                  }
                  #endregion
               }

            }
            else if (currentItem.MediaClip != null)
            {
               mediaFile = currentItem.MediaClip.Path;

               if (string.IsNullOrEmpty(currentItem.MediaClip.Codec) ||
                  currentItem.MediaClip.AudioTracks == null)
               {
                  MediaInfo info = new MediaInfo();
                  info.Path = currentItem.MediaClip.Path;
                  if (MediaFileHelper.GetVideoInfo(ref info))
                  {
                     currentItem.MediaClip.Codec = info.Codec;
                     currentItem.MediaClip.Length = info.Duration;
                     currentItem.MediaClip.Height = info.Height;
                     currentItem.MediaClip.Width = info.Width;
                     if (info.AudioTracks.Count > 1)
                     {
                        StringBuilder tracks = new StringBuilder();
                        info.AudioTracks.ForEach(t => tracks.Append(string.Format("{0},", t)));
                        currentItem.MediaClip.AudioTracks = tracks.ToString().TrimEnd(',');
                        if (autoSelectAudioTrack)
                           currentItem.SelectedAudioTrack = info.AudioTracks[0];
                     }
                     else
                     {
                        currentItem.MediaClip.AudioTracks = info.ChannelCount == 1 ? "-1" :
                           (info.AudioTracks != null && info.AudioTracks.Count > 0 ? info.AudioTracks[0].ToString() : null);
                        if (autoSelectAudioTrack)
                        {
                           if (info.AudioTracks.Count == 1)
                              currentItem.SelectedAudioTrack = info.AudioTracks[0];
                        }
                     }
                  }
                  else
                  {
                     currentItem.MediaClip.Codec = "unknown";
                  }

                  bool modified;
                  string message;
                  OkeDBHelper.ValidateMediaClipProperty(currentItem.MediaClip, out modified, out message);
                  if (modified)
                  {
                     LocalLog.WriteMessage(message);
                  }

                  StaticAccessor.SubmitMyDBChanges();
               }

               if (autoSelectAudioTrack)
               {
                  currentItem.SelectedAudioChannel = null;
                  currentItem.VoiceRemoval = false;
               }
               mediaInfo.Codec = currentItem.MediaClip.Codec;
               mediaInfo.Duration = currentItem.MediaClip.Length;
               mediaInfo.Height = currentItem.MediaClip.Height;
               mediaInfo.Width = currentItem.MediaClip.Width;
               mediaInfo.Path = currentItem.MediaClip.Path;
               mediaInfo.VolumeAdjust = currentItem.MediaClip.VolumeAdjust;
               mediaInfo.Note = currentItem.MediaClip.Note;
            }

            StaticAccessor.Player.VoiceRemoval = currentItem.VoiceRemoval;
            StaticAccessor.Player.SelectedTrack = currentItem.SelectedAudioTrack;
            StaticAccessor.Player.SelectedChannel = currentItem.SelectedAudioChannel;

            if (currentItem.IsRandomSelected && StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong)
               StaticAccessor.Player.IsKaraokeMode = true;
            else
               StaticAccessor.Player.IsKaraokeMode = StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke;

            if (currentItem.MyPerformance != null)
            {
               if (mediaInfo.AidOrg.HasValue && mediaInfo.AidOrg >= 0)
                  StaticAccessor.Player.SelectedTrack = mediaInfo.AidOrg;
               else if (mediaInfo.AidOrg.HasValue && mediaInfo.AidOrg < 0)
                  StaticAccessor.Player.SelectedChannel = (OkeOke.ZMPlayer.AudioChannel)mediaInfo.AidOrg.Value;
            }

            if (StaticAccessor.Configuration.UseStreamPlayServer)
            {
               StreamPlayClientWrapper.PlayAsync(currentItem.ID,
                  StaticAccessor.Configuration.StreamPlayLocalHost,
                  StaticAccessor.Configuration.StreamPlayLocalPort,
                  "",
                  mediaInfo,
                  currentItem.StartPosition,
                  (int?)StaticAccessor.Player.SelectedChannel,
                  StaticAccessor.Player.SelectedTrack,
                  StaticAccessor.Player.AudioFilters,
                  StaticAccessor.Player.VoiceRemoval);
            }
            else
            {
               StaticAccessor.Player.Play(mediaFile, extraAudio, mediaInfo, currentItem.StartPosition);
               if (currentItem.KTV != null && currentItem.KTV.Singer != null)
               {
                  //audio only
                  string ext = Path.GetExtension(mediaFile).ToUpperInvariant().TrimStart('.');
                  if (ext == "MP3" ||
                     ext == "WMA" ||
                     ext == "MP2" ||
                     ext == "WAV")
                  {
                     string lrcFile = mediaFile.ToUpperInvariant().Replace("." + ext, ".lrc");
                     if (!File.Exists(lrcFile))
                     {
                        Thread t = new Thread(() => LRCServiceClientWrapper.ShowLRCInPlayer(currentItem.KTV.SongName, currentItem.KTV.Singer.Name));
                        t.Start();
                     }
                  }
               }
            }

            if (currentItem.IsRandomSelected)
            {
               if (StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong)
                  StaticAccessor.AudioSelection.IsPlayingOriginal = false;
               else
                  StaticAccessor.AudioSelection.IsPlayingOriginal = true;
            }
            else
            {
               if (StaticAccessor.Configuration.PlayMode == PlayMode.Karaoke)
                  StaticAccessor.AudioSelection.IsPlayingOriginal = false;
               else
                  StaticAccessor.AudioSelection.IsPlayingOriginal = true;
            }

            if (currentItem.MyPerformance != null)
            {
               StaticAccessor.AudioSelection.IsPlayingOriginal = false;
            }
         }

         try
         {
            if (currentItem != null)
            {
               //post message in mStaticAccessor.Player
               string msg = string.Empty;

               msg = GetHintString(currentItem);
               StaticAccessor.Player.ShowMessage(msg, true, false);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      public void UpdatePlayList(List<PlayItem> items, int current)
      {
         bool listChanged = false;
         if (items.Count != PlayList.Count)
            listChanged = true;
         else
         {
            for (int i = 0; i < items.Count; i++)
            {
               if (items[i].ID != PlayList[i].ID ||
                  PlayList[i].ReloadPending)
               {
                  listChanged = true;
                  break;
               }
            }
         }

         if (listChanged)
         {
            PlayList.Clear();
            items.ForEach(item => PlayList.Add(item));
            Current = current;
         }
         else
         {
            if (Current != current)
               Current = current;
         }
      }

      public void UpdateCurrentItemAudioSelection(PlayItem item)
      {
         lock (this)
         {
            if (this.CurrentItem == null ||
               item.ID != this.CurrentItem.ID)
               return;

            this.CurrentItem.VoiceRemoval = item.VoiceRemoval;
            this.CurrentItem.SelectedAudioChannel = item.SelectedAudioChannel;
            this.CurrentItem.SelectedAudioTrack = item.SelectedAudioTrack; 
         }
      }

      public bool IsIDInPlayList(Guid ID)
      {
         lock (this)
         {
            return _cacheIDs.Contains(ID);
            //foreach (PlayItem item in PlayList)
            //{
            //   if (item.KTV != null && item.MediaClip == null)
            //   {
            //      if (item.KTV.ID == ID)
            //         return true;
            //   }
            //   else if (item.MyPerformance != null)
            //   {
            //      if (item.MyPerformance.ID == ID)
            //         return true;
            //   }
            //   else if (item.MediaClip != null)
            //   {
            //      if (item.MediaClip.ID == ID)
            //         return true;
            //   }
            //}
            //return false;
         }
      }

      private List<Guid> _cacheIDs = new List<Guid>();
      public void RebuildCacheIDs()
      {
         lock (this)
         {
            _cacheIDs.Clear();

            foreach (PlayItem item in PlayList)
            {
               _cacheIDs.Add(item.MediaID);
            }

            PendingPlayItems.ForEach(item => _cacheIDs.Add(item.MediaID));
         }
      }

      public void SaveCurrentList()
      {
         string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
         if (!Directory.Exists(path))
            Directory.CreateDirectory(path);
         
         if (this.CurrentItem != null && StaticAccessor.Player != null)
         {
            this.CurrentItem.StartPosition = StaticAccessor.Player.CachedCurrentReplayPosition;
         }
         string file = System.IO.Path.Combine(path, "LastPlayList.tpl");
         
         try 
         {
            if (File.Exists(file))
               File.Delete(file);
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return;
         }

         try
         {
            this.SaveCurrentListTo(file);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
   }

   public enum PlayListChange { AddToEnd, RefreshCurrent }

   public class PlayListChangedEventArgs : EventArgs
   {
      public PlayListChange PlayListChange { get; private set; }
      public PlayItem PlayItem { get; private set; }

      public PlayListChangedEventArgs(PlayListChange playListChange, PlayItem playItem)
      {
         PlayListChange = playListChange;
         PlayItem = playItem;
      }
   }

   

}
