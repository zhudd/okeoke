using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Timers;
using System.Diagnostics;
using System.Threading;

namespace OkeOke.ZMPlayer
{
   public class ProcessKiller
   {
      private static System.Timers.Timer _timer;
      private static int _timerLock = 0;

      public static List<Process> Processes = new List<Process>();

      static ProcessKiller()
      {
         _timer = new System.Timers.Timer(200);
         _timer.AutoReset = false;
         _timer.Elapsed += new ElapsedEventHandler(_timer_Elapsed);
      }

      static void _timer_Elapsed(object sender, ElapsedEventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _timerLock, 1, 0))
            {
               try
               {
                  _timerWorker();
               }
               finally
               {
                  _timerLock = 0;
               }
            }
            else
            {
               //LocalLog.WriteMessage("skip killing process");
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static void _timerWorker()
      {
         List<Process> processes = new List<Process>();
         lock (Processes)
         {
            processes.AddRange(Processes);
            Processes.Clear();
         }

         //LocalLog.WriteMessage(string.Format("{0} processes to kill", processes.Count));
         foreach (Process process in processes)
         {
            int id;
            try { id = process.Id; }
            catch
            {
               id = -1;
               continue;
            }
            try
            {
               //LocalLog.WriteMessage(string.Format("kill process {0}", id));
               process.Kill();
               if (!process.WaitForExit(2000))
               {
                  //LocalLog.WriteMessage("Attempt to kill process timed out.");
               }
            }
            catch (Exception ex)
            {
               if (id >= 0)
               {
                  if (!(ex.Message.StartsWith("Cannot process request because the process") && ex.Message.EndsWith(") has exited.")))
                  {
                     LocalLog.WriteMessage(ex);
                  }
               }
            }
         }
      }

      static public void AddProcess(Process process)
      {
         lock (Processes)
         {
            //int id;
            //try { id = process.Id; }
            //catch { id = -1; }
            //LocalLog.WriteMessage(string.Format("Add process {0} to queue", id));
            Processes.Add(process);
            _timer.Stop();
            _timer.Start();
         }
      }

      public static int GetItemsInQueue()
      {
         int count;
         lock (Processes)
         {
            count = Processes.Count;
         }
         return count;
      }
   }
}
