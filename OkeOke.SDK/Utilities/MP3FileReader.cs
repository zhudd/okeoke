using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HundredMilesSoftware.UltraID3Lib;
using Microsoft.International.Converters.PinYinConverter;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter; 

namespace OkeOke.SDK
{
   public class MP3FileReader
   {
      static public void GetFileTags(string fileName, 
         out string title, 
         out string artists,
         out float length)
      {
         title = null;
         artists = null;
         length = 0;

         Boolean hasTag = false;

         String album = String.Empty;
         String genreName = String.Empty;

         //Use the ID3 Library 
         UltraID3 readMP3File = new UltraID3();
         readMP3File.Read(fileName);

         //check for ID3 v2 Tag 1st
         if (readMP3File.ID3v2Tag.ExistsInFile)
         {
            hasTag = true;
            album = readMP3File.ID3v2Tag.Album;
            artists = readMP3File.ID3v2Tag.Artist;
            genreName = readMP3File.ID3v2Tag.Genre;
            title = readMP3File.ID3v2Tag.Title;
            length =Convert.ToSingle(readMP3File.Duration.TotalSeconds);
         }

         //check for ID3 v1 Tag
         if (readMP3File.ID3v1Tag.ExistsInFile && !hasTag)
         {
            hasTag = true;
            album = readMP3File.ID3v1Tag.Album ?? "";
            artists = readMP3File.ID3v1Tag.Artist ?? "";
            genreName = readMP3File.ID3v1Tag.GenreName ?? "";
            title = readMP3File.ID3v1Tag.Title ?? "";
            //don't trust ID3v1Tag
            length = 0;
         }

         if (!string.IsNullOrEmpty(title) &&
            !AllEnglishLetter(title))
         {
            string simplifiedChinese = GetPossibleEncoderString(title, "GB2312");
            if (HasChineseChar(simplifiedChinese))
               title = simplifiedChinese;
            else
            {
               string traditionalChinese = GetPossibleEncoderString(title, "BIG5");
               if (HasChineseChar(traditionalChinese))
                  title = simplifiedChinese;
            }
         }

         if (!string.IsNullOrEmpty(artists) &&
            !AllEnglishLetter(artists))
         {
            string simplifiedChinese = GetPossibleEncoderString(artists, "GB2312");
            if (HasChineseChar(simplifiedChinese))
               artists = simplifiedChinese;
            else
            {
               string traditionalChinese = GetPossibleEncoderString(artists, "BIG5");
               if (HasChineseChar(traditionalChinese))
                  artists = simplifiedChinese;
            }
         }

         if (title != null)
            title = title.Trim();

         if (artists != null)
            artists = artists.Trim();
      }

      static public void SetFileTags(string fileName,
         string title,
         string artists)
      {
         try
         {
            UltraID3 readMP3File = new UltraID3();
            readMP3File.Read(fileName);

            if (HasChineseChar(title))
            {
               try
               {
                  bool isBig5 = (title != ChineseConverter.Convert(title, ChineseConversionDirection.SimplifiedToTraditional));
                  Encoding encoding = System.Text.Encoding.GetEncoding(isBig5 ? "BIG5" : "gb2312");

                  title = UltraID3.GetCustomEncodedText(title, System.Text.Encoding.GetEncoding(isBig5 ? "BIG5" : "gb2312"), System.Text.Encoding.UTF7);
               }
               catch { }
            }

            if (HasChineseChar(artists))
            {
               try
               {
                  bool isBig5 = (artists != ChineseConverter.Convert(artists, ChineseConversionDirection.SimplifiedToTraditional));
                  Encoding encoding = System.Text.Encoding.GetEncoding(isBig5 ? "BIG5" : "gb2312");

                  artists = UltraID3.GetCustomEncodedText(artists, System.Text.Encoding.GetEncoding(isBig5 ? "BIG5" : "gb2312"), System.Text.Encoding.UTF7);
               }
               catch { }
            }

            readMP3File.ID3v2Tag.Artist = artists;
            readMP3File.ID3v2Tag.Title = title;
            readMP3File.SetYear(DateTime.Now.Year.ToString());
            readMP3File.Comments = string.Format("{0}, recorded using okeoke.net", artists);
            readMP3File.Write();
         }
         catch { }
      }

      static private string GetPossibleEncoderString(string input, string encoder)
      {
         string output = null;

         try
         {
            Encoding enc = new UnicodeEncoding(false, true, true);
            Encoding encoding = System.Text.Encoding.GetEncoding(encoder);
            char[] chars = input.ToCharArray();

            byte[] bytes = new byte[chars.Length];
            for (int i = 0; i < bytes.Length; i++)
            {
               bytes[i] = (byte)chars[i];
            }
            output = encoding.GetString(bytes);

            //StringBuilder builder = new StringBuilder();
            //int i = 0;
            //while(i < chars.Length)
            //{
            //   if (chars[i] < 128 || i == chars.Length - 1)
            //   {
            //      builder.Append(chars[i]);
            //      i++;
            //   }
            //   else
            //   {
            //      byte[] bytes = new byte[2];
            //      //bytes[0] = (byte)chars[i + 1];
            //      //bytes[1] = (byte)chars[i];
            //      //builder.Append(UltraID3.GetCustomEncodedText(enc.GetString(bytes),
            //      //   System.Text.Encoding.GetEncoding("utf-16be"),
            //      //   System.Text.Encoding.GetEncoding(encoder)));

            //      bytes[0] = (byte)chars[i];
            //      bytes[1] = (byte)chars[i + 1];
            //      builder.Append(encoding.GetString(bytes));
            //      i += 2;
            //   }
            //}

            //output = builder.ToString();

            //if (chars.Length % 2 == 1)
            //   return null;

            //byte[] bytes = new byte[chars.Length];
            //bool skip = true;
            //for (int i = 0; i < bytes.Length; i++)
            //{
            //   if (skip)
            //      bytes[i + 1] = (byte)chars[i];
            //   else
            //      bytes[i - 1] = (byte)chars[i];
            //   skip = !skip;
            //}
            //output = UltraID3.GetCustomEncodedText(enc.GetString(bytes),
            //   System.Text.Encoding.GetEncoding("utf-16be"),
            //   System.Text.Encoding.GetEncoding(encoder));
         }
         catch { }
         return output;
      }

      static public bool HasChineseChar(string s)
      {
         try
         {
            foreach (char c in s)
            {
               if (ChineseChar.IsValidChar(c))
                  return true;
            }

            return false;
         }
         catch { }

         return false;
      }

      static public bool AllEnglishLetter(string s)
      {
         try
         {
            foreach (char c in s)
            {
               if (!((c>='a' && c<='z') || (c>='A' && c<='Z'))
                  && c != ',' && c != '.' && c != ' ')
                  return false;
            }

            return true;
         }
         catch
         {
            return false;
         }
      }
   }
}
