using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;
using Microsoft.International.Converters.PinYinConverter;

namespace OkeOke.Common
{
   public static class StringExtentions
   {
      public static bool EqualsInChinese(this string s, string objB)
      {
         bool equal = false;

         if (string.IsNullOrEmpty(s) && string.IsNullOrEmpty(objB))
            return true;
         else if (string.IsNullOrEmpty(s) && !string.IsNullOrEmpty(objB))
            return false;

         try
         {
            string trad = ChineseConverter.Convert(objB, ChineseConversionDirection.SimplifiedToTraditional);
            string simplified = objB;
            if(string.Equals(objB, trad))
               simplified = ChineseConverter.Convert(objB, ChineseConversionDirection.SimplifiedToTraditional);

            equal = string.Equals(s, trad) || string.Equals(s, simplified);
         }
         catch { }

         return equal;
      }

      public static string ToTraditionalChinese(this string s)
      {
         if (string.IsNullOrEmpty(s))
            return s;

         string output = null;

         try
         {
            output = ChineseConverter.Convert(s, ChineseConversionDirection.SimplifiedToTraditional);
         }
         catch { }

         if (output == null)
            return s;
         else
            return output;
      }

      public static string ToSimplifiedChinese(this string s)
      {
         if (string.IsNullOrEmpty(s))
            return s;

         string output = null;

         try
         {
            output = ChineseConverter.Convert(s, ChineseConversionDirection.TraditionalToSimplified);
         }
         catch { }

         if (output == null)
            return s;
         else
            return output;
      }

      public static bool IsEqualInChinese(this string s, string compared)
      {
         try
         {
            if (string.IsNullOrEmpty(s) && string.IsNullOrEmpty(compared))
               return true;

            return string.Equals(ChineseConverter.Convert(s, ChineseConversionDirection.TraditionalToSimplified),
               ChineseConverter.Convert(compared, ChineseConversionDirection.TraditionalToSimplified), StringComparison.InvariantCultureIgnoreCase);
         }
         catch { }

         return false;
      }

      public static bool HasChineseChar(this string s)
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

      public static bool HasOnlyLetter(this string s)
      {
         try
         {
            foreach (char c in s)
            {
               if ((int)c > 127)
                  return false;
            }

            return true;
         }
         catch { }

         return true;
      }
   }
}
