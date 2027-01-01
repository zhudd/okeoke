using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

namespace OkeOke.ZMPlayer
{
   public class LRCParser
   {
      private static Regex _regexStartTime = new Regex(@"(?=\[([0-9]{1,2}:[0-9]{1,2}[^\]]*)\])", RegexOptions.Compiled | RegexOptions.Singleline);
      private static Regex _regexLine = new Regex(@"\[[0-9]{1,2}:[0-9]{1,2}[^\]]*\]([^\]]*)$", RegexOptions.Compiled | RegexOptions.Singleline);
      private static Regex _regexWord = new Regex(@"(?=<([0-9]{1,2}:[0-9]{1,2}[^<]*)>([^<]*))", RegexOptions.Compiled | RegexOptions.Singleline);

      public static List<LRCLine> Read(string fileName)
      {
         if (!File.Exists(fileName))
            throw new Exception("File not found: " + fileName);

         List<LRCLine> datas = null;
         try 
         {
            datas = new List<LRCLine>();

            Regex regexStartTime = new Regex(@"(?=\[([0-9]{1,2}:[0-9]{1,2}[^\]]*)\])", RegexOptions.Compiled | RegexOptions.Singleline);
            Regex regexLine = new Regex(@"\[[0-9]{1,2}:[0-9]{1,2}[^\]]*\]([^\]]*)$", RegexOptions.Compiled | RegexOptions.Singleline);
            Regex regexWord = new Regex(@"(?=<([0-9]{1,2}:[0-9]{1,2}[^<]*)>([^<]*))", RegexOptions.Compiled | RegexOptions.Singleline);

            using (StreamReader reader = new StreamReader(fileName, Encoding.Default))
            {
               while (!reader.EndOfStream)
               {
                  string line = reader.ReadLine().Trim();
                  if (string.IsNullOrEmpty(line))
                     continue;

                  if (line == @"//end")
                     break;

                  //parse
                  MatchCollection matches = regexStartTime.Matches(line);
                  if (matches.Count > 0)
                  {
                     List<LRCLine> lrcLines = new List<LRCLine>();

                     foreach (Match match in matches)
                     {
                        string timestamp = match.Groups[1].Value;
                        LRCLine data = new LRCLine();
                        TimeSpan time;

                        if (TimeSpan.TryParse("00:" + timestamp, out time))
                        {
                           data.StartTime = time;
                        }
                        lrcLines.Add(data);
                     }
                     
                     Match txtMatch = regexLine.Match(line);

                     if (txtMatch.Success)
                     {
                        string text = txtMatch.Groups[1].Value;

                        MatchCollection wordMatches = regexWord.Matches(text);
                        if (wordMatches.Count > 0)
                        {
                           //parse word
                           StringBuilder actualText = new StringBuilder();
                           foreach (Match match in wordMatches)
                           {
                              string timestamp = match.Groups[1].Value;
                              string wordText = match.Groups[2].Value;
                              actualText.Append(wordText);
                              TimeSpan time;

                              if (TimeSpan.TryParse("00:" + timestamp, out time))
                              {
                                 foreach (LRCLine lrcline in lrcLines)
                                 {
                                    LRCWord word = new LRCWord();
                                    word.StartTime = time;
                                    word.Text = wordText;
                                    lrcline.Words.Add(word.StartTime, word);
                                 }
                              }
                           }

                           text = actualText.ToString();
                        }

                        foreach (LRCLine lrcline in lrcLines)
                           lrcline.Text = text;

                     }

                     datas.AddRange(lrcLines);
                  }
               }
            }
         }
         catch (Exception ex)
         {
            throw ex;
         }

         return datas;
      }

      public static List<LRCLine> ReadString(string lrcFileString)
      {
         if (string.IsNullOrEmpty(lrcFileString))
            return null;

         List<LRCLine> datas = null;
         try
         {
            datas = new List<LRCLine>();

            string[] lines = lrcFileString.Split(new string[] { "\r\n", "\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 1 && lines[0].Contains('\n'))
            {
               lines = lrcFileString.Split(new string[] { "\n" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
            }

            for (int i = 0; i < lines.Length; i++)
            {
               string line = lines[i].Trim();
               if (string.IsNullOrEmpty(line))
                  continue;

               if (line == @"//end")
                  break;

               //parse
               MatchCollection matches = _regexStartTime.Matches(line);
               if (matches.Count > 0)
               {
                  List<LRCLine> lrcLines = new List<LRCLine>();

                  foreach (Match match in matches)
                  {
                     string timestamp = match.Groups[1].Value;
                     LRCLine data = new LRCLine();
                     TimeSpan time;

                     if (TimeSpan.TryParse("00:" + timestamp, out time))
                     {
                        data.StartTime = time;
                     }
                     lrcLines.Add(data);
                  }

                  Match txtMatch = _regexLine.Match(line);

                  if (txtMatch.Success)
                  {
                     string text = txtMatch.Groups[1].Value;

                     MatchCollection wordMatches = _regexWord.Matches(text);
                     if (wordMatches.Count > 0)
                     {
                        //parse word
                        StringBuilder actualText = new StringBuilder();
                        foreach (Match match in wordMatches)
                        {
                           string timestamp = match.Groups[1].Value;
                           string wordText = match.Groups[2].Value;
                           actualText.Append(wordText);
                           TimeSpan time;

                           if (TimeSpan.TryParse("00:" + timestamp, out time))
                           {
                              foreach (LRCLine lrcline in lrcLines)
                              {
                                 LRCWord word = new LRCWord();
                                 word.StartTime = time;
                                 word.Text = wordText;
                                 lrcline.Words.Add(word.StartTime, word);
                              }
                           }
                        }

                        text = actualText.ToString();
                     }

                     foreach (LRCLine lrcline in lrcLines)
                        lrcline.Text = text;

                  }

                  datas.AddRange(lrcLines);
               }
            }
         }
         catch (Exception ex)
         {
            throw ex;
         }

         return datas;
      }
   }
}
