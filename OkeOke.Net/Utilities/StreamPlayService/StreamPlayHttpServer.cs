using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using HttpServer;
using System.Threading;
using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Net;

namespace OkeOke.Net
{
   class StreamPlayHttpServer
   {
      private static HttpServer.HttpListener _listener;

      public static Dispatcher Dispatcher { get; set; }

      public static bool IsServerRunning { get { return _listener != null; } }

      public static void CreateLitsener(int port)
      {
         try
         {
            StopLitsener();

            _listener = HttpServer.HttpListener.Create(System.Net.IPAddress.Any, port);
            _listener.RequestReceived += OnRequest;
            _listener.Start(5);
            StaticAccessor.InitializedStreamPlayLocalPort = StaticAccessor.Configuration.StreamPlayLocalPort;
         }
         catch (Exception ex)
         {
            //TODO: retry, find an open port

            LocalLog.WriteMessage(ex);

            MessageBox.Show(string.Format(Properties.Resources.P_PortIsTakenDetail, port),
               Properties.Resources.N_PortIsTaken, MessageBoxButton.OK, MessageBoxImage.Exclamation);
         }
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

      static private void OnRequest(object sender, RequestEventArgs e)
      {
         try
         {
            if (e.Request.UriParts.Length == 1 && e.Request.UriParts[0].EndsWith(".ico"))
               return;

            //int id = (sender as HttpClientContext).GetHashCode();
            //lock (_connectedContext)
            //{
            //   _connectedContext.Add(id);
            //   Console.WriteLine("Connection added: {0}, current connections {1}", id, _connectedContext.Count);
            //}
            //(sender as HttpClientContext).Disconnected += new EventHandler<DisconnectedEventArgs>(HttpClientContext_Disconnected);

            Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.InvariantCultureIgnoreCase);
            foreach (string key in e.Request.Headers.AllKeys)
            {
               string[] values = e.Request.Headers.GetValues(key);
               if (values.Length == 1)
               {
                  headers[key] = values[0];
               }
               else
               {
                  StringBuilder value = new StringBuilder();
                  foreach (string v in e.Request.Headers.GetValues(key))
                     value.AppendFormat("{0}; ", v);
                  headers[key] = value.ToString();
               }

               Console.WriteLine("{0} = {1}", key, headers[key]);
            }
            e.Request.HttpVersion = "HTTP/1.1";
            IHttpClientContext context = (IHttpClientContext)sender;
            IHttpRequest request = e.Request;
            HttpResponse response = new HttpResponse(context, request);
            long rangeStart = 0;
            long rangeEnd = 0;
            if (headers.ContainsKey("Range"))
            {
               try
               {
                  //Range = bytes=141795328 -
                  string[] sections = headers["Range"].Substring("bytes=".Length).Split(new char[] { '-' }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
                  if (sections.Length > 0)
                     long.TryParse(sections[0], out rangeStart);
                  if (sections.Length > 1)
                     long.TryParse(sections[1], out rangeEnd);
               }
               catch { }
            }

            if (string.Equals(e.Request.Method, "GET") &&
               e.Request.UriParts[0].EndsWith("test.html", StringComparison.InvariantCultureIgnoreCase))
            {
               response.Body.WriteByte(3);
               response.Send();
               return;
            }

            if (string.Equals(e.Request.Method, "GET") &&
               !e.Request.UriParts[0].EndsWith(".htm", StringComparison.InvariantCultureIgnoreCase))
            {
               //locate file
               string fileName = string.Empty;
               try
               {
                  Guid id = new Guid(e.Request.UriParts[0]);
                  Dispatcher.Invoke(new Action(() =>
                     {
                        try
                        {
                           PlayItem item = StaticAccessor.PlayListManager.PlayList.FirstOrDefault(i => i.ID == id);
                           if (item != null)
                           {
                              if (item.MyPerformance != null)
                              {
                                 if(!string.IsNullOrEmpty(item.MyPerformance.VideoPath))
                                    fileName = item.MyPerformance.VideoPath;
                                 else
                                    fileName = item.MyPerformance.Path;
                              }
                              else if (item.MediaClip != null)
                                 fileName = item.MediaClip.Path;
                              else if (item.KTV != null)
                                 fileName = item.KTV.Path;
                           }
                        }
                        catch { }
                     }));
               }
               catch { }
#if DEBUG
               //fileName = @"d:\000004.mpg";
#endif
               if (!File.Exists(fileName))
               {
                  response.Send();
                  return;
               }

               //FileStream fileStream = File.OpenRead("d:\\rain.rmvb");
               //FileStream fileStream = File.OpenRead("d:\\test.mpg");
               FileStream fileStream = File.OpenRead(fileName);
               if (fileStream.Length - 1 < rangeStart)
               {
                  response.Status = HttpStatusCode.RequestedRangeNotSatisfiable;
                  response.Send();

                  Console.WriteLine("RequestedRangeNotSatisfiable: {0}/{1}", rangeStart, fileStream.Length);
               }
               else
                  fileStream.Seek(rangeStart, SeekOrigin.Begin);
               //FileStream fileStream = File.OpenRead("d:\\wb.mkv.zip");
               byte[] streamBuffer = new byte[1024 * 512];
               int count = 0;
               response.ContentType = "video/mpg";
               response.AddHeader("Last-Modified", "Wed, 26 Jan 2011 10:10:10 GMT");
               response.AddHeader("Accept-Ranges", "bytes");
               response.AddHeader("ETAG", "\"7ff5557089bdcb1:0\"");

               if (rangeStart != 0)
               {
                  if (rangeEnd == 0)
                     rangeEnd = fileStream.Length - 1;
                  response.AddHeader("Content-Range", string.Format("bytes {0}-{1}/{2}", rangeStart, rangeEnd, fileStream.Length));
                  response.ContentLength = rangeEnd - rangeStart + 1;
               }
               else
               {
                  rangeEnd = fileStream.Length - 1;
                  response.AddHeader("Content-Ranges", "bytes");
                  response.ContentLength = fileStream.Length;
               }
               //response.AddHeader("Server", "Microsoft-IIS/7.0");
               //response.AddHeader("X-Powered-By", "ASP.NET");
               //response.AddHeader("Date", "Wed, 26 Jan 2011 10:10:10 GMT");

               if (rangeStart == 0)
                  response.Status = HttpStatusCode.OK;
               else
                  response.Status = HttpStatusCode.PartialContent;

               response.SendHeaders();
               int readCount = 1024;
               do
               {
                  count = fileStream.Read(streamBuffer, 0, readCount);
                  //Console.WriteLine(DateTime.Now.Ticks + "> " + fileStream.Position + "/" +  count);
                  if (count == 0)
                     break;
                  readCount = 1024 * 512;

                  response.SendBody(streamBuffer, 0, count);

                  //lock (_connectedContext)
                  //{
                  //   if (!_connectedContext.Contains(id))
                  //      break;
                  //}

                  Console.WriteLine("{0}", fileStream.Position);
               } while (count > 0 && fileStream.Position < rangeEnd);
            }

            //Console.WriteLine("Finished running OnRequest for id {0}", id);
            (sender as HttpClientContext).Disconnect(SocketError.Disconnecting);

         }
         catch { }
      }

      //List<int> _connectedContext = new List<int>();
      //void HttpClientContext_Disconnected(object sender, DisconnectedEventArgs e)
      //{
      //   if (sender is HttpClientContext)
      //   {
      //      lock (_connectedContext)
      //      {
      //         int id = (sender as HttpClientContext).GetHashCode();
      //         if (_connectedContext.Contains(id))
      //         {
      //            _connectedContext.Remove(id);
      //            Console.WriteLine("Connection removed: {0}, current connections {1}", id, _connectedContext.Count);
      //         }
      //         else
      //         {
      //            Console.WriteLine("Disconnected connection not found: {0}, current connections {1}", id, _connectedContext.Count);
      //         }
      //      }
      //   }
      //}

      #region old
      //private static void OnRequest(object sender, RequestEventArgs e)
      //{
      //   try
      //   {
      //      if (e.Request.UriParts.Length == 1 && e.Request.UriParts[0].EndsWith(".ico"))
      //         return;

      //      IHttpClientContext context = (IHttpClientContext)sender;
      //      IHttpRequest request = e.Request;
      //      HttpResponse response = new HttpResponse(context, request);

      //      if (string.Equals(e.Request.Method, "GET") &&
      //         !e.Request.UriParts[0].EndsWith(".htm", StringComparison.InvariantCultureIgnoreCase))
      //      {
      //         Guid id = new Guid(e.Request.UriParts[0]);

      //         //locate file
      //         string fileName = string.Empty;
      //         Dispatcher.Invoke(new Action(() =>
      //            {
      //               try
      //               {
      //                  PlayItem item = StaticAccessor.PlayListManager.PlayList.FirstOrDefault(i => i.ID == id);
      //                  if (item != null)
      //                  {
      //                     if (item.MyPerformance != null)
      //                        fileName = item.MyPerformance.Path;
      //                     else if (item.MediaClip != null)
      //                        fileName = item.MediaClip.Path;
      //                     else if (item.KTV != null)
      //                        fileName = item.KTV.Path;
      //                  }
      //               }
      //               catch { }
      //            }));

      //         if (string.IsNullOrEmpty(fileName) ||
      //            !File.Exists(fileName))
      //            return;

      //         FileStream fileStream = File.OpenRead(fileName);
      //         byte[] streamBuffer = new byte[1024 * 512*10];
      //         int count = 0;
      //         response.ContentLength = fileStream.Length;
      //         response.SendHeaders();
      //         do
      //         {
      //            count = fileStream.Read(streamBuffer, 0, 1024 * 512*10);
      //            if (count == 0)
      //               break;

      //            Console.WriteLine(fileStream.Position);
      //            response.SendBody(streamBuffer, 0, count);
      //         } while (count > 0);
      //      }
      //   }
      //   catch { }
      //}
      #endregion

   }
}
