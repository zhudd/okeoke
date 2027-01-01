using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.ZMPlayer
{
   public class LocalLog
   {
      static StreamWriter _logWriter;
    
      static LocalLog()
      {
         try
         {
            string logFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mplayerlog.txt");

            if (!File.Exists(logFile))
               _logWriter = new StreamWriter(logFile);
            else
               _logWriter = new StreamWriter(logFile, true);
         }
         catch { }
      }

      public static void WriteMessage(string message)
      {
         if (_logWriter != null && _logWriter.BaseStream != null)
         {
            lock (_logWriter)
            {
               try
               {
                  _logWriter.WriteLine(string.Format("{0}> {1}", DateTime.Now.ToLocalTime(), message));
               }
               catch (Exception ex)
               {
                  System.Windows.MessageBox.Show(ex.Message, "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
               }
            }
         }
      }
      
      public static void WriteMessage(Exception ex)
      {
         if (_logWriter != null && _logWriter.BaseStream != null)
         {
            lock (_logWriter)
            {
               _logWriter.WriteLine(string.Format("Exception: {0}", ex.Message));
               _logWriter.WriteLine(string.Format("StackTrace: {0}", ex.StackTrace));
            }
         }
      }

      public static void Close()
      {
         if (_logWriter != null && _logWriter.BaseStream != null)
          {
              lock (_logWriter)
              {
                  _logWriter.Close();
              }
          }
      }
   }
}
