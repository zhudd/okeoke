using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.ServiceModel;
using System.Net.Sockets;
using System.Net;

namespace OkeOke.Net.Utilities
{
   class Broadcast : IDisposable
   {
      public IPAddress LocalIPAddress;
      int GroupPort = 27101;
      Thread _workerThread;
      Timer _listenTimer;

      UdpClient udp;

      public Broadcast(IPAddress ip)
      {
         LocalIPAddress = ip;
         
         _workerThread = new Thread(_start);
         _workerThread.Start();
      }

      public void Stop()
      {
         try
         {
            udp.Client.Close(1);
            udp.Close();

            if (_workerThread != null && _workerThread.ThreadState == ThreadState.Running)
            {
               bool success = _workerThread.Join(TimeSpan.FromSeconds(5));
               if (!success)
               {
                  LocalLog.WriteMessage("Stop Broadcast thread is timed out");
               }
            }
         }
         catch { }
      }

      public void Dispose()
      {
         Stop();
      }

      void _start()
      {
         try
         {            
            _listenTimer = new Timer(Listen, null, 6000, 1000);
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      int _listenerlock = 0;
      int counter = 0;
      private void Listen(Object stateInfo)
      {
         int sync = Interlocked.CompareExchange(ref _listenerlock, 1, 0);

         if (sync == 0)
         {
            try
            {
               counter++;

               udp = new UdpClient(new IPEndPoint(LocalIPAddress, GroupPort)); 
               IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, GroupPort);
               string returnData = null;
               try
               {
                  byte[] receiveBytes = udp.Receive(ref groupEP);
                  returnData = Encoding.ASCII.GetString(receiveBytes);
                  Console.WriteLine(DateTime.Now.TimeOfDay.ToString() + "  " + returnData);
               }
               catch { }

               if (udp.Client != null)
                  udp.Client.Close();
               udp.Close();

               if (returnData == "Hello")
               {
                  for (int i = 0; i < 3; i++)
                  {
                     SendInfo();
                     Thread.Sleep(200);
                  }
               }
            }
            catch { }
            finally
            {
               _listenerlock = 0;
            }
         }
      }

      private void SendInfo()
      {
         try
         {
            IPEndPoint endPoint = new IPEndPoint(LocalIPAddress, GroupPort);
            udp = new UdpClient(endPoint);
            IPEndPoint groupEP = new IPEndPoint(IPAddress.Broadcast, GroupPort);
            //IPEndPoint groupEP = new IPEndPoint(IPAddress.Parse("192.168.1.115"), GroupPort);
            udp.Connect(groupEP);

            string str4 = string.Format("smart={0},{1}@{2};air={3},{4}@{5}",
               StaticAccessor.Configuration.SmartRemoteHost, LocalIPAddress, StaticAccessor.Configuration.SmartRemotePort,
               StaticAccessor.Configuration.AirRemoteHost, LocalIPAddress, StaticAccessor.Configuration.AirRemotePort);

            byte[] sendBytes4 = Encoding.ASCII.GetBytes(str4);
            udp.Send(sendBytes4, sendBytes4.Length);
         }
         catch { }
         finally 
         {
            try 
            {
               if (udp.Client != null)
                  udp.Client.Close();
               udp.Close();
            }
            catch { }
         }
      }

      public bool TryGetInfo(out string smartRemoteServer, out int smartRemotePort, out string airRemoteServer, out int airRemotePort)
      {
         smartRemoteServer = null;
         smartRemotePort = -1;
         airRemoteServer = null;
         airRemotePort = -1;

         try
         {
            UdpClient udp = new UdpClient();
            IPEndPoint groupEP = new IPEndPoint(IPAddress.Broadcast, GroupPort);
            string str4 = "Hello";

            byte[] sendBytes4 = Encoding.ASCII.GetBytes(str4);
            udp.Send(sendBytes4, sendBytes4.Length);
            udp.Close();

            udp = new UdpClient(GroupPort);
            groupEP = new IPEndPoint(IPAddress.Any, GroupPort);
            byte[] receiveBytes = udp.Receive(ref groupEP);
            string returnData = Encoding.ASCII.GetString(receiveBytes);
            Console.WriteLine(DateTime.Now.TimeOfDay.ToString() + "  " + returnData);
            
            //TODO
            //parse "smart={0}|{1}@{2};air={3}|{4}@{5}"
            

            return true;
         }
         catch (Exception ex)
         {
            return false;
         }
      }       
   }
}
