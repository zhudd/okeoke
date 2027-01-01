using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.IO;
using Ionic.Zip;
using OkeOke.Net.Utilities;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Threading;
using System.ServiceModel.Web;
using System.Text.RegularExpressions;

namespace OkeOke.Net
{
   [ServiceBehavior(
    ConcurrencyMode = ConcurrencyMode.Single,
    InstanceContextMode = InstanceContextMode.Single,
    ReleaseServiceInstanceOnTransactionComplete = true
   )]
   class SmartRemoteService : ISmartRemoteService, IPolicyRetriever, IEventService
   {
      #region Get service policy for sl
      Stream StringToStream(string result)
      {
         WebOperationContext.Current.OutgoingResponse.ContentType = "application/xml";
         return new MemoryStream(Encoding.UTF8.GetBytes(result));
      }
      public Stream GetSilverlightPolicy()
      {
         string result = @"<?xml version=""1.0"" encoding=""utf-8""?>
<access-policy>
    <cross-domain-access>
        <policy>
            <allow-from http-request-headers=""*"">
                <domain uri=""*""/>
            </allow-from>
            <grant-to>
                <resource path=""/"" include-subpaths=""true""/>
            </grant-to>
        </policy>
    </cross-domain-access>
</access-policy>";
         return StringToStream(result);
      }
      public Stream GetFlashPolicy()
      {
         string result = @"<?xml version=""1.0""?>
<!DOCTYPE cross-domain-policy SYSTEM ""http://www.macromedia.com/xml/dtds/cross-domain-policy.dtd"">
<cross-domain-policy>
    <allow-access-from domain=""*"" />
</cross-domain-policy>";
         return StringToStream(result);
      }
      #endregion
      
      private List<OperationContext> _subscribers = new List<OperationContext>();

      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      public bool Ping()
      {
         return true;
      }

      #region lock/unlock, post message
      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      public void Lock(string message, string code)
      {
         Execute.OnUIThread(() =>
         {
            SmartRemoteServiceHost.Code = code;
            StaticAccessor.KTVRoom.BusyModel.LockMessage = message;
            StaticAccessor.KTVRoom.BusyModel.IsBusy = true;
            StaticAccessor.KTVRoom.BusyModel.CanEnterCode = true;
            StaticAccessor.KTVRoom.BusyModel.CanCancel = true;
         });
      }

      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      public void Unlock()
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.KTVRoom.BusyModel.IsBusy = false;
         });
      }

      [OperationBehavior(
        TransactionAutoComplete = true,
        TransactionScopeRequired = true
      )]
      public void ShowMessage(string message)
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.Player.ShowMessage(message, true, false);
         });
      }

      #endregion

      #region Audio filter
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public AudioFilterSetting GetAudioFilter(out string filterName)
      {
         filterName = StaticAccessor.Configuration.SelectedAudioFilterSettingName;
         return StaticAccessor.Configuration.SelectedAudioFilterSetting;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public Dictionary<string, AudioFilterSetting> GetExistingAudioFilters()
      {         
         return StaticAccessor.Configuration.AudioFilterSettings;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ApplyAudioFilter(AudioFilterSetting audioFilterSetting, string filterName, bool save)
      {
         Execute.OnUIThreadAsync(new Action(() =>
            {
               StaticAccessor.Configuration.SelectedAudioFilterSetting = audioFilterSetting;
               StaticAccessor.Configuration.SelectedAudioFilterSettingName = filterName;
               if (save)
               {
                  StaticAccessor.Configuration.AudioFilterSettings[filterName] = audioFilterSetting;
                  StaticAccessor.Configuration.Save();
               }
              
               if (StaticAccessor.KTVRoom != null)
                  StaticAccessor.KTVRoom.AdjustAudioFilter();
            }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SaveAudioFilter(AudioFilterSetting audioFilterSetting, string filterName)
      {
         ApplyAudioFilter(audioFilterSetting, filterName, true);
      }

      #endregion

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetReplayPosition(double position)
      {
         Execute.OnUIThreadAsync(new Action(() =>
           {
              if (StaticAccessor.Player.MaxReplayPosition < position)
                 StaticAccessor.Player.CurrentReplayPosition = StaticAccessor.Player.MaxReplayPosition;
              else
                 StaticAccessor.Player.CurrentReplayPosition = position;
           }));
      }

      #region Volume
      
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume <= 100)
               StaticAccessor.Player.SetVolume(volume);
            else
               StaticAccessor.Player.SetVolume(100);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetOriginalAudioVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume > 100)
               volume = 100;

            StaticAccessor.Configuration.OriginalAudioVolume = volume;
            StaticAccessor.Player.OriginalAudioVolume = volume;
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetSoundEffectVolume(double volume)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (volume <= 100)
               StaticAccessor.Configuration.SoundEffectVolume = Convert.ToInt32(Math.Floor(volume));
            else
               StaticAccessor.Configuration.SoundEffectVolume = 100;
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ApplySoundEffect(string effectName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.PlaySoundEffect(effectName);
         }));
      }

      #endregion

      #region save/load play list
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public StreamData GetAllPlayLists()
      {
         try
         {
            MemoryStream mem = new MemoryStream();
            List<string> files = new List<string>();
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "playlist"));
            if (Directory.Exists(folder))
            {
               foreach (string file in Directory.GetFiles(folder, "*.pl", SearchOption.TopDirectoryOnly))
               {
                  files.Add(file);
               }
            }

            if (files.Count == 0)
               return new StreamData()
               {
                  FileName = "all playlist",
                  ZipLength = 0,
                  Stream = mem,
               };

            using (ZipFile zipfile = new ZipFile("out.zip"))
            {
               foreach (string file in files)
               {
                  zipfile.AddFile(file, "PlayList");
               }
               zipfile.Save(mem);
            }
            mem.Seek(0, SeekOrigin.Begin);

            byte[] buffer = new byte[mem.Length];
            mem.Read(buffer, 0, Convert.ToInt32(mem.Length));

            mem = new MemoryStream(buffer, false);
            mem.Seek(0, SeekOrigin.Begin);

            return new StreamData()
            {
               FileName = "all playlist",
               ZipLength = Convert.ToInt32(mem.Length),
               Stream = mem,
            };
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return new StreamData()
            {
               FileName = "all playlist",
               ZipLength = 0,
               Stream = new MemoryStream()
            };
         }
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void LoadSavedPlayList(string playListName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.LoadSavedPlayList(playListName);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SaveCurrentPlayList(string playListName)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.SaveCurrentPlayList(playListName);
         }));
      }
      #endregion

      #region play mode
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public PlayMode GetPlayMode()
      {
         return StaticAccessor.Configuration.PlayMode;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetPlayMode(PlayMode mode)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            if (StaticAccessor.KTVRoom != null)
               StaticAccessor.KTVRoom.ChangePlayMode(mode);
         }));
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetPlayModeLite(string mode)
      {
         try
         {
            PlayMode playMode = (PlayMode)(Enum.Parse(typeof(PlayMode), mode));
            SetPlayMode(playMode);
         }
         catch { }
      }
      #endregion

      #region play settings
      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public Configuration GetSettings()
      {
         return StaticAccessor.Configuration;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void SetSettings(Configuration setting)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            StaticAccessor.Configuration = setting;
            StaticAccessor.Configuration.Save();
            //TODO: reload settings
         }));
      }
      #endregion

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public ControlStatus GetControlStatus()
      {
         ControlStatus status = new ControlStatus();
         Execute.OnUIThread(new Action(() =>
         {

            //StaticAccessor.OkeDBAccessor.Signup4DBUpdate(systemID);
            
            status.IsPaused = StaticAccessor.Player.Status == OkeOke.ZMPlayer.PlayerStatus.Paused;
            if (StaticAccessor.KTVRoom != null)
            {
               status.IsPlayPauseEnabled = StaticAccessor.KTVRoom.btnPausePlay.IsEnabled;
               status.IsReplayEnabled = StaticAccessor.KTVRoom.btnReplay.IsEnabled;
               status.IsSkipEnabled = StaticAccessor.KTVRoom.btnSkip.IsEnabled;
               status.IsSwitchAudioEnabled = StaticAccessor.KTVRoom.btnSwitchAudio.IsEnabled;
               status.ReplayDuration = StaticAccessor.KTVRoom.playerProgressSlider.Maximum;
            }

            status.IsRecorderEnabled = StaticAccessor.IsRecorderEnabled;
            status.IsMuted = StaticAccessor.IsPlayerMuted;
            try
            {
               status.ReplayPosition = StaticAccessor.Player.CachedCurrentReplayPosition;
            }
            catch { }
            
            //status.HasDBUpdate = StaticAccessor.OkeDBAccessor.HasDBUpdate(systemID);

            status.SoundVolume = StaticAccessor.Player != null ? StaticAccessor.Player.Volume : 0;
            status.SoundEffectVolume = StaticAccessor.Configuration.SoundEffectVolume;
            status.OriginalAudioVolume = StaticAccessor.Configuration.OriginalAudioVolume;
            if (StaticAccessor.Player != null)
            {
               status.IsPlayingOriginal = StaticAccessor.Player.IsPlayingOriginal;
            }
         }));

         return status;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public DBUpdate GetDBUpdate(Guid systemID)
      {
         DBUpdate update = null;
         Execute.OnUIThread(new Action(() =>
         {
            update = StaticAccessor.OkeDBAccessor.GetDBUpdate(systemID);
            StaticAccessor.OkeDBAccessor.ClearDBUpdates(systemID);
         }));

         return update;
      }

      [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public PlayListLoadHistory GetPlayListLoadHistory()
      {
         PlayListLoadHistory history = null;
         Execute.OnUIThread(new Action(() =>
         {
            history = StaticAccessor.PlayListManager.PlayListLoadHistory;
         }));

         return history; 
      }

      #region events      
      void IEventService.SubscribeEvents()
      {
         lock (_subscribers)
         {
            _subscribers.Add(OperationContext.Current);
         }
      }

      void IEventService.UnsubscribeEvents()
      {
         lock (_subscribers)
         {
            if (_subscribers.Contains(OperationContext.Current))
               _subscribers.Remove(OperationContext.Current);
         }
      }

      private void NotifyTopologySubscribers()
      {
         lock (_subscribers)
         {
            List<OperationContext> failures = new List<OperationContext>();
            foreach (OperationContext oc in _subscribers)
            {
               try
               {
                  ISmartRemoteEvents evthandler = oc.GetCallbackChannel<ISmartRemoteEvents>();
                  evthandler.PlayListChanged();
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
                  failures.Add(oc);
               }
            }
            foreach (OperationContext oc in failures)
            {
               _subscribers.Remove(oc);
            }
         }
      }
      #endregion

      #region get search options
      /// <summary>
      /// Get all available languages
      /// </summary>
      /// <returns>Dictionary index by short name, e.g. (zh-hans, 国语)</returns>
      public Dictionary<string, string> GetAllLanguages()
      {
         return (from p in Search.Instance.KTVSearchOption.Languages
                 select p).ToDictionary(p => p.Key, p => p.Value);
      }

      /// <summary>
      /// Get all available ktv types
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      public Dictionary<Guid, string> GetAllKTVTypes()
      {
         return (from p in Search.Instance.KTVSearchOption.KTVTypes
                 select p).ToDictionary(p => p.ID, p => p.Name);
      }

      /// <summary>
      /// Get all available ktv tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      public Dictionary<Guid, string> GetAllKTVTags()
      {
         return (from p in Search.Instance.KTVSearchOption.KTVTypes
                 select p).ToDictionary(p => p.ID, p => p.Name);
      }

      /// <summary>
      /// Get all available singer tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      public Dictionary<Guid, string> GetAllSingerTags()
      {
         return (from p in Search.Instance.SingerSearchOption.Tags
                 select p).ToDictionary(p => p.ID, p => p.Name);
      }

      /// <summary>
      /// Get all available MediaClip tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      public Dictionary<Guid, string> GetAllMediaClipTags()
      {
         return (from p in Search.Instance.MediaClipSearchOption.Tags
                 select p).ToDictionary(p => p.ID, p => p.Name);
      }

      /// <summary>
      /// Get all available MyPerformance tags
      /// </summary>
      /// <returns>Dictionary index by ID</returns>
      public Dictionary<Guid, string> GetAllMyPerformanceTags()
      {
         return (from p in Search.Instance.MyPerformanceSearchOption.Tags
                 select p).ToDictionary(p => p.ID, p => p.Name);
      }
      #endregion

      #region search
      public List<KTVContract> FindKTVs(KTVSearchSetting searchSetting)
      {
         if (string.IsNullOrEmpty(searchSetting.FilterString))
            searchSetting.FilterString = "*";
         List<string> filters = SearchHelper.ParseSearchString(searchSetting.FilterString);
         List<KTVContract> results = new List<KTVContract>();
         Execute.OnUIThread(() =>
         {
            List<Tag> ktvTags = new List<Tag>();
            if (searchSetting.Tag != null)
            {
               Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == searchSetting.Tag.Value);
               ktvTags.Add(tag);
            }
            List<Tag> singerTags = new List<Tag>();
            if (searchSetting.SingerTag != null)
            {
               Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == searchSetting.Tag.Value);
               ktvTags.Add(tag);
            }

            KTVType ktvType = searchSetting.Type.HasValue ? StaticAccessor.OkeDBAccessor.Database.KTVType.FirstOrDefault(t => t.ID == searchSetting.Type.Value) : null;
            int singerType = searchSetting.SingerType ?? 0;
            try
            {
               int allResultCount;
               List<KTV> ktvs = StaticAccessor.OkeDBAccessor.FindKTVs(
                  StaticAccessor.OkeDBAccessor.Database.KTV.AsEnumerable(),
                  filters,
                  ktvTags,
                  ktvType,
                  singerTags,
                  searchSetting.SingerType.HasValue ? searchSetting.SingerType.Value : OkeDBHelper.AllSingerType.Value,
                  searchSetting.Language == null ? null : Search.Instance.KTVSearchOption.SelectedLanguage.Value.Key,
                  searchSetting.WordCount,
                  StaticAccessor.Configuration.QuickSearchOption,
                  searchSetting.Singer.HasValue ? StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == searchSetting.Singer.Value) : null,
                  true,
                  searchSetting.ResultStartIndex + searchSetting.MaxResultCount,
                  searchSetting.FilterString,
                  out allResultCount);

               if (ktvs.Count >= searchSetting.ResultStartIndex + 1)
               {
                  int maxIndex = searchSetting.ResultStartIndex + searchSetting.MaxResultCount;
                  int maxCount = ktvs.Count <= maxIndex + 1 ?
                     ktvs.Count : maxIndex + 1;
                  for (int i = searchSetting.ResultStartIndex; i < maxCount; i++)
                  {
                     KTVContract contract = new KTVContract(ktvs[i]);
                     results.Add(contract);
                  }
               }
            }
            catch (Exception ex)
            {
               if (ex.Message == "index mismatch!" ||
                  ex.Message.Contains("Index is corrupted"))
               {                   
                  LuceneSearchHelper.RebuildIndex();
                  return;
               }
               else
               {
                  ExceptionHandler.HandleException(ex);
                  return;
               }
            }
         });
         return results;
      }

      public List<SingerContract> FindSingers(SingerSearchSetting searchSetting)
      {
         List<string> filters = SearchHelper.ParseSearchString(searchSetting.FilterString);
         List<SingerContract> results = new List<SingerContract>();
         Execute.OnUIThread(() =>
         {
            List<Tag> singerTags = new List<Tag>();
            if (searchSetting.Tag != null)
            {
               Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == searchSetting.Tag.Value);
               singerTags.Add(tag);
            }
            int singerType = searchSetting.Type ?? 0;
            List<Singer> singers = StaticAccessor.OkeDBAccessor.FindSingers(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable(),
               filters,
               singerTags,
               singerType,
               QuickSearchOption.MatchFromStart,
               searchSetting.ResultStartIndex + searchSetting.MaxResultCount);

            if (singers.Count >= searchSetting.ResultStartIndex + 1)
            {
               for (int i = searchSetting.ResultStartIndex; i < singers.Count; i++)
               {
                  SingerContract contract = new SingerContract(singers[i]);
                  results.Add(contract);
               }
            }
         });
         return results;
      }

      public List<MediaClipContract> FindMediaClips(MediaClipSearchSetting searchSetting)
      {
         List<string> filters = SearchHelper.ParseSearchString(searchSetting.FilterString);
         List<MediaClipContract> results = new List<MediaClipContract>();
         Execute.OnUIThread(() =>
         {
            List<Tag> tags = new List<Tag>();
            if (searchSetting.Tag != null)
            {
               Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == searchSetting.Tag.Value);
               tags.Add(tag);
            }
            List<MediaClip> mediaClips = StaticAccessor.OkeDBAccessor.FindMediaClips(StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable(),
               filters,
               tags,
               QuickSearchOption.MatchFromStart,
               searchSetting.ResultStartIndex + searchSetting.MaxResultCount);

            List<MediaClip> mediaClips2 = StaticAccessor.OkeDBAccessor.FindMediaClips(StaticAccessor.OkeDBAccessor.Database.MediaClip.AsEnumerable(),
               filters,
               tags,
               QuickSearchOption.MatchAnySubstring,
               searchSetting.ResultStartIndex + searchSetting.MaxResultCount);

            mediaClips = mediaClips.Union(mediaClips2).ToList();

            if (mediaClips.Count >= searchSetting.ResultStartIndex + 1)
            {
               for (int i = searchSetting.ResultStartIndex; i < mediaClips.Count; i++)
               {
                  MediaClipContract contract = new MediaClipContract(mediaClips[i]);
                  results.Add(contract);
               }
            }
         });
         return results;
      }

      public List<MyPerformanceContract> FindMyPerformances(MyPerformanceSearchSetting searchSetting)
      {
         List<string> filters = SearchHelper.ParseSearchString(searchSetting.FilterString);
         List<MyPerformanceContract> results = new List<MyPerformanceContract>();
         Execute.OnUIThread(() =>
         {
            List<Tag> singerTags = new List<Tag>();
            if (searchSetting.Tag != null)
            {
               Tag tag = StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t => t.ID == searchSetting.Tag.Value);
               singerTags.Add(tag);
            }
            List<MyPerformance> myPerformances = StaticAccessor.OkeDBAccessor.FindMyPerformances(StaticAccessor.OkeDBAccessor.Database.MyPerformance.AsEnumerable(),
               filters,
               singerTags,
               QuickSearchOption.MatchFromStart,
               searchSetting.ResultStartIndex + searchSetting.MaxResultCount);

            if (myPerformances.Count >= searchSetting.ResultStartIndex + 1)
            {
               for (int i = searchSetting.ResultStartIndex; i < myPerformances.Count; i++)
               {
                  MyPerformanceContract contract = new MyPerformanceContract(myPerformances[i]);

                  try
                  {
                     List<KTV> ktvs = StaticAccessor.OkeDBAccessor.FindKTVByID(StaticAccessor.OkeDBAccessor.Database, contract.KTVID);
                     if (ktvs != null && ktvs.Count > 0)
                     {
                        contract.KTVName = ktvs[0].SongName;
                        if (ktvs[0].SingerID != null && ktvs[0].Singer != null)
                           contract.OriginalSingerName = ktvs[0].Singer.Name;
                     }
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                  }

                  results.Add(contract);
               }
            }
         });
         return results;
      }

      public List<KTVContractLite> FindKTVsLite(string filterString)
      {
         KTVSearchSetting setting = new KTVSearchSetting(new KTVSearchOption());
         
         Dictionary<string, string> table;
         SearchSettingBase baseSetting = ParseSearchSetting(filterString, out table);
         setting.FilterString = baseSetting.FilterString;
         setting.ResultStartIndex = baseSetting.ResultStartIndex;
         setting.MaxResultCount = baseSetting.MaxResultCount;

         List<KTVContract> ktvs = FindKTVs(setting);
         //string[] results = (from k in ktvs
         //                    select string.Format("{0}::{1}::{2}", k.SID, k.SongName, k.SingerName)).ToArray();

         List<KTVContractLite> ktvLites = new List<KTVContractLite>();
         foreach (KTVContract ktv in ktvs)
         {
            ktvLites.Add(new KTVContractLite(ktv));
         }

         return ktvLites;
      }

      public List<SingerContractLite> FindSingersLite(string filterString)
      {
         SingerSearchSetting setting = new SingerSearchSetting(new SingerSearchOption());

         Dictionary<string, string> table;
         SearchSettingBase baseSetting = ParseSearchSetting(filterString, out table);
         setting.FilterString = baseSetting.FilterString;
         setting.ResultStartIndex = baseSetting.ResultStartIndex;
         setting.MaxResultCount = baseSetting.MaxResultCount;

         List<SingerContract> singers = FindSingers(setting);
         string[] results = (from s in singers
                             select string.Format("{0}::{1}", s.ID, s.Name)).ToArray();

         List<SingerContractLite> singerLites = new List<SingerContractLite>();
         foreach (SingerContract singer in singers)
         {
            singerLites.Add(new SingerContractLite(singer));
         }

         return singerLites;
      }

      public List<MediaClipContractLite> FindMediaClipsLite(string filterString)
      {
         MediaClipSearchSetting setting = new MediaClipSearchSetting(new MediaClipSearchOption());

         Dictionary<string, string> table;
         SearchSettingBase baseSetting = ParseSearchSetting(filterString, out table);
         setting.FilterString = baseSetting.FilterString;
         setting.ResultStartIndex = baseSetting.ResultStartIndex;
         setting.MaxResultCount = baseSetting.MaxResultCount;

         List<MediaClipContract> mediaClips = FindMediaClips(setting);
         string[] results = (from s in mediaClips
                             select string.Format("{0}::{1}", s.ID, s.Name)).ToArray();

         List<MediaClipContractLite> mediaClipLites = new List<MediaClipContractLite>();
         foreach (MediaClipContract m in mediaClips)
         {
            mediaClipLites.Add(new MediaClipContractLite(m));
         }

         return mediaClipLites;
      }

      public List<MyPerformanceContractLite> FindMyPerformancesLite(string filterString)
      {
         MyPerformanceSearchSetting setting = new MyPerformanceSearchSetting(new MyPerformanceSearchOption());

         Dictionary<string, string> table;
         SearchSettingBase baseSetting = ParseSearchSetting(filterString, out table);
         setting.FilterString = baseSetting.FilterString;
         setting.ResultStartIndex = baseSetting.ResultStartIndex;
         setting.MaxResultCount = baseSetting.MaxResultCount;

         List<MyPerformanceContract> myPerfs = FindMyPerformances(setting);
         string[] results = (from s in myPerfs
                             select string.Format("{0}::{1}", s.ID, s.KTVName)).ToArray();

         List<MyPerformanceContractLite> myPerfLites = new List<MyPerformanceContractLite>();
         foreach (MyPerformanceContract p in myPerfs)
         {
            myPerfLites.Add(new MyPerformanceContractLite(p));
         }

         return myPerfLites;
      }

      private SearchSettingBase ParseSearchSetting(string filterString, out Dictionary<string, string> namedTable)
      {
         SearchSettingBase setting = new SearchSettingBase();

         //sample: filter=singerA&ResultStartIndex=10&MaxResultCount=20
         namedTable = (from s in filterString.Split('&').AsEnumerable()
                                                  let idx = s.IndexOf('=')
                                                  where idx > 0 && idx < s.Length - 1
                                                  select s).ToDictionary(s => s.Substring(0, s.IndexOf('=')).ToLowerInvariant(), s => s.Substring(s.IndexOf('=') + 1));
         setting.FilterString = namedTable.ContainsKey("filter") ? System.Uri.UnescapeDataString(namedTable["filter"]).Replace('+', ' ') : "";
         setting.ResultStartIndex = namedTable.ContainsKey("resultstartindex") ? Convert.ToInt32(namedTable["resultstartindex"]) : 0;
         setting.MaxResultCount = namedTable.ContainsKey("maxresultcount") ? Convert.ToInt32(namedTable["maxresultcount"]) : 20;
         
         return setting;
      }
      #endregion

      #region Play list related
      /// <summary>
      /// Get play list
      /// </summary>
      /// <param name="current"></param>
      /// <returns></returns>
      [OperationBehavior(
     TransactionAutoComplete = true,
     TransactionScopeRequired = true
   )]
      public List<PlayItemContract> GetPlayList(out int current)
      {
         List<PlayItemContract> items = new List<PlayItemContract>();
         int c = 0;
         Execute.OnUIThread(() =>
         {
            c = StaticAccessor.PlayListManager.Current;
            foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
            {
               items.Add(new PlayItemContract(
                  item.Oker == null ? null : new OkerContract(item.Oker),
                  item.KTV == null ? null : new KTVContract(item.KTV),
                  item.MyPerformance == null ? null : new MyPerformanceContract(item.MyPerformance),
                  item.MediaClip == null ? null : new MediaClipContract(item.MediaClip)));
            }
         });
         current = c;
         return items;
      }

      /// <summary>
      /// Get play list
      /// </summary>
      /// <param name="current"></param>
      /// <returns></returns>
      [OperationBehavior(
     TransactionAutoComplete = true,
     TransactionScopeRequired = true
   )]
      public List<PlayItemContractLite> GetPlayListLite()
      {
         List<PlayItemContractLite> items = new List<PlayItemContractLite>();
         int c = 0;
         Execute.OnUIThread(() =>
         {
            c = StaticAccessor.PlayListManager.Current;
            foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
            {
               PlayItemContractLite itemLite = new PlayItemContractLite( new PlayItemContract(
                  item.Oker == null ? null : new OkerContract(item.Oker),
                  item.KTV == null ? null : new KTVContract(item.KTV),
                  item.MyPerformance == null ? null : new MyPerformanceContract(item.MyPerformance),
                  item.MediaClip == null ? null : new MediaClipContract(item.MediaClip)));
               itemLite.ID = item.ID;
               items.Add(itemLite);
            }
         });
         return items;
      }

      /// <summary>
      /// load items as play list
      /// </summary>
      /// <param name="items"></param>
       [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void ReloadPlayList(List<PlayItemContract> items)
      {
         throw new NotImplementedException();
      }

      /// <summary>
      /// add to playlist
      /// </summary>
      /// <param name="items"></param>
      /// <param name="errorMessage"></param>
       [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void AddToPlayList(List<PlayItemContract> items, out string errorMessage)
      {
         List<PlayItem> itemsTobeAdded = new List<PlayItem>();
         errorMessage = string.Empty;
         StringBuilder errors = new StringBuilder();
         List<PlayItemContract> itemsTobeRemoved = new List<PlayItemContract>();
         foreach (PlayItemContract item in items)
         {
            PlayItem playItem = new PlayItem(item);
            string path;
            if (!PlayListManager.ValidatePlayItem(playItem, out path))
            {
               errors.AppendLine(path);
               itemsTobeRemoved.Add(item);
            }
            itemsTobeAdded.Add(playItem);
         }
         itemsTobeRemoved.ForEach(item => items.Remove(item));
         errorMessage = errors.ToString();

         StaticAccessor.PlayListManager.Dispatcher.Invoke(new Action(() =>
         {
            StaticAccessor.PlayListManager.AddPendingPlayItems(itemsTobeAdded);
         }));
      }
      
      /// <summary>
      /// action on play list
      /// </summary>
      /// <param name="action"></param>
      /// <param name="PlayItemContract"></param>
       [OperationBehavior(
      TransactionAutoComplete = true,
      TransactionScopeRequired = true
    )]
      public void PlayListAction(ShortcutAction action, PlayItemContract playItemContract)
      {
         Execute.OnUIThreadAsync(new Action(() =>
         {
            PlayItem playItem = null;

            if (playItemContract != null)
            {
               foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
               {
                  if (item.ID == playItemContract.ID)
                  {
                     if (action == ShortcutAction.SwitchAudio)
                     {
                        item.SelectedAudioTrack = playItem.SelectedAudioTrack;
                        item.SelectedAudioChannel = playItem.SelectedAudioChannel;
                        item.VoiceRemoval = playItem.VoiceRemoval;
                     }

                     playItem = item;
                     break;
                  }
               }
            }

            if (StaticAccessor.KTVRoom != null)
            {
               switch (action)
               {
                  #region player control, replay, play/pause, mute, recorder on/off, switch audio
                  case ShortcutAction.ReplayCurrent:
                     StaticAccessor.KTVRoom.ReplayCurrent();
                     break;

                  case ShortcutAction.SwitchAudio:
                     StaticAccessor.KTVRoom.SwitchAudio(playItem);
                     break;

                  case ShortcutAction.PausePlayCurrent:
                     StaticAccessor.KTVRoom.PausePlayCurrent();
                     break;

                  case ShortcutAction.MuteOnOff:
                     StaticAccessor.KTVRoom.MuteOnOff();
                     break;

                  case ShortcutAction.EnableRecorder:
                     StaticAccessor.KTVRoom.EnableRecorder();
                     break;

                  case ShortcutAction.DisableRecorder:
                     StaticAccessor.KTVRoom.DisableRecorder();
                     break;
                  #endregion

                  #region play list control, skip, move item, lock/unlock
                  case ShortcutAction.SkipCurrent:
                     StaticAccessor.KTVRoom.SkipCurrent();
                     break;

                  case ShortcutAction.PlayItem_MoveUp:
                     StaticAccessor.KTVRoom.PlayItem_MoveUp(playItem);
                     break;

                  case ShortcutAction.PlayItem_MoveDown:
                     StaticAccessor.KTVRoom.PlayItem_MoveDown(playItem);
                     break;

                  case ShortcutAction.PlayItem_MoveToTop:
                     StaticAccessor.KTVRoom.PlayItem_MoveToTop(playItem);
                     break;

                  case ShortcutAction.PlayItem_Remove:
                     StaticAccessor.KTVRoom.PlayItem_Remove(playItem);
                     break;

                  case ShortcutAction.PlayItem_RemoveAll:
                     StaticAccessor.PlayListManager.Current = -1;
                     StaticAccessor.PlayListManager.PlayList.Clear();
                     break;

                  case ShortcutAction.LockPlayList:
                     StaticAccessor.KTVRoom.LockPlayList();
                     break;

                  case ShortcutAction.UnlockPlayList:
                     StaticAccessor.KTVRoom.UnlockPlayList();
                     break;
                  #endregion

                  default:
                     throw new NotImplementedException(string.Format("Action {0} not supported yet", action));
               }
            }
         }));
      }

      public void PlayListActionLite(string action, string playItemID)
      {
         try 
         {
            ShortcutAction shortcutAction = (ShortcutAction)Enum.Parse(typeof(ShortcutAction), action);
            PlayItemContract item = new PlayItemContract();
            try
            {
               item.ID = new Guid(playItemID);
            }
            catch 
            {
               item = null;
            }
            PlayListAction(shortcutAction, item);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      public string AddKTVToPlayListLite(string id)
      {
         int sid;
         if (int.TryParse(id, out sid))
         {
            int? idvalue = sid;
            return AddPlayItemToPlayList(idvalue, null, null);
         }
         else
            return string.Format("{0} is not a valid KTV ID.", id);
      }

      public string AddMediaClipToPlayListLite(string id)
      {
         int sid;
         if(!int.TryParse(id, out sid))
            return string.Format("{0} is not a valid MediaClip ID.", id);
         
         return AddPlayItemToPlayList(null, sid, null);
      }

      public string AddMyPerformanceToPlayListLite(string id)
      {
         Guid sid;
         try
         {
            sid = new Guid(id);
         }
         catch
         {
            return string.Format("{0} is not a valid MyPerformance ID.", id);
         }

         Guid? idvalue = sid;
         return AddPlayItemToPlayList(null, null, idvalue);
      }

      private PlayItem CreatePlayItemFromID(int? ktvID, int? mediaClipID, Guid? myPerfID)
      {

         KTV ktv = null;
         MediaClip media = null;
         MyPerformance myperf = null;

         if (ktvID.HasValue)
         {
            Execute.OnUIThread(() =>
               {
                  ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.SID == ktvID.Value);
               });
         }

         if (mediaClipID.HasValue)
         {
            Execute.OnUIThread(() =>
            {
               media = StaticAccessor.OkeDBAccessor.Database.MediaClip.FirstOrDefault(m => m.SID == mediaClipID.Value);
            });
         }

         if (myPerfID.HasValue)
         {
            Execute.OnUIThread(() =>
            {
               myperf = StaticAccessor.OkeDBAccessor.Database.MyPerformance.FirstOrDefault(m => m.ID == myPerfID.Value);
            });
         }

         PlayItem playItem = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv, myperf, media);

         return playItem;
      }

      /// <summary>
      /// 
      /// </summary>
      /// <param name="ktvID"></param>
      /// <param name="mediaClipID"></param>
      /// <param name="myPerfID"></param>
      /// <returns>error message</returns>
      private string AddPlayItemToPlayList(int? ktvID, int? mediaClipID, Guid? myPerfID)
      {
         List<PlayItem> itemsTobeAdded = new List<PlayItem>();
         PlayItem item;
         try
         {
            item = CreatePlayItemFromID(ktvID, mediaClipID, myPerfID);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return ex.Message;
         }
         string error;
         if (!PlayListManager.ValidatePlayItem(item, out error))
         {
            return error;
         }

         itemsTobeAdded.Add(item);
         StaticAccessor.PlayListManager.Dispatcher.Invoke(new Action(() =>
         {
            StaticAccessor.PlayListManager.AddPendingPlayItems(itemsTobeAdded);
         }));

         return null;
      }
      #endregion

      public void ChangeRandomPlayEnabled(bool isEnabled)
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.Configuration.RandomPlayEnabled = isEnabled;
            if (isEnabled)
            {
               if (!StaticAccessor.Configuration.IsAirRemoteClient &&
                  StaticAccessor.PlayListManager.PlayList.Count == 0)
               {
                  StaticAccessor.KTVRoom._mPlayer_OnPlayerStopped(null, null);
               }
            }
         });
      }

      public void ChangePlayAccAudio4RandomAddedSong(bool defaultToAcc)
      {
         Execute.OnUIThread(() =>
         {
            StaticAccessor.Configuration.PlayAccAudio4RandomAddedSong = defaultToAcc;
         });
      }
    
   }
}

