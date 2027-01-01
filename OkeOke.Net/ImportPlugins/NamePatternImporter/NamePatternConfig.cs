using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace OkeOke.Import
{
   public class NamePatternConfig
   {
      /// <summary>
      /// e.g. <singer1></singer1>$.$singer2$_$song$_$otherinfo$
      /// </summary>
      public string Pattern { get; set; }

      public string SingerSplitter { get; set; }

      public bool UseFolderAsSinger { get; set; }

      //public int DefaultAccAid { get; set; }

      //public int DefaultOrgAid { get; set; }

      //public string DefaultLanguage { get; set; }

      //public Guid? DefaultType { get; set; }

      public const string SingerKey = "<singer>";
      public const string SongKey = "<song>";
      public const string OtherInfoKey = "<otherinfo>";

      public NamePatternConfig()
      {
         //DefaultAccAid = -2;
         //DefaultOrgAid = -1;
         //DefaultType = null;
         //if (string.Equals(OkeOke.Net.StaticAccessor.Configuration.CultureInfo, "zh-hans", StringComparison.InvariantCultureIgnoreCase))
         //   DefaultLanguage = "zh-cn";
         //else if (string.Equals(OkeOke.Net.StaticAccessor.Configuration.CultureInfo, "zh-hant", StringComparison.InvariantCultureIgnoreCase))
         //   DefaultLanguage = "zh-hk";
         //else
         //   DefaultLanguage = "en";
         
         UseFolderAsSinger = false;
         Pattern = OkeOke.Net.Properties.Resources.N_PatternSample;
         SingerSplitter = "$";
      }

      public string GetLocalizedPattern()
      {
         return Pattern.Replace(SingerKey, OkeOke.Net.Properties.Resources.N_SingerPattern)
            .Replace(SongKey, OkeOke.Net.Properties.Resources.N_SongPattern)
            .Replace(OtherInfoKey, OkeOke.Net.Properties.Resources.N_OtherInfoPattern);
      }

      public void SavePattern(string localizedPattern)
      {
         Pattern = localizedPattern.Replace(OkeOke.Net.Properties.Resources.N_SingerPattern, SingerKey)
            .Replace(OkeOke.Net.Properties.Resources.N_SongPattern, SongKey)
            .Replace(OkeOke.Net.Properties.Resources.N_OtherInfoPattern, OtherInfoKey);
      }

      public bool TryParse(string input, out List<string> singers, out string song)
      {
         bool success = true;
         singers = new List<string>();
         song = string.Empty;

         try
         {
            Match match;
            string fileName = System.IO.Path.GetFileNameWithoutExtension(input);

            if (UseFolderAsSinger)
            {
               if (string.IsNullOrEmpty(System.IO.Path.GetDirectoryName(input)))
                  return false;

               singers.Add(System.IO.Directory.GetParent(input).Name);
            }
            else
            {
               match = Regex.Match(fileName, TransformRegexFormat(SingerKey));
               if (match == null || match.Groups.Count <= 1)
                  return false;

               string allSingers = match.Groups[1].Captures[0].Value;
               singers.AddRange(from s in allSingers.Split(new string[]{SingerSplitter}, int.MaxValue, StringSplitOptions.RemoveEmptyEntries).AsEnumerable()
                  select s.Trim() );
            }

            match = Regex.Match(fileName, TransformRegexFormat(SongKey));
            if (match == null || match.Groups.Count <= 1)
               return false;
            song = match.Groups[1].Captures[0].Value.Trim();
         }
         catch
         {
            success = false;
         }

         return success;
      }

      private string TransformRegexFormat(string captureKey)
      {
         StringBuilder format = new StringBuilder(Regex.Escape(Pattern));
         if (captureKey == SingerKey)
         {
            format.Replace(SingerKey, "(.*)");
            format.Replace(SongKey, ".*");
            format.Replace(OtherInfoKey, ".*");
         }
         else if (captureKey == SongKey)
         {
            format.Replace(SingerKey, ".*");
            format.Replace(SongKey, "(.*)");
            format.Replace(OtherInfoKey, ".*");
         }

         return string.Format("^{0}$", format.ToString());
      }
   }
}
