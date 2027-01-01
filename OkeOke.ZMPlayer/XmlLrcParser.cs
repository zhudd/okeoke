using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace OkeOke.ZMPlayer
{
   class XmlLrcParser
   {
      /// <summary>
      /// 
      /// </summary>
      /// <param name="file">xml file name</param>
      /// <returns>string of lrc file</returns>
      static public string Parse(string file)
      {
         //parse xml file to build lrc
         // [00:10.31] <00:10.31> line 2 word 1 <00:12.31> line 2 word 2 <00:14.31> ... line 2 last word <00:15.31>
         // <data>
         //   <param s="b">
         //     <i va="02:35:170">ea</i>
         //     <i va="02:35:570">sy </i>
         //     <i va="02:36:020">to </i>
         //     <i va="02:36:410">pre</i>
         //   </param>
         // </data>
         StringBuilder lrc = new StringBuilder();
         try
         {
            TextReader txtReader = File.OpenText(file);
            using (XmlReader reader = XmlReader.Create(new StringReader(txtReader.ReadToEnd())))
            {
               //True, it's a new line, add the next timestamp as the start time [...]
               bool newLine = true;
               while (reader.Read())
               {
                  switch (reader.NodeType)
                  {
                     case XmlNodeType.Element:
                        switch (reader.Name)
                        {
                           case "data":
                              break;
                           case "param":
                              if (reader.AttributeCount == 1 && reader.GetAttribute(0) == "b")
                              {
                                 lrc.AppendLine();
                                 newLine = true;
                              }
                              break;
                           case "i":
                              string time = _convertTime(reader.GetAttribute(0));
                              if (newLine)
                              {
                                 lrc.AppendFormat("[{0}] ", time);
                                 newLine = false;
                              }
                              lrc.AppendFormat("<{0}>", time);
                              break;
                        }
                        break;
                     case XmlNodeType.Text:
                        lrc.Append(reader.Value);
                        break;
                     
                     case XmlNodeType.Comment:
                        
                        break;
                     case XmlNodeType.EndElement:
                        
                        break;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
         return lrc.ToString();
      }

      /// <summary>
      /// Convert 02:36:410 to 02:36.410
      /// </summary>
      /// <param name="time"></param>
      /// <returns></returns>
      static string _convertTime(string time)
      {
         string[] sections = time.Split(':');
         return string.Format("{0}:{1}.{2}", sections[0], sections[1], sections[2]);
      }
   }
}
