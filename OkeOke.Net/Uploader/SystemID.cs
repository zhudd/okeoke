using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Management;
using OkeOke.Common;

namespace OkeOke.Net
{
    class SystemID
    {
        public static string GetSystemID()
        {
            try
            {
                string cpuID = string.Empty;
                string mbID = string.Empty;

                ManagementObjectSearcher searcher = new ManagementObjectSearcher("select * from Win32_Processor");
                foreach (ManagementObject queryObj in searcher.Get())
                {
                    // Some Codes ...
                    cpuID = string.Format("{0}", queryObj["ProcessorId"]);
                    break;
                }

                searcher = new ManagementObjectSearcher("select * from Win32_MotherboardDevice");
                foreach (ManagementObject queryObj in searcher.Get())
                {
                    // Some Codes ...
                    mbID = string.Format("{0}", queryObj["PNPDeviceID"]);
                    break;
                }

                return MediaFileIdentifier.GetMd5Sum(string.Format("{0}{1}", cpuID, mbID).ToLowerInvariant());
            }
            catch 
            {
                return MediaFileIdentifier.GetMd5Sum(Environment.MachineName);
            }
        }
    }
}
