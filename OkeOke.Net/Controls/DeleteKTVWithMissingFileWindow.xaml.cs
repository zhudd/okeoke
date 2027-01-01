using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.ComponentModel;
using OkeOke.Common.Data;
using System.IO;
using System.Diagnostics;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DeleteKTVWithMissingFileWindow.xaml
   /// </summary>
   public partial class DeleteKTVWithMissingFileWindow : Window
   {
      BackgroundWorker _worker;
      
      public List<KTV> KTVTobeRemoved = new List<KTV>();
      public List<MediaClip> MediaClipTobeRemoved = new List<MediaClip>();

      public DeleteKTVWithMissingFileWindow()
      {
         InitializeComponent();

         if (StaticAccessor.KTVRoom != null && StaticAccessor.KTVRoom.IsLoaded)
            this.Owner = StaticAccessor.KTVRoom;

         _worker = new BackgroundWorker();
         _worker.WorkerSupportsCancellation = true;
         _worker.DoWork += new DoWorkEventHandler(_worker_DoWork);
         _worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_worker_RunWorkerCompleted);
         _worker.WorkerReportsProgress = true;
         _worker.ProgressChanged += new ProgressChangedEventHandler(_worker_ProgressChanged);

         this.Loaded += new RoutedEventHandler(DeleteKTVWithMissingFileWindow_Loaded);
      }

      void DeleteKTVWithMissingFileWindow_Loaded(object sender, RoutedEventArgs e)
      {
         _worker.RunWorkerAsync();
      }

      void _worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
      {
         progress.Value += 100;
      }

      void _worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         LocalLog.Trace("_worker_RunWorkerCompleted enter");

         if (!e.Cancelled)
         {
            if (MediaClipTobeRemoved.Count > 0)
            {
               MediaClipTobeRemoved.ForEach(m => StaticAccessor.OkeDBAccessor.DeleteMediaClip(m, true));
               StaticAccessor.SubmitMyDBChanges();

               StaticAccessor.OkeDBAccessor.TriggerMediaClipAddedRemovedEvent();
            }

            if (KTVTobeRemoved.Count > 0)
            {
               LocalLog.Trace(string.Format("{0} ktv to be removed", KTVTobeRemoved.Count));
               StaticAccessor.OkeDBAccessor.DeleteSelectedKTVs(KTVTobeRemoved);
               LocalLog.Trace(string.Format("{0} ktv are removed", KTVTobeRemoved.Count));
            }

            if (this.IsVisible)
            {
               try { this.DialogResult = true; } catch (InvalidOperationException) { }
            }
         }
         else
         {
            if (this.IsVisible)
            {
               try { this.DialogResult = false; } catch (InvalidOperationException) { }
            }
         }
         this.Close();

      }

      void _worker_DoWork(object sender, DoWorkEventArgs e)
      {
         LocalLog.Trace("_worker_DoWork enter");

         Dictionary<KTV, string> ktvPaths = new Dictionary<KTV, string>();
         Dictionary<MediaClip, string> mediaClipPaths = new Dictionary<MediaClip, string>();

         List<string> allKTVPath = new List<string>();
         List<string> allMediaClipPath = new List<string>();

         #region delete ktv
         Execute.OnUIThread(() =>
            {
               ktvPaths = (from k in StaticAccessor.OkeDBAccessor.Database.KTV
                          where k.ID != null && k.Path != null && k.Path != string.Empty
                          select k).ToDictionary(k=>k, k=>k.Path);
               mediaClipPaths = (from m in StaticAccessor.OkeDBAccessor.Database.MediaClip
                           where m.Path != null && m.Path != string.Empty
                                 select m).ToDictionary(k => k, k => k.Path);

               allKTVPath = ktvPaths.Values.ToList();
               allMediaClipPath = mediaClipPaths.Values.ToList();

               //MediaClip m1 = StaticAccessor.OkeDBAccessor.Database.MediaClip.First(m => m.SID == 2);
               //StaticAccessor.OkeDBAccessor.DeleteMediaClip(m1);

               progress.Maximum = ktvPaths.Count + mediaClipPaths.Count;
            });

         LocalLog.Trace(string.Format("{0} ktv files, {1} media clips", ktvPaths.Count, mediaClipPaths.Count));

         int counter = 0;

         Dictionary<string, string> fileCache = new Dictionary<string, string>();
         if (allKTVPath.Count > 1000)
         {
            string separatorCharString = System.IO.Path.DirectorySeparatorChar.ToString();
            var allPathGroupByDisk = from path in allKTVPath
                                     where path != null && path.Length > 1
                                     let upperCasePath = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)).ToUpperInvariant() + separatorCharString
                                     group upperCasePath by upperCasePath[0] into g
                                     select new { Disk = g.Key, Paths = g };

            foreach (var group in allPathGroupByDisk)
            {
               if (group.Paths.Count() < 20)
                  continue;

               //find common prefix               
               string commonPrefix = group.Paths.First();
               foreach (string path in group.Paths)
               {
                  if (path.StartsWith(commonPrefix))
                     continue;
                  else
                  {
                     StringBuilder builder = new StringBuilder();
                     int min = Math.Min(commonPrefix.Length, path.Length);
                     for (int i = 0; i < min; i++)
                     {
                        if (commonPrefix[i] == path[i])
                           builder.Append(path[i]);
                        else
                           break;
                     }
                     commonPrefix = builder.ToString();
                     if (!commonPrefix.EndsWith(separatorCharString))
                     {
                        commonPrefix = commonPrefix.Substring(0, commonPrefix.LastIndexOf(separatorCharString) + 1);
                     }
                  }
               }
               Execute.OnUIThreadAsync(() =>
               {
                  txtMessage.Content = string.Format(Properties.Resources.P_SearchFileInFolder, commonPrefix);
               });
               try
               {
                  string[] files = System.IO.Directory.GetFiles(commonPrefix, "*.*", SearchOption.AllDirectories);
                  foreach (string file in files.AsEnumerable())
                     fileCache.Add(file.ToUpperInvariant(), null);
               }
               catch { }
            }
         }

         Execute.OnUIThreadAsync(() =>
         {
            txtMessage.Content = Properties.Resources.N_SearchForRecordWithMissingFile;
         });

         HashSet<string> missingPaths = new HashSet<string>();
         foreach (string path in allKTVPath)
         {
            if (e.Cancel)
               return;

            LocalLog.Trace(path);

            string fullPath = System.IO.Path.GetFullPath(path).ToUpperInvariant();

            LocalLog.Trace(fullPath);
            
            if (!fileCache.ContainsKey(fullPath) &&
                !File.Exists(fullPath))
            {
               if (!missingPaths.Contains(path))
               {
                  LocalLog.Trace(string.Format("{0} is missing", path));
                  missingPaths.Add(path);
               }
            }

            counter++;
            if (counter % 100 == 0)
               _worker.ReportProgress(100);
         }
         Execute.OnUIThread(() =>
         {
            foreach (var pair in ktvPaths)
            {
               if (missingPaths.Contains(pair.Value))
                  KTVTobeRemoved.Add(pair.Key);
            }
         });
         #endregion

         #region delete mediaclips

         missingPaths = new HashSet<string>();
         foreach (string path in allMediaClipPath)
         {
            if (e.Cancel)
               return;

            if (!File.Exists(path))
            {
               if (!missingPaths.Contains(path))
                  missingPaths.Add(path);
            }

            counter++;
            if (counter % 100 == 0)
               _worker.ReportProgress(100);
         }

         Execute.OnUIThread(() =>
         {
            foreach (var pair in mediaClipPaths)
            {
               if (missingPaths.Contains(pair.Value))
                  MediaClipTobeRemoved.Add(pair.Key);
            }
         });

         #endregion

         LocalLog.Trace("_worker_DoWork exit");
      }
      
      private void ButtonCancel_Click(object sender, RoutedEventArgs e)
      {
         _worker.CancelAsync();

         int counter = 0;
         while (counter < 30 &&
            _worker.IsBusy)
         {
            System.Threading.Thread.Sleep(100);
            counter++;
         }
         this.Close();
      }
   }
}
