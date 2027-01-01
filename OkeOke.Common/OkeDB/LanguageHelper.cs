using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.Common
{
   public class LanguageHelper
   {
      static object _syncRoot = "";

      static Dictionary<string, string> _charMap;
      static Dictionary<string, string> CharMap 
      {
         get 
         {
            if (_charMap == null)
            {
               lock (_syncRoot)
               {
                  GetMap();
               }
            }
            return _charMap;
         }
      }

      static public string Map(string original)
      {
         string value;
         StringBuilder output = new StringBuilder();
         foreach (char c in original.ToUpperInvariant())
         {
            if (CharMap.TryGetValue(c.ToString(), out value))
               output.Append(value);
            else
               output.Append(c);
         }
         return output.ToString();
      }

      static private void BuildInitMap(string file)
      {
         using (StreamWriter writer = new StreamWriter(file))
         {
            writer.Write(@"
a, á, ạ, à, ả, ã, ă, ắ, ặ, ằ, ẳ, ẵ, â, ấ, ậ, ầ, ẩ, ẫ: a
b: b
c: c
d: d
Đ, đ: d
e, è, ẹ, è, ẻ, ẽ, ê, ế, ệ, ề, ể, ễ: e
f: f
g: g
h: h
i, í, ị, ì, ỉ, ĩ: i
j: j
k: k
l: l
m: m
n: n
o, ó, ọ, ò, ỏ, õ, ô, ố, ộ, ồ, ổ, ỗ, ơ, ớ, ợ, ờ, ở, ỡ: o
p: p
q: q
r: r
s: s
t: t
u, ú, ụ, ù, ủ, ũ, ư, ứ, ự, ừ, ử, ữ: u
v: v
w: w
x: x
y, ý, ỵ, ỳ, ỷ, ỹ: y
z: z
");
         }
      }

      static private void GetMap()
      {
         try
         {
            string mapFile = GetMapFile();
            if (!File.Exists(mapFile))
            {
               BuildInitMap(mapFile);
            }

            using (StreamReader reader = new StreamReader(mapFile))
            {
               _charMap = new Dictionary<string, string>();
               string content = reader.ReadToEnd();
               string[] lines = content.Split(new string[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
               foreach (string line in lines)
               {
                  string[] secs = line.ToUpperInvariant().Split(':');
                  if (secs.Length == 2)
                  {
                     string value = secs[1].Trim();
                     string[] keys = secs[0].Split(new char[]{',', ' '}, StringSplitOptions.RemoveEmptyEntries);
                     if (keys.Length == 1 && keys[0] == value)
                        continue;

                     foreach (string key in keys)
                        _charMap[key] = value;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            _charMap = new Dictionary<string,string>();
            LocalLog.WriteMessage(ex);
         }
      }

      static private string GetMapFile()
      {
         string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "CharMap.txt"));
         return file;
      }
   }
}
