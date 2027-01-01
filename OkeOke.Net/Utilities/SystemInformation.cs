using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Win32;

namespace OkeOke.Net.Utilities
{
   class Processor
   {
      public string Name;
      public string Description;
      public string Manufacturer;
   }

   class SystemInformation
   {
      public static Processor Processor
      {
         get 
         {
            if (_processor == null)
            {
               try
               {
                  foreach (Processor processor in SystemInformation.GetProcessorInformation())
                  {
                     _processor = processor;
                     break;
                  }
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }

            return _processor;
         }
      }
      private static Processor _processor;

      public static IEnumerable<Processor> GetProcessorInformation()
      {
         RegistryKey key;
         string[] cpuKeys;

         try
         {
            key = Registry.LocalMachine.OpenSubKey(@"Hardware\Description\System\CentralProcessor");

            if (key == null)
               yield break;

            cpuKeys = key.GetSubKeyNames();
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            yield break;
         }

         foreach (string cpuKey in cpuKeys)
         {
            Processor information = new Processor();

            try
            {
               RegistryKey cpu = key.OpenSubKey(cpuKey);

               object cpuName = cpu.GetValue("ProcessorNameString");

               if (cpuName != null)
                  information.Name = cpuName.ToString().Trim();

               object cpuDescription = cpu.GetValue("Identifier");

               if (cpuDescription != null)
                  information.Description = cpuDescription.ToString().Trim();

               object cpuManufacturer = cpu.GetValue("VendorIdentifier");

               if (cpuManufacturer != null)
                  information.Manufacturer = cpuManufacturer.ToString().Trim();

               cpu.Close();
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }

            yield return information;
         }

         if (key != null)
            key.Close();
      }

      private static bool _mediaPlayerVersionChecked  = false;
      private static Version _mediaPlayerVersion;
      public static Version GetMediaPlayerVersion()
      {
         if (!_mediaPlayerVersionChecked)
         {
            _mediaPlayerVersionChecked = true;
            _mediaPlayerVersion = new Version(0, 0, 0, 0);

            try
            {
               Microsoft.Win32.RegistryKey hklm = Microsoft.Win32.Registry.LocalMachine;
               hklm = hklm.OpenSubKey(@"Software\Microsoft\MediaPlayer\PlayerUpgrade");
               if (hklm != null)
               {
                  object version = hklm.GetValue("PlayerVersion");
                  _mediaPlayerVersion = new Version(version.ToString().Replace(',', '.'));
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }

         return _mediaPlayerVersion;
      }

      public static bool IsDotNet45Installed()
      {
         try
         {
            //HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Client
            var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Client");
            Version ver = new Version(key.GetValue("Version").ToString());
            return ver > new Version("4.5");
         }
         catch
         {
            return false;
         }
      }
   }
}
