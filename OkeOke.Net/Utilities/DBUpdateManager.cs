using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Timers;
using System.Net;
using System.IO.Packaging;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Threading;
using OkeOke.Net.Controls;
using Ionic.Zip;
using System.ComponentModel;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using OkeOke.Net.Utilities;
using System.Reflection;

namespace OkeOke.Net
{
   public class DBUpdateManager
   {
      public static Dispatcher Dispatcher
      {
         get { return _dispatcher; }
         set
         {
            _dispatcher = value;
//#if DEBUG
//            _timer = new DispatcherTimer(TimeSpan.FromSeconds(10), DispatcherPriority.Normal, new EventHandler(_timer_Elapsed), _dispatcher);
//#else
//            _timer = new DispatcherTimer(TimeSpan.FromMinutes(5), DispatcherPriority.Normal, new EventHandler(_timer_Elapsed), _dispatcher);
//#endif
         }
      }

      public static bool IsUploadingChanges
      {
         get { return _uploaderWorker.IsBusy; }
      }

      public static bool IsDownloadingChanges
      {
         get { return _updateWorker.IsBusy; }
      }

      private static Dispatcher _dispatcher;

      //private static DispatcherTimer _timer;
      private static System.Timers.Timer _timer;

      static BackgroundWorker _uploaderWorker;
      static BackgroundWorker _updateWorker;

      //static WorkInProgressWindow _workInProgWindow = null;
      
      static DBUpdateManager()
      {
#if DEBUG
         _timer = new System.Timers.Timer(10 * 1000);
#else
         _timer = new System.Timers.Timer(6 * 60 * 1000);
#endif
         _timer.AutoReset = false;
         _timer.Elapsed+=new ElapsedEventHandler(_timer_Elapsed);

         _uploaderWorker = new BackgroundWorker();
         _uploaderWorker.DoWork += delegate(object s, DoWorkEventArgs args)
         {
            _uploadChanges();
         };

         _updateWorker = new BackgroundWorker();
         _updateWorker.DoWork += delegate(object s, DoWorkEventArgs args)
         {
            try
            {
#if !DEBUG
               Thread.Sleep(TimeSpan.FromMinutes(1));
#endif
               _downloadChanges();

               _GetNewPhotos();
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         };
      }

      private static void _GetNewPhotos()
      {
         try
         {
            WebClient webClient = new WebClient();
            int index = StaticAccessor.Configuration.LastPhotoUpdateID + 1;
            do
            {
               string updateFile = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, Path.Combine("downloads", string.Format("PhotoUpdate{0}.zip", index)));
               if (File.Exists(updateFile))
                  File.Delete(updateFile);
               if (!Directory.Exists(Path.GetDirectoryName(updateFile)))
                  Directory.CreateDirectory(Path.GetDirectoryName(updateFile));
               webClient.DownloadFile(string.Format("http://okeoke.net/MasterDBUpdates/PhotoUpdate{0}.zip", index), updateFile);

               if (!File.Exists(updateFile))
               {
                  break;
               }

               //unzip file
               using (ZipFile zip = new ZipFile(updateFile))
               {
                  zip.UseUnicodeAsNecessary = true;
                  string unzipFolder = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, Path.Combine("downloads", string.Format("PhotoUpdate{0}", index)));
                  zip.ExtractAll(unzipFolder);
                  string[] files = Directory.GetFiles(unzipFolder);
                  List<string> updatedFiles = new List<string>();
                  foreach (string file in files)
                  {
                     if (Path.GetFileName(file).StartsWith("Unknown"))
                        continue;

                     string targetFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("photos", Path.GetFileName(file)));
                     if (File.Exists(targetFile))
                     {
                        try
                        {
                           File.Delete(targetFile);
                        }
                        catch (UnauthorizedAccessException)
                        {
                           File.SetAttributes(targetFile, FileAttributes.Normal);
                           File.Delete(targetFile);
                        }
                     }
                     File.Move(file, targetFile);
                     updatedFiles.Add(targetFile);
                  }

                  //update cache
                  PhotoNamesCache.Instance.Add(updatedFiles);
                  PhotoNamesCache.Instance.Save();
               }

               StaticAccessor.Configuration.LastPhotoUpdateID = index;
               StaticAccessor.Configuration.Save();
               index++;
            } while (true);
         }
         catch (Exception ex)
         {
            if (!(ex is WebException))
               LocalLog.WriteMessage(ex);
         }
         finally
         {
            //cleanup
            try
            {
               string download = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, "downloads");
               if (Directory.GetFiles(download).Length > 0 ||
                  Directory.GetDirectories(download).Length > 0)
               {
                  Directory.Delete(download, true);
                  Directory.CreateDirectory(download);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }
      }

      public static void ChangeMade()
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
            return;         

#if DEBUG
         //disable update for testing
         //return;
#endif
         if (!StaticAccessor.InternetAccess || !StaticAccessor.Configuration.EnableShareDBUpdate)
            return;

         lock (_timer)
         {
            if (_timer.Enabled)
               _timer.Stop();

            _timer.Start();
         }
      }

      public static void DownloadChanges()
      {
         if (StaticAccessor.Configuration.IsAirRemoteClient)
            return;

         if (!StaticAccessor.Configuration.EnableShareDBUpdate)
            return;

         if (AdminSetting.Instance.IsCommercialMode)
            return;

#if DEBUG
         //disable update for testing
         //return;
#endif
         if (!_updateWorker.IsBusy)
            _updateWorker.RunWorkerAsync();
      }

      static void _timer_Elapsed(object sender, EventArgs e)
      {
         if (StaticAccessor.InternetAccess && StaticAccessor.Configuration.EnableShareDBUpdate)
         {
            //_uploadLock.EnterWriteLock();

            if (!_uploaderWorker.IsBusy)
            {
               _timer.Stop();
               _uploaderWorker.RunWorkerAsync();
            }

            //_uploadLock.ExitWriteLock();
         }
      }

      static void _uploadChanges()
      {
         try
         {
           List<string> filesTobeUploaded = new List<string>();
            filesTobeUploaded.AddRange(Directory.GetFiles(StaticAccessor.Configuration.DBUpdateFolderFullPath, "*.zip", SearchOption.TopDirectoryOnly));

            //try to login 
            string userName = "";
            if (StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
            {
               OkerIdentity identity = null;
               AccountServiceClient accountClient = new AccountServiceClient();
               ReasonCode code = ReasonCode.ServiceException;
               bool success = false;
               if (!OkerIdentityAccess.Identities.TryGetValue(StaticAccessor.OkeDBAccessor.CurrentOker.ID, out identity))
               {
                  if (StaticAccessor.OkeDBAccessor.CurrentOker.Token ==
                      new Guid(OkeOke.Common.MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString())))
                  {
                     //check if computer is registered for the user
                     string errorMsg = accountClient.IsComputerOkerPairExist(StaticAccessor.SystemID, StaticAccessor.OkeDBAccessor.CurrentOker.Email, true, Guid.Empty, out code, out success);

                     if (success)
                     {
                        OkerIdentityAccess.Identities.Add(StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                           new OkerIdentity()
                           {
                              Email = StaticAccessor.OkeDBAccessor.CurrentOker.Email,
                              IsRemainLogin = true,
                              Name = StaticAccessor.OkeDBAccessor.CurrentOker.Name,
                           });
                     }
                  }
               }

               success = OkerIdentityAccess.Identities.ContainsKey(StaticAccessor.OkeDBAccessor.CurrentOker.ID);
               if (success)
               {
                  userName = StaticAccessor.OkeDBAccessor.CurrentOker.Name;
               }
            }

            //get pick history
            if (!StaticAccessor.Configuration.KTVPickHistoryUploaded)
            {
               string ktvPickHistoryFile = GetKTVPickHistory();
               if (!string.IsNullOrEmpty(ktvPickHistoryFile))
                  filesTobeUploaded.Add(ktvPickHistoryFile);
            }

            //TODO: better thread handling
            Dictionary<Guid, Singer> newSingers = null;
            List<KTV> newKTVs = null;
            List<KTVType> types = null;
            string updateDBfile = null;

            OkeDBAccessor accessor = new OkeDBAccessor(StaticAccessor.OkeDBAccessor.MyDBConnectionString);
            accessor.BuildMyOkeDBSingerCache();
            
            try
            {
               accessor.GetDBUpdate(out newSingers, out newKTVs, out types);
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            } 

            try
            {
               if (!(newSingers == null && newKTVs == null && types == null))
               {
                  updateDBfile = accessor.BuildUpdateDatabase(StaticAccessor.Configuration.DBUpdateFolderFullPath,
                     newSingers, newKTVs, types);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

            if (!string.IsNullOrEmpty(updateDBfile))
            {
               Dispatcher.BeginInvoke(new Action(() =>
               {
                  try
                  {
                     StaticAccessor.OkeDBAccessor.ClearUpdates();
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                  }
               }));
               filesTobeUploaded.Add(updateDBfile);
            }

            //create photo update file
            string photoUpdates = PhotoUpdateHelper.GetUpdates();
            if (!string.IsNullOrEmpty(photoUpdates) &&
               File.Exists(photoUpdates))
               filesTobeUploaded.Add(photoUpdates);

            StreamingClient client = new StreamingClient("BasicHttpBinding_IStreaming");
            List<string> uploadedFiles = new List<string>();

            try
            {
               foreach (string f in filesTobeUploaded)
               {
                  ReasonCode code;
                  string stackTrace;
                  bool success;
                  using (FileStream stream = File.OpenRead(f))
                  {
                     string msg = client.UploadStream(StaticAccessor.SystemID, userName,
                        System.IO.Path.GetFileName(f), new Guid("{5EA8CC4C-8F01-4839-871E-C6CCCD8E600A}"),
                        stream, out code, out stackTrace, out success);
                  }

                  if (success)
                  {
                     uploadedFiles.Add(f);
                  }
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

            client.Close();
            uploadedFiles.ForEach(f => File.Delete(f));
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      public static void UploadFile(string fileName)
      {
         try
         {
            StreamingClient client = new StreamingClient("BasicHttpBinding_IStreaming");
            List<string> uploadedFiles = new List<string>();

            try
            {
               ReasonCode code;
               string stackTrace;
               bool success;
               using (FileStream stream = File.OpenRead(fileName))
               {
                  string msg = client.UploadStream(StaticAccessor.SystemID, string.Empty,
                     System.IO.Path.GetFileName(fileName), new Guid("{5EA8CC4C-8F01-4839-871E-C6CCCD8E600A}"),
                     stream, out code, out stackTrace, out success);
               }

               if (success)
               {
                  uploadedFiles.Add(fileName);
               }
            }
            catch (Exception ex)
            {
               if (!(ex.StackTrace != null && ex.StackTrace.Contains("System.ServiceModel.Channels.HttpOutput.WebRequestHttpOutput.GetOutputStream")))
                  LocalLog.WriteMessage(ex);
            }

            client.Close();
            uploadedFiles.ForEach(f => File.Delete(f));
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static void _downloadChanges()
      {
         try
         {
            Debug.WriteLine("enter _downloadChanges");

            //_downloadLock.EnterWriteLock();

            Dictionary<KTV, ModifiedKTV> modifiedKTVs = new Dictionary<KTV, ModifiedKTV>();
            Dictionary<Singer, ModifiedSinger> modifiedSingers = new Dictionary<Singer, ModifiedSinger>();

            int newUpdatedID = StaticAccessor.Configuration.LastMasterDBUpdateID;

            try
            {
               if (!StaticAccessor.InternetAccess)
                  return;

               //union of all updates
               Dictionary<Guid, Singer> updatedSingers = new Dictionary<Guid, Singer>();
               Dictionary<Guid, List<KTV>> updatedKTVs = new Dictionary<Guid, List<KTV>>();
               Dictionary<Guid, KTVType> updatedKTVTypes = new Dictionary<Guid, KTVType>();

               AccountServiceClient _client = new AccountServiceClient();
               WebClient webClient = new WebClient();

               try 
               {
                  string culture = System.Globalization.CultureInfo.CurrentCulture.EnglishName;
                  string country;
                  try
                  {
                     country = culture.Substring(culture.IndexOf('(') + 1, culture.LastIndexOf(')') - culture.IndexOf('(') - 1);
                  }
                  catch 
                  {
                     country = culture;
                  }

                  string version = Assembly.GetEntryAssembly().GetName().Version.ToString();

                  _client.UpdateComputerInfo(
                     StaticAccessor.SystemID, 
                     StaticAccessor.Configuration.CultureInfo,
                     string.Format("({0}) {1}", TimeZone.CurrentTimeZone.GetUtcOffset(DateTime.Now).TotalHours, TimeZone.CurrentTimeZone.StandardName),
                     country,
                     version,
                     Environment.OSVersion.VersionString);
               }
               catch(Exception ex)
               {
#if DEBUG
                  MessageBox.Show(ex.Message);
#endif
               }

               while (true)
               {
                  string fileName = _client.GetNextMasterDBUpdate(newUpdatedID);
                  
                  if (string.IsNullOrEmpty(fileName))
                     break;

                  Debug.WriteLine(fileName);

                  if (fileName.StartsWith("Error:"))
                  {
                     throw new Exception("Failed to GetNextMasterDBUpdate. " + fileName);
                  }

                  if (fileName.IndexOf("-") < 0)
                     throw new Exception(string.Format("DownloadChanges: File name {0} is unexpected!", fileName));

                  string savedZipFile = null;
                  string savedDBFile = null;

                  try
                  {
                     string idString = fileName.Substring(0, fileName.IndexOf("-"));
                     fileName = fileName.Substring(fileName.IndexOf("-") + 1);

                     savedZipFile = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath,
                        Path.Combine("downloads", Path.GetFileNameWithoutExtension(fileName) + ".zip"));

                     webClient.DownloadFile(string.Format("http://okeoke.net/MasterDBUpdates/{0}.zip", fileName), savedZipFile);

                     if (File.Exists(savedZipFile))
                     {
                        //verify md5
                        if (MediaFileIdentifier.GetMd5Sum(savedZipFile, true) != Path.GetFileNameWithoutExtension(fileName))
                        {
                           LocalLog.WriteMessage(string.Format("MD5 of update {0}-{1} mismatch, update failed", idString, Path.GetFileNameWithoutExtension(fileName)));
                           break;
                        }

                        //extract
                        string dbName;
                        UnzipPackage(savedZipFile, Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, "downloads"), out dbName);
                        savedDBFile = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath,
                           Path.Combine("downloads", dbName));

                        try
                        {
                           OkeDBHelper.AddNewColumnFPS(savedDBFile);
                        }
                        catch { }

                        try
                        {
                           OkeDBHelper.AddNewColumnMediaClipAudioTracks(savedDBFile);
                        }
                        catch { }

                        try
                        {
                           OkeDBHelper.AddNewColumnMyPerformanceVideoPath(savedDBFile);
                        }
                        catch { }

                        try
                        {
                           OkeDBHelper.AddNewColumnKTVAudioTracks(savedDBFile);
                        }
                        catch { }

                        using (OkeDBAccessor updateAccessor = new OkeDBAccessor(savedDBFile, null))
                        {
                           updateAccessor.GetUpdates(ref updatedKTVs, ref updatedSingers, ref updatedKTVTypes);
                        }
                        newUpdatedID = Convert.ToInt32(idString);

                        //Dispatcher.Invoke(new Action(() =>
                        //{
                        //   //read database
                        //   OkeDBAccessor updateAccessor = new OkeDBAccessor(savedDBFile, null);

                        //   StaticAccessor.OkeDBAccessor.UpdateMasterDatabase(updateAccessor.Database, ref modifiedKTVs, ref modifiedSingers,
                        //      StaticAccessor.Configuration.IgnoreDBUpdateInChinese);

                        //   updateAccessor.Database.Connection.Close();
                        //   updateAccessor.Database.Dispose();

                        //   newUpdatedID = Convert.ToInt32(idString);
                        //}));
                     }
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                     break;
                  }
                  finally
                  {
                     try
                     {
                        if (!string.IsNullOrEmpty(savedZipFile))
                        {
                           File.Delete(savedZipFile);
                        }
                        if (!string.IsNullOrEmpty(savedDBFile))
                        {
                           File.Delete(savedDBFile);
                        }
                     }
                     catch (Exception ex)
                     {
                        LocalLog.WriteMessage(ex);
                     }
                  }
               }

               OkeDBAccessor tempAccessor = null;

               //update master db and find updates in myokedb
               if (updatedKTVs.Count > 0 || updatedSingers.Count > 0 || updatedKTVTypes.Count > 0)
               {
                  tempAccessor = new OkeDBAccessor(System.IO.Path.Combine("data", "myokedb.sdf"), System.IO.Path.Combine("data", "masterokedb.sdf"));

                  if (StaticAccessor.OkeDBAccessor.MasterDBLock.TryEnterWriteLock(-1))
                  {
                     try
                     {
                        tempAccessor.UpdateMasterDatabase(
                           updatedKTVs,
                           updatedSingers,
                           updatedKTVTypes,
                           ref modifiedKTVs,
                           ref modifiedSingers,
                           StaticAccessor.Configuration.IgnoreDBUpdateInChinese);
                     }
                     catch (Exception ex)
                     {
                        newUpdatedID = -1;
                        LocalLog.WriteMessage(ex);
                     }


                     Execute.OnUIThread(new Action(() =>
                     {
                        //_workInProgWindow = new WorkInProgressWindow(Properties.Resources.N_WaitingForMasterDBFinishUpdating, false);
                        //_workInProgWindow.Show();

                        try
                        {
                           StaticAccessor.OkeDBAccessor.ReloadMasterDB();
                        }
                        catch (Exception ex)
                        {
                           LocalLog.WriteMessage(ex);
                        }
                        //_workInProgWindow.Close();
                     }));

                     StaticAccessor.OkeDBAccessor.MasterDBLock.ExitWriteLock();
                  }
               }

               int modifiedKTVsCount = 0;
               int modifedSingersCount = 0;

               //remove unknown singer change
               Singer unknownSinger = null;
               foreach (Singer s in modifiedSingers.Keys)
               {
                  if (s.ID == OkeDBHelper.UnknowSingerID)
                  {
                     unknownSinger = s;
                     break;
                  }
               }
               if (unknownSinger != null)
                  modifiedSingers.Remove(unknownSinger);

               if (modifiedKTVs.Count > 0 || modifiedSingers.Count > 0)
               {
                  tempAccessor.BuildMyOkeDBKTVTypeCache();
                  tempAccessor.BuildMasterDBKTVTypeCache();

                  Dispatcher.Invoke(new Action(() =>
                  {
                     try
                     { 
                        DBPendingUpdatesWindow window = new DBPendingUpdatesWindow(modifiedKTVs, modifiedSingers);
                        window.ShowDialog();
                     }
                     catch (Exception ex)
                     {
                        newUpdatedID = -1;
                        LocalLog.WriteMessage(ex);
                     }
                  }));

                  try 
                  {
                     tempAccessor.UpdateMyOkeDatabase(ref modifiedKTVs, ref modifiedSingers);
                     modifiedKTVsCount = (from k in modifiedKTVs where k.Value.Accepted select k).Count();
                     modifedSingersCount = (from s in modifiedSingers where s.Value.Accepted select s).Count();
                  }
                  catch (Exception ex)
                  {
                     newUpdatedID = -1;
                     LocalLog.WriteMessage(ex);
                  }

                  Dispatcher.BeginInvoke(new Action(() =>
                  {
                     StaticAccessor.OkeDBAccessor.ReloadMyDB();
                  }));
               }

               if (newUpdatedID >= 0 &&
                  StaticAccessor.Configuration.LastMasterDBUpdateID != newUpdatedID)
               {
                  StaticAccessor.Configuration.LastMasterDBUpdateID = newUpdatedID;
                  StaticAccessor.Configuration.Save();

                  if (modifiedKTVsCount > 0 || modifedSingersCount > 0)
                  {
                     Dispatcher.Invoke(new Action(() =>
                    {
                       MessageBox.Show(string.Format(Properties.Resources.P_DBUpdateResultDetails, modifiedKTVsCount, modifedSingersCount),
                          Properties.Resources.N_DBUpdateResult, MessageBoxButton.OK, MessageBoxImage.Information);
                    }));
                  }
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
               newUpdatedID = -1;
            }
            //_downloadLock.ExitWriteLock();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         finally
         {
            //cleanup
            try
            {
               string download = Path.Combine(StaticAccessor.Configuration.DBUpdateFolderFullPath, "downloads");
               if (Directory.GetFiles(download).Length > 0 ||
                  Directory.GetDirectories(download).Length > 0)
               {
                  Directory.Delete(download, true);
                  Directory.CreateDirectory(download);
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }
      }

      static void UnzipPackage(string packageName, string unzipPath, out string dbName)
      {
         dbName = null;
         using (ZipFile zipFile = new ZipFile(packageName))
         {
            dbName = zipFile.EntryFileNames.First();
            zipFile.ExtractAll(unzipPath, ExtractExistingFileAction.OverwriteSilently);
         }
      }

      static string GetKTVPickHistory()
      {
         string file = null;
         bool noSongPicks = false;
         try
         {
            KTVPickHistory history = new KTVPickHistory();

            OkeDBAccessor access = new OkeDBAccessor(StaticAccessor.OkeDBAccessor.MyDBConnectionString);

            try 
            {
               foreach (KTV ktv in access.Database.KTV.Where(k => k.HitCount != null && k.HitCount > 0))
               {
                  history.Add(ktv, ktv.HitCount.GetValueOrDefault(0));
               }
               noSongPicks = history.Picks.Count == 0;
               if (!noSongPicks)
                  file = history.Save();
            }
            catch {  }

            access.Dispose();

         }
         catch { }

         if (!string.IsNullOrEmpty(file) || noSongPicks)
         {
            StaticAccessor.Configuration.KTVPickHistoryUploaded = true;
            StaticAccessor.Configuration.Save();
         }

         return file;
      }      
   }
}
