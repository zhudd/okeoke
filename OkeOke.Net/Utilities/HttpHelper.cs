using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HttpServer;
using System.IO;
using OkeOke.Common.Data;
using OkeOke.Common;
using System.Text.RegularExpressions;
using OkeOke.Net.Controls;
using System.Windows.Threading;
using System.Threading;
using System.ComponentModel;
using System.Net.Sockets;
using System.Net;
using System.Windows;
using OkeOke.Net.Utilities;
using System.Reflection;

namespace OkeOke.Net
{
   public class HttpHelper
   {
      const int KTVPageWithoutListHeight = 94;
      const int MediaClipPageWithoutListHeight = 94;
      const int MyPerformPageWithoutListHeight = 94;
      const int PlayListPageWithoutListHeight = 76;

      public static event PlayItemsAddedEventHandler PlayItemsAdded;

      private static HttpServer.HttpListener _listener;

      public static Dispatcher Dispatcher { get; set; }

      public static bool IsServerRunning { get { return _listener != null; } }

      public static string KTVHtml { 
         get 
         {
            if (string.IsNullOrEmpty(_KTVHtml))
            {
               string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Utilities\Webpages\ktv.htm");
               if (File.Exists(file))
               {
                  using (StreamReader reader = new StreamReader(file))
                  {
                     _KTVHtml = reader.ReadToEnd();
                  }
               }
               else
               {
                  using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.KTV.htm"))
                  {
                     using (StreamReader reader = new StreamReader(res))
                     {
                        _KTVHtml = reader.ReadToEnd();
                     }
                  }
               }
            }
            return _KTVHtml;
         } 
      }private static string _KTVHtml = null;

      public static string PlayListHtml
      {
         get
         {
            if (string.IsNullOrEmpty(_PlayListHtml))
            {
               string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Utilities\Webpages\PlayList.htm");
               if (File.Exists(file))
               {
                  using (StreamReader reader = new StreamReader(file))
                  {
                     _PlayListHtml = reader.ReadToEnd();
                  }
               }
               else
               {
                  using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.PlayList.htm"))
                  {
                     using (StreamReader reader = new StreamReader(res))
                     {
                        _PlayListHtml = reader.ReadToEnd();
                     }
                  }
               }
            }
            return _PlayListHtml;
         }
      }private static string _PlayListHtml = null;

      public static string MediaClipHtml
      {
         get
         {
            if (string.IsNullOrEmpty(_MediaClipHtml))
            {
               string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Utilities\Webpages\MediaClip.htm");
               if (File.Exists(file))
               {
                  using (StreamReader reader = new StreamReader(file))
                  {
                     _MediaClipHtml = reader.ReadToEnd();
                  }
               }
               else
               {
                  using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.MediaClip.htm"))
                  {
                     using (StreamReader reader = new StreamReader(res))
                     {
                        _MediaClipHtml = reader.ReadToEnd();
                     }
                  }
               }
            }
            return _MediaClipHtml;
         }
      }private static string _MediaClipHtml = null;

      public static string MyPerformanceHtml
      {
         get
         {
            if (string.IsNullOrEmpty(_MyPerformanceHtml))
            {
               string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Utilities\Webpages\MyPerformance.htm");
               if (File.Exists(file))
               {
                  using (StreamReader reader = new StreamReader(file))
                  {
                     _MyPerformanceHtml = reader.ReadToEnd();
                  }
               }
               else
               {
                  using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.MyPerformance.htm"))
                  {
                     using (StreamReader reader = new StreamReader(res))
                     {
                        _MyPerformanceHtml = reader.ReadToEnd();
                     }
                  }
               }
            }
            return _MyPerformanceHtml;
         }
      }private static string _MyPerformanceHtml = null;

      public static string SilverLightHtml
      {
         get
         {
            if (string.IsNullOrEmpty(_SilverLightHtml))
            {
               using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.light.htm"))
               {
                  using (StreamReader reader = new StreamReader(res))
                  {
                     _SilverLightHtml = reader.ReadToEnd();
                  }
               }
            }
            return _SilverLightHtml;
         }
      }private static string _SilverLightHtml = null;

      public static string SilverLightjs
      {
         get
         {
            if (string.IsNullOrEmpty(_SilverLightjs))
            {
               using (Stream res = Assembly.GetEntryAssembly().GetManifestResourceStream("OkeOke.Net.Utilities.Webpages.SilverLight.js"))
               {
                  using (StreamReader reader = new StreamReader(res))
                  {
                     _SilverLightjs = reader.ReadToEnd();
                  }
               }
            }
            return _SilverLightjs;
         }
      }private static string _SilverLightjs = null;

      public static void CreateLitsener(int port)
      {
         Thread t = new Thread(() =>
         {
            try
            {
               StopLitsener();

               _listener = HttpServer.HttpListener.Create(System.Net.IPAddress.Any, port);
               _listener.RequestReceived += OnRequest;
               _listener.Start(5);
            }
            catch (Exception ex)
            {
               //try
               //{
               //   Socket _socListener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
               //   IPEndPoint ipLocal = new IPEndPoint(IPAddress.Any, port);
               //   _socListener.Disconnect(true);
               //   _listener.Start(5);
               //}
               //catch { }

               LocalLog.WriteMessage(ex);

               Execute.OnUIThread(() =>
               {
                  MessageBox.Show(string.Format(Properties.Resources.P_PortIsTakenDetail, port),
                     Properties.Resources.N_PortIsTaken, MessageBoxButton.OK, MessageBoxImage.Exclamation);
               });
            }
         });
         t.Start();
      }

      public static void StopLitsener()
      {
         try
         {
            if (_listener != null)
            {
               BackgroundWorker worker = new BackgroundWorker();
               worker.DoWork += delegate(object s, DoWorkEventArgs args)
               {
                  try
                  {
                     _listener.Stop();
                  }
                  catch { }
               };
               worker.RunWorkerAsync();
               int counter = 0;
               while (worker.IsBusy && counter < 10)
               {
                  Thread.Sleep(100);
                  counter++;
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private static void OnRequest(object sender, RequestEventArgs e)
      {
         try
         {
            if (e.Request.UriParts.Length == 1 && e.Request.UriParts[0].EndsWith(".ico"))
               return;

            IHttpClientContext context = (IHttpClientContext)sender;
            IHttpRequest request = e.Request;

            try
            {
               StreamReader reader = new StreamReader(e.Request.Body);
               string args = Uri.UnescapeDataString(reader.ReadToEnd());

#if DEBUG
               LocalLog.WriteMessage("e.Request.UriParts start");
               if (request.UriParts != null)
               {
                  foreach (string part in request.UriParts)
                     LocalLog.WriteMessage(part);
               }
               LocalLog.WriteMessage("e.Request.UriParts end");
               LocalLog.WriteMessage(args);
               LocalLog.WriteMessage("e.Request end");
#endif

               string action = null;
               if (request.UriParts.Length == 1)
               {
                  action = request.UriParts[0];
               }

               if (string.Equals(action, "null", StringComparison.InvariantCultureIgnoreCase))
               {
                  context.Respond("");
                  return;
               }

               if (string.Equals(action, "okeoke.silverlight.xap", StringComparison.InvariantCultureIgnoreCase))
               {
                  try
                  {
                     FileStream fileStream = File.OpenRead("okeoke.silverlight.xap");
                     //return html
                     byte[] streamBuffer = new byte[1024 * 1024 * 8];
                     int count = fileStream.Read(streamBuffer, 0, 1024 * 1024 * 8);

                     e.Request.HttpVersion = "HTTP/1.0";
                     HttpResponse response = new HttpResponse(context, request);
                     response.ContentLength = count;
                     response.ContentType = "application/x-silverlight";
                     response.SendHeaders();
                     response.SendBody(streamBuffer, 0, count);
                  }
                  catch (Exception ex)
                  {
                     LocalLog.WriteMessage(ex);
                     context.Respond(ex.Message);
                     return;
                  }
               }
               else if (action != null && action.EndsWith(".xap.ini", StringComparison.InvariantCultureIgnoreCase))
               {
                  byte[] buffer = new byte[1024];
                  byte[] streamBuffer = Encoding.UTF8.GetBytes("642 "); //new byte[1024 * 512];

                  int count = streamBuffer.Length;

                  for (int i = 0; i < count; i++)
                     buffer[i] = streamBuffer[i];

                  HttpResponse response = new HttpResponse(context, request);

                  response.ContentLength = count;
                  response.ContentType = "Text/HTML";
                  response.SendHeaders();

                  response.SendBody(buffer, 0, count);
               }
               else
               {
                  string respondHtml = BuildResponseHtml(action, args);
                  respondHtml = LocalizeHtml(respondHtml);

                  HttpResponse response = new HttpResponse(context, request);

                  byte[] buffer = Encoding.UTF8.GetBytes(respondHtml);
                  response.Body.Write(buffer, 0, buffer.Length);
                  response.Body.Flush();
                  response.Send();
               }
            }
            catch(Exception ex2)
            {
               context.Respond( string.Format("Error: {0}\n{1}", ex2.Message, ex2.StackTrace));
               LocalLog.WriteMessage(ex2);
               throw;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private static string BuildResponseHtml(string action, string args)
      {
         if (string.IsNullOrEmpty(action) ||
            string.Equals(action, "KTV", StringComparison.InvariantCultureIgnoreCase))
         {
            StringBuilder html = new StringBuilder(KTVHtml);
            html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - KTVPageWithoutListHeight).ToString());
            html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());
            return html.ToString();
         }
         else if (string.Equals(action, "MediaClip", StringComparison.InvariantCultureIgnoreCase))
         {
            StringBuilder html = new StringBuilder(MediaClipHtml);
            html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - MediaClipPageWithoutListHeight).ToString());
            html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());
            return html.ToString();
         }
         else if (string.Equals(action, "MyPerformance", StringComparison.InvariantCultureIgnoreCase))
         {
            StringBuilder html = new StringBuilder(MyPerformanceHtml);
            html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - MyPerformPageWithoutListHeight).ToString());
            html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());
            return html.ToString();
         }
         else if (string.Equals(action, "light", StringComparison.InvariantCultureIgnoreCase))
         {
            return SilverLightHtml;
         }
         else if (string.Equals(action, "silverlight.js", StringComparison.InvariantCultureIgnoreCase))
         {
            return SilverLightjs;
         }
         else if (string.Equals(action, "PlayList", StringComparison.InvariantCultureIgnoreCase))
         {
            return BuildPlayListPage();
         }
         else if (string.Equals(action, "searchktv", StringComparison.InvariantCultureIgnoreCase))
         {
            return SearchKTV(args);
         }
         else if (string.Equals(action, "AddSelectedKTVs", StringComparison.InvariantCultureIgnoreCase))
         {
            PlaySelectedKTVs(args);
         }
         else if (string.Equals(action, "searchMediaClip", StringComparison.InvariantCultureIgnoreCase))
         {
            return SearchMediaClip(args);
         }
         else if (string.Equals(action, "AddSelectedMediaClips", StringComparison.InvariantCultureIgnoreCase))
         {
            PlaySelectedMediaClips(args);
         }
         else if (string.Equals(action, "searchMyPerformance", StringComparison.InvariantCultureIgnoreCase))
         {
            return SearchMyPerformance(args);
         }
         else if (string.Equals(action, "AddSelectedMyPerformances", StringComparison.InvariantCultureIgnoreCase))
         {
            PlaySelectedMyPerformances(args);
         }
         else if (string.Equals(action, "replay", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
            {
               if (StaticAccessor.KTVRoom != null)
                  StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.ReplayCurrent);
            }));
         }
         else if (string.Equals(action, "skip", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
           {
              if (StaticAccessor.KTVRoom != null)
                 StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.SkipCurrent);
           }));
            return BuildPlayListPage();
         }
         else if (string.Equals(action, "pauseplay", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
           {
              if (StaticAccessor.KTVRoom != null)
                 StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.PausePlayCurrent);
           }));
         }
         else if (string.Equals(action, "SwitchAudio", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
           {
              if (StaticAccessor.KTVRoom != null)
                 StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.SwitchAudio);
           }));
         }
         else if (string.Equals(action, "MoveToTop", StringComparison.InvariantCultureIgnoreCase))
         {
            MoveSelectedToTop(args);
            return BuildPlayListPage();
         }
         else if (string.Equals(action, "MoveUp", StringComparison.InvariantCultureIgnoreCase))
         {
            MoveSelectedUp(args);
            return BuildPlayListPage();

         }
         else if (string.Equals(action, "MoveDown", StringComparison.InvariantCultureIgnoreCase))
         {
            MoveSelectedDown(args);
            return BuildPlayListPage();
         }
         else if (string.Equals(action, "deleteselected", StringComparison.InvariantCultureIgnoreCase))
         {
            DeleteSelected(args);
            return BuildPlayListPage();
         }
         else if (string.Equals(action, "increasevolume", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
           {
              if (StaticAccessor.KTVRoom != null)
                 StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.VolumeUp);
           }));
         }
         else if (string.Equals(action, "decreasevolume", StringComparison.InvariantCultureIgnoreCase))
         {
            Dispatcher.Invoke(new Action(() =>
           {
              if (StaticAccessor.KTVRoom != null)
                 StaticAccessor.KTVRoom.HandleShortcut(ShortcutAction.VolumeDown);
           }));
         }

         return string.Empty;
      }

      private static void DeleteSelected(string args)
      {
         try
         {
            string[] sections = args.Split('|');

            string[] ids = sections[0].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
            string[] indexes = sections[1].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string id in ids)
            {
               if (string.IsNullOrEmpty(id))
                  continue;

               int index = GetPlayItemIndex(id);

               if (index >= 0)
               {
                  Dispatcher.Invoke(new Action(() =>
                  {
                     StaticAccessor.PlayListManager.RemoveAt(index);
                  }));
               }
            }
         }
         catch { }
      }

      private static void MoveSelectedUp(string args)
      {
         try
         {
            string[] sections = args.Split('|');

            string[] ids = sections[0].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
            string[] indexes = sections[1].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);

            Guid id = new Guid(ids[0]);
            int index = Convert.ToInt32(indexes[0]);

            int indexInPlayList = GetPlayItemIndex(ids[0]);
            if (indexInPlayList >= 0)
            {
               Dispatcher.Invoke(new Action(() =>
               {
                  StaticAccessor.PlayListManager.MoveUp(indexInPlayList); 
               }));
            }            
         }
         catch { }
      }

      private static void MoveSelectedDown(string args)
      {
         try
         {
            string[] sections = args.Split('|');

            string[] ids = sections[0].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);
            string[] indexes = sections[1].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);

            Guid id = new Guid(ids[0]);
            int index = Convert.ToInt32(indexes[0]);

            int indexInPlayList = GetPlayItemIndex(ids[0]);
            if (indexInPlayList >= 0)
            {
               Dispatcher.Invoke(new Action(() =>
               {
                  StaticAccessor.PlayListManager.MoveDown(indexInPlayList);
               }));
            }
         }
         catch { }
      }

      private static void MoveSelectedToTop(string args)
      {
         try
         {
            string[] sections = args.Split('|');

            string[] ids = sections[0].Split(new string[] { "," }, StringSplitOptions.RemoveEmptyEntries);

            int indexInPlayList = GetPlayItemIndex(ids[0]);
            if (indexInPlayList >= 0)
            {
               Dispatcher.Invoke(new Action(() =>
               {
                  StaticAccessor.PlayListManager.MoveToTop(indexInPlayList);
               }));
            }
         }
         catch { }
      }

      private static int GetPlayItemIndex(string idString)
      {
         int index = -1;
         Guid id = new Guid(idString);

         for (int i = 0; i < StaticAccessor.PlayListManager.PlayList.Count; i++)
         {
            PlayItem item = StaticAccessor.PlayListManager.PlayList[i];
            if (item.ID == id)
            {
               index = i;
               break;
            }
            //if (item.MediaClip != null)
            //{
            //   if (id == item.MediaClip.ID)
            //   {
            //      index = i;
            //      break;
            //   }
            //}
            //else if (item.MyPerformance != null)
            //{
            //   if (id == item.MyPerformance.ID)
            //   {
            //      index = i;
            //      break;
            //   }
            //}
            //else
            //{
            //   if (id == item.KTV.ID)
            //   {
            //      index = i;
            //      break;
            //   }
            //}
         }

         return index;
      }

      private static string SearchKTV(string filterString)
      {
         string singerFilterString = "*";
         string ktvFilterString = "*";
         Match match;
         StringBuilder html = new StringBuilder(KTVHtml);

         int startIndex = 1;
         int endIndex = StaticAccessor.Configuration.ItemsPerPage;

         try
         {
            match = Regex.Match(filterString, "^(>|<)([^;]+);.*", RegexOptions.IgnoreCase);
            if (match.Success)
            {
               string range = match.Groups[2].Captures[0].Value.Trim();
               string[] sections = range.Split('-');
               startIndex = int.Parse(sections[0]);
               endIndex = int.Parse(sections[1]);
            }

            if (filterString.StartsWith(">"))
            {
               startIndex = endIndex + 1;
               endIndex = endIndex + StaticAccessor.Configuration.ItemsPerPage;
            }
            else if (filterString.StartsWith("<"))
            {
               startIndex = startIndex - StaticAccessor.Configuration.ItemsPerPage;
               endIndex = startIndex + StaticAccessor.Configuration.ItemsPerPage - 1;
            }
         }
         catch { }

         if (startIndex <= 0)
         {
            startIndex = 1;
            endIndex = StaticAccessor.Configuration.ItemsPerPage;
         }

         match = Regex.Match(filterString, "singerfilters=(.*);", RegexOptions.IgnoreCase);
         if (match.Success)
            singerFilterString = match.Groups[1].Captures[0].Value.Trim();

         match = Regex.Match(filterString, "ktvfilters=(.*)$", RegexOptions.IgnoreCase);
         if (match.Success)
            ktvFilterString = match.Groups[1].Captures[0].Value.Trim();

         List<string> ktvfilters = (from k in ktvFilterString.Split(' ') where !string.IsNullOrEmpty(k.Trim()) select k.Trim()).ToList();
         List<string> singerfilters = (from k in singerFilterString.Split(' ') where !string.IsNullOrEmpty(k.Trim()) select k.Trim()).ToList();

         int allResultCount;
         List<KTV> ktvs = StaticAccessor.OkeDBAccessor.FindKTVs(StaticAccessor.OkeDBAccessor.Database.KTV,
            ktvfilters, new List<Tag>(), null, singerfilters, new List<Tag>(), OkeDBHelper.AllSingerType.Value, StaticAccessor.Configuration.QuickSearchOption, endIndex, out allResultCount);

         if (ktvs.Count < startIndex)
         {
            ktvs.Clear();
            startIndex--;
            endIndex = startIndex;
         }
         else
         {
            if (ktvs.Count < endIndex)
               endIndex = ktvs.Count;

            ktvs = ktvs.Skip(startIndex - 1).Take(endIndex - startIndex + 1).ToList();
         }

         var grouppedKTVs = from k in ktvs
                            where k.Singer != null
                            group k by k.Singer.Name into g
                            select new { singer = g.Key, songs = g };

         StringBuilder groups = new StringBuilder();
         if (StaticAccessor.Configuration.GroupKTVBySingerInWebPage)
         {
            foreach (var g in grouppedKTVs)
            {
               groups.AppendFormat("<optgroup label=\"{0}\">", g.singer);
               foreach (KTV k in g.songs)
               {
                  groups.AppendFormat("<option value=\"{0}\">{1}</option>", k.ID, k.SongName);
               }
               groups.AppendLine("</optgroup>");
            }
         }
         else
         {
            foreach (KTV k in ktvs)
            {
               groups.AppendFormat("<option value=\"{0}\">{1} - {2}</option>",
                  k.ID, k.Singer == null ? Properties.Resources.N_Unknown : k.Singer.Name, k.SongName);
            }
         }

         html.Replace("<input id=\"txtSearchKTV\" type=\"text\" value=\"*\" ",
            string.Format("<input id=\"txtSearchKTV\" type=\"text\" value=\"{0}\" ", ktvFilterString.Replace("\"", "&#34;")));

         html.Replace("<!--[result]-->", groups.ToString());

         html.Replace("N_Range", string.Format("{0}-{1}", startIndex, endIndex));

         html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - KTVPageWithoutListHeight).ToString());
         html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());

         return html.ToString();
      }

      private static void PlaySelectedKTVs(string ktvIDs)
      {
         string[] ids = ktvIDs.Split('|');
         List<KTV> ktvs = new List<KTV>();
         foreach (string id in ids)
         {
            try
            {
               Guid ktvID = new Guid(id);
               KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID.Value == ktvID);
               if (ktv != null)
                  ktvs.Add(ktv);
            }
            catch { }
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (KTV ktv in ktvs)
         {
            PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv);
            if (StaticAccessor.Configuration.PlayMode != PlayMode.Karaoke)
            {
               if (item.SelectedAudioTrack != null)
               {
                  if (item.KTV.AidOrg != null)
                     item.SelectedAudioTrack = item.KTV.AidOrg.Value;
               }
               else if (item.SelectedAudioChannel != null)
               {
                  item.SelectedAudioChannel = item.SelectedAudioChannel == OkeOke.ZMPlayer.AudioChannel.Left ? OkeOke.ZMPlayer.AudioChannel.Right : OkeOke.ZMPlayer.AudioChannel.Left;
               }
            }
            playItems.Add(item);
         }

         PlayItemsAddedEventArgs args = new PlayItemsAddedEventArgs(playItems);

         if (PlayItemsAdded != null)
            PlayItemsAdded(args);
      }

      private static string SearchMediaClip(string fullFilterString)
      {
         string filterString = "*";

         StringBuilder html = new StringBuilder(MediaClipHtml);

         Match match = Regex.Match(fullFilterString, "^filters=(.*);", RegexOptions.IgnoreCase);
         if (match.Success)
            filterString = match.Groups[1].Captures[0].Value.Trim();

         List<string> filters = (from k in filterString.Split(' ') where !string.IsNullOrEmpty(k.Trim()) select k.Trim()).ToList();

         var mediaClips = StaticAccessor.OkeDBAccessor.FindMediaClips(StaticAccessor.OkeDBAccessor.Database.MediaClip, filters,
            new List<Tag>(), StaticAccessor.Configuration.QuickSearchOption, StaticAccessor.Configuration.ItemsPerPage);

         StringBuilder items = new StringBuilder();
         foreach (var m in mediaClips)
         {
            items.AppendFormat("<option value=\"{0}\">{1}</option>", m.ID, m.Name);
         }

         html.Replace("<input id=\"txtSearch\" type=\"text\" value=\"*\" ",
            string.Format("<input id=\"txtSearch\" type=\"text\" value=\"{0}\" ", filterString));

         html.Replace("<!--[result]-->", items.ToString());

         html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - MediaClipPageWithoutListHeight).ToString());
         html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());

         return html.ToString();
      }

      private static void PlaySelectedMediaClips(string IDs)
      {
         string[] ids = IDs.Split('|');
         List<MediaClip> clips = new List<MediaClip>();
         foreach (string id in ids)
         {
            try
            {
               Guid mediaClipID = new Guid(id);
               MediaClip m = StaticAccessor.OkeDBAccessor.Database.MediaClip.First(c => c.ID.Value == mediaClipID);
               if (m != null)
                  clips.Add(m);
            }
            catch { }
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (MediaClip m in clips)
         {
            PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, m);

            playItems.Add(item);
         }

         PlayItemsAddedEventArgs args = new PlayItemsAddedEventArgs(playItems);

         if (PlayItemsAdded != null)
            PlayItemsAdded(args);
      }

      private static string SearchMyPerformance(string fullFilterString)
      {
         string filterString = "*";

         StringBuilder html = new StringBuilder(MyPerformanceHtml);

         Match match = Regex.Match(fullFilterString, "^filters=(.*);", RegexOptions.IgnoreCase);
         if (match.Success)
            filterString = match.Groups[1].Captures[0].Value.Trim();

         List<string> filters = (from k in filterString.Split(' ') where !string.IsNullOrEmpty(k.Trim()) select k.Trim()).ToList();

         var myPerformances = StaticAccessor.OkeDBAccessor.FindMyPerformances(StaticAccessor.OkeDBAccessor.Database.MyPerformance, filters,
            new List<Tag>(), StaticAccessor.Configuration.QuickSearchOption, StaticAccessor.Configuration.ItemsPerPage);

         StringBuilder items = new StringBuilder();
         foreach (var m in myPerformances)
         {
            KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID.Value == m.KTVID);
            items.AppendFormat("<option value=\"{0}\">{1}</option>", m.ID, ktv.SongName);
         }

         html.Replace("<input id=\"txtSearch\" type=\"text\" value=\"*\" ",
            string.Format("<input id=\"txtSearch\" type=\"text\" value=\"{0}\" ", filterString));

         html.Replace("<!--[result]-->", items.ToString());

         html.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - MyPerformPageWithoutListHeight).ToString());
         html.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());

         return html.ToString();
      }

      private static void PlaySelectedMyPerformances(string IDs)
      {
         string[] ids = IDs.Split('|');
         List<MyPerformance> clips = new List<MyPerformance>();
         foreach (string id in ids)
         {
            try
            {
               Guid MyPerformanceID = new Guid(id);
               MyPerformance m = StaticAccessor.OkeDBAccessor.Database.MyPerformance.First(c => c.ID == MyPerformanceID);
               if (m != null)
                  clips.Add(m);
            }
            catch { }
         }

         List<PlayItem> playItems = new List<PlayItem>();
         foreach (MyPerformance m in clips)
         {
            KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID.Value == m.KTVID);
            PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv, m);

            playItems.Add(item);
         }

         PlayItemsAddedEventArgs args = new PlayItemsAddedEventArgs(playItems);

         if (PlayItemsAdded != null)
            PlayItemsAdded(args);
      }

      private static string LocalizeHtml(string html)
      {
         StringBuilder result = new StringBuilder(html);

         result.Replace("N_KTV", Properties.Resources.N_KTV);
         result.Replace("N_MediaClip", Properties.Resources.N_MediaClip);
         result.Replace("N_MyPerformance", Properties.Resources.N_MyPerformance);
         result.Replace("N_PlayList", Properties.Resources.N_PlayList);

         result.Replace("N_Search", Properties.Resources.N_Search);
         result.Replace("N_SingerName", Properties.Resources.N_Singer);
         result.Replace("N_SongName", Properties.Resources.N_Song);

         result.Replace("N_PlaySelected", Properties.Resources.N_PlaySelected);

         if (html.Contains("N_Replay"))
         {
            result.Replace("N_Replay", Properties.Resources.N_Replay);
            result.Replace("N_Skip", Properties.Resources.N_Skip);
            result.Replace("N_PausePlay", Properties.Resources.N_PausePlay);
            result.Replace("N_SwitchAudio", Properties.Resources.N_SwitchAudio);
            result.Replace("N_MoveToTop", Properties.Resources.N_MoveToTop);
            result.Replace("N_MoveUpInWeb", Properties.Resources.N_MoveUpInWeb);
            result.Replace("N_MoveDownInWeb", Properties.Resources.N_MoveDownInWeb);
            result.Replace("N_Delete", Properties.Resources.N_Delete);
            result.Replace("N_Volume", Properties.Resources.N_Volume);
            result.Replace("N_PlusSign", Properties.Resources.N_PlusSign);
            result.Replace("N_MinusSign", Properties.Resources.N_MinusSign);
         }

         result.Replace("N_SelectOneItemOnly", Properties.Resources.N_SelectOneItemOnly);

         result.Replace("N_Range", "0");

         result.Replace("N_BodyFontSize", StaticAccessor.Configuration.WebPageBodyFontSize.ToString());
         result.Replace("N_InputFontSize", StaticAccessor.Configuration.WebPageInputFontSize.ToString());
         int width = StaticAccessor.Configuration.WebPageWidth - 2 * StaticAccessor.Configuration.WebPageInputFontSize - 50;
         result.Replace("N_BoxWidth", width.ToString());

         if (StaticAccessor.Configuration.DisableMultiSelectInWebPage)
         {
            result.Replace("multiple=\"multiple\"", string.Empty);
         }

         return result.ToString();
      }

      private static string BuildPlayListPage()
      {
         StringBuilder page = new StringBuilder(PlayListHtml);

         try
         {
            StringBuilder list = new StringBuilder();
            foreach (PlayItem item in StaticAccessor.PlayListManager.PlayList)
            {
               Guid id = Guid.Empty;
               string name = string.Empty;

               if (item.MediaClip != null)
               {
                  id = item.MediaClip.ID.Value;
                  name = item.MediaClip.Name;
               }
               else if (item.MyPerformance != null)
               {
                  id = item.MyPerformance.ID;
                  KTV ktv = StaticAccessor.OkeDBAccessor.GetKTVofMyPerform(item.MyPerformance);
                  //.Database.KTV.First(k => k.ID.Value == item.MyPerformance.KTVID);
                  name = ktv.SongName;
               }
               else
               {
                  id = item.KTV.ID.Value;
                  name = item.KTV.SongName;
               }
               //list.AppendFormat("<option value=\"{0}\">{1}</option>", id.ToString(), name);
               list.AppendFormat("<option value=\"{0}\">{1}</option>", item.ID, name);
            }

            page.Replace("<!--[result]-->", list.ToString());

            page.Replace("N_ListHeight", (StaticAccessor.Configuration.WebPageHeight - PlayListPageWithoutListHeight).ToString());
            page.Replace("N_ListWidth", StaticAccessor.Configuration.WebPageWidth.ToString());
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }

         return page.ToString();
      }
   }
}
