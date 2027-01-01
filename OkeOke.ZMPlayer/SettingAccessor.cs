using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.ZMPlayer
{
    public class SettingAccessor
    {
        public static string SettingFile { get; set; }

        public static Setting Setting { get; set; }

        public const string SubtitleSetting = " -ass -embeddedfonts -ass-line-spacing 0 -ass-font-scale 1 -ass-styles mplayer/styles.ass -fontconfig -font Arial -subfont-autoscale 0 -subfont-osd-scale 20 -subfont-text-scale 20 -subcp ISO-8859-1  ";

        static SettingAccessor()
        {
            DataContractSerializer serializer = new DataContractSerializer(typeof(Setting));
            SettingFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format("{0}.xml", typeof(Setting).FullName));
            try
            {
               if (File.Exists(SettingFile))
               {
                  using (StreamReader stream = new StreamReader(SettingFile))
                  {
                     Setting = serializer.ReadObject(stream.BaseStream) as Setting;
                  }

                  bool settingChanged = false;
                  if (string.IsNullOrEmpty(Setting.WinXPMPlayerArgs))
                  {
                     Setting.WinXPMPlayerArgs = "  -vo directx -nodr   -priority abovenormal -framedrop  -slave -quiet -identify  -colorkey  {0} -wid {1} -nokeepaspect -ao dsound -vf-add screenshot,pp=a:10 "; 
                     //-autosync 100 
                     settingChanged = true;
                  }

                  if (Setting.Volume == 0)
                  {
                     Setting.Volume = 50;
                     settingChanged = true;
                  }

                  //check cpu type
                  string newPath = Setting.MPlayerPath;
                  string cpuArch = Environment.GetEnvironmentVariable("PROCESSOR_identifier");
                  if (cpuArch != null &&
                     (cpuArch.ToUpperInvariant().Contains("AMD") || !cpuArch.ToUpperInvariant().Contains("INTEL")))
                  {
                     newPath = Setting.MPlayerPath.ToLowerInvariant().Replace("mplayer.exe", "mplayer_amd.exe");
                     if (!File.Exists(newPath))
                        newPath = Setting.MPlayerPath;
                  }
                  else
                  {
                     newPath = Setting.MPlayerPath.ToLowerInvariant().Replace("mplayer_amd.exe", "mplayer.exe");
                     if (!File.Exists(newPath))
                        newPath = Setting.MPlayerPath;
                  }
                  if (!string.Equals(newPath, Setting.MPlayerPath, StringComparison.InvariantCultureIgnoreCase))
                  {
                     Setting.MPlayerPath = newPath;
                     settingChanged = true;
                  }

                  if (Setting.WinXPMPlayerArgs != null && Setting.WinXPMPlayerArgs.Contains("-autosync 100"))
                  {
                     Setting.WinXPMPlayerArgs = Setting.WinXPMPlayerArgs.Replace("-autosync 100", "");
                     settingChanged = true;
                  }

                  if (Setting.VistaMPlayerArgs != null && Setting.VistaMPlayerArgs.Contains("-autosync 100"))
                  {
                     Setting.VistaMPlayerArgs = Setting.VistaMPlayerArgs.Replace("-autosync 100", "");
                     settingChanged = true;
                  }

                  if (Setting.MPlayerArgs != null && Setting.MPlayerArgs.Contains("-autosync 100"))
                  {
                     Setting.MPlayerArgs = Setting.MPlayerArgs.Replace("-autosync 100", "");
                     settingChanged = true;
                  }

                  if (settingChanged)
                     SaveSettings();
               }
               else
               {
                  ApplyDefaultSettings();
               }
            }
            catch
            {
               ApplyDefaultSettings();
            }
        }

        public static void ApplyDefaultSettings()
        {
            string fileName = string.Format("{0}.xml", typeof(Setting).FullName);

            Setting = new Setting()
            {
               MPlayerArgs = "  -vo direct3d -dr -double -slave -quiet -priority abovenormal -identify  -colorkey  {0} -wid {1} -nokeepaspect   -ao dsound -vf-add screenshot,pp=a:10   " + SubtitleSetting,
               VistaMPlayerArgs = " -vo direct3d  -dr -double  -noborder -slave -quiet -priority abovenormal -identify -nokeepaspect   -ao dsound -vf-add screenshot,pp=a:10   " + SubtitleSetting,
               WinXPMPlayerArgs = "  -vo directx -nodr -slave -quiet -priority abovenormal -identify  -colorkey  {0} -wid {1} -nokeepaspect   -ao dsound -vf-add screenshot,pp=a:10  " + SubtitleSetting,
               MPlayerPath = System.IO.Path.Combine(@"MPlayer", "MPlayer.exe"),
               IsKaraokeMode = false,
               DebugLevel = 0,
               Volume = 50,
               UseDefaultDemuxer = true,
               DemuxerType = "lavf",
               fps = 0,
               EnableMultiThread = true,
               FontBold = true,
               FontSize = 16,
               FontName = "Microsoft Sans Serif",
               FontColor = "Gold",
               UseDirectX = (Environment.OSVersion.Version.Major == 5),
               LRCFontSize = 16,
               LRCFontName = "Microsoft Sans Serif",
               LRCBackgroundImage = @"images\background.jpg",
               LRCFontColor = "Gold",
               LRCBackgroundOpacity = 0.5,
               EnableFrameDrop = true,
            };

            if (Environment.ProcessorCount == 1)
               Setting.IsPreferPerformance = true;
            else
               Setting.IsPreferPerformance = false;

            SaveSettings();
        }

        public static bool SaveFailed = false;
        public static void SaveSettings()
        {
           try
           {
              DataContractSerializer serializer = new DataContractSerializer(typeof(Setting));

              using (StreamWriter writer = new StreamWriter(SettingFile))
              {
                 serializer.WriteObject(writer.BaseStream, Setting);
              }
           }
           catch
           {
              SaveFailed = true;
           }
        }

        public static string GetMPlayerPath()
        {
           if (Setting.UseMPlayer2)
              return Setting.MPlayerPath.ToLowerInvariant().Replace(@"mplayer\mplayer.exe", @"mplayer2\mplayer.exe");
           else
              return Setting.MPlayerPath;
        }
    }
}
