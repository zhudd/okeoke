using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.IO;

namespace OkeOke.ZMPlayer
{
   public class LRCFile
   {
      /// <summary>
      /// text data sorted by start time
      /// </summary>
      public SortedList<TimeSpan, LRCLine> Data { get; set; }

      public LRCFile()
      {
         Data = new SortedList<TimeSpan, LRCLine>();
      }

      public LRCFile(string file, bool isFileName = true)
      {
         Data = new SortedList<TimeSpan, LRCLine>();

         List<LRCLine> lines = null;

         try
         {
            if (isFileName)
               lines = LRCParser.Read(file);
            else
               lines = LRCParser.ReadString(file);

            foreach (LRCLine line in lines)
            {
               Data[line.StartTime] = line;
            }
         }
         catch (Exception ex)
         {
            Console.WriteLine(ex.Message);
         }
      }

      /// <summary>
      /// get the full content of lrc based on Data
      /// </summary>
      /// <returns></returns>
      public string GetLRCString()
      {
         StringBuilder lrc = new StringBuilder();
         foreach (LRCLine line in Data.Values)
         {
            lrc.AppendFormat("[{0}:{1}.{2}]{3}", line.StartTime.Minutes, line.StartTime.Seconds, line.StartTime.Milliseconds, line.Text);
            foreach (LRCWord word in line.Words.Values)
            {
               lrc.AppendFormat("<{0}:{1}.{2}>{3}", word.StartTime.Minutes, word.StartTime.Seconds, word.StartTime.Milliseconds, word.Text);
            }
            lrc.AppendLine();
         }

         return lrc.ToString();
      }

      public void SaveAs(string file)
      {
         using (StreamWriter writer = new StreamWriter(file))
         {
            writer.Write(GetLRCString());
         }
      }
   }

   public class LRCLine
   {
      public TimeSpan StartTime { get; set; }

      public TimeSpan EndTime { get; set; }

      public string Text { get; set; }

      public SortedList<TimeSpan, LRCWord> Words { get; set; }

      public TextBlock TextBlock { get; set; }

      public LRCLine()
      {
         StartTime = TimeSpan.MinValue;
         EndTime = TimeSpan.MaxValue;
         Text = string.Empty;

         Words = new SortedList<TimeSpan, LRCWord>();
      }

      public override string ToString()
      {
         return Text;
      }
   }

   public class LRCWord
   {
      public TimeSpan StartTime { get; set; }

      public TimeSpan EndTime { get; set; }

      public string Text { get; set; }

      public TextBlock TextBlock { get; set; }

      public LRCWord()
      {
         StartTime = TimeSpan.MinValue;
         EndTime = TimeSpan.MaxValue;
         Text = string.Empty;
      }

      public override string ToString()
      {
         return Text;
      }
   }
}
