using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;

namespace OkeOke.Net.Utilities
{
   class BroadcastService
   {
      static List<Broadcast> _instances = new List<Broadcast>();

      public static void Start()
      {
         try
         {
            foreach (IPAddress ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
               //if (ip.ToString() != "192.168.1.131")
               //   continue;

               _instances.Add(new Broadcast(ip));
            }
         }
         catch { }
      }

      public static void Stop()
      {
         try
         {
            _instances.ForEach(i => i.Stop());
         }
         catch { }
      }
   }
}
