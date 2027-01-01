using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.Net
{
   public class LocalLog
   {
      static StreamWriter _logWriter;

      static LocalLog()
      {
         try
         {
            if (!File.Exists("log.txt"))
               _logWriter = new StreamWriter("log.txt");
            else
               _logWriter = new StreamWriter("log.txt", true);
            _logWriter.AutoFlush = true;
         }
         catch { }

         //if (_logWriter != null)
         //{
         //   _logWriter.WriteLine("{0}> Program started", DateTime.Now.ToLocalTime());
         //}
      }

      public static void WriteMessage(string message)
      {
         if (_logWriter != null)
         {
            lock (_logWriter)
            {
               try
               {
                  _logWriter.WriteLine(message);
               }
               catch { }
            }
         }
      }

      public static void Trace(string message)
      {
         if (StaticAccessor.Configuration.IsDebugEnabled)
         {
            WriteMessage(string.Format("{0}: {1}", DateTime.Now.ToLongTimeString(), message));
         }
      }

      public static void WriteMessage(Exception ex)
      {
         if (_logWriter != null && _logWriter.BaseStream != null)
         {
            lock (_logWriter)
            {
               _logWriter.WriteLine(string.Format("{0}> Exception: {1}", DateTime.Now.ToLongTimeString(), ex.Message));
               _logWriter.WriteLine(string.Format("StackTrace: {0}", ex.StackTrace));

               if (ex.InnerException != null)
               {
                  while (ex.InnerException != null)
                     ex = ex.InnerException;

                  _logWriter.WriteLine(string.Format("Exception: {0}", ex.Message));
                  _logWriter.WriteLine(string.Format("StackTrace: {0}", ex.StackTrace));
               }
            }
         }
      }

      public static void Close()
      {
         if(_logWriter!= null)
            _logWriter.Close();
      }
   }
}
