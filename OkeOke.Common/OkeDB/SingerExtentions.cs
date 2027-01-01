using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;

namespace OkeOke.Common
{
   public static class SingerExtentions
   {
      public static bool EqualsInChinese(this Singer s1, Singer s2)
      {
         try
         {
            if (!s1.Name.IsEqualInChinese(s2.Name))
               return false;

            if (!string.Equals(s1.Acronym, s2.Acronym, StringComparison.InvariantCultureIgnoreCase))
               return false;

            if (!string.IsNullOrEmpty(s1.Alias) && !s1.Alias.IsEqualInChinese(s2.Alias))
               return false;
            else if (!string.IsNullOrEmpty(s2.Alias) && !s2.Alias.IsEqualInChinese(s1.Alias))
               return false;

            if (s1.Type != s2.Type)
               return false;

            return true;
         }
         catch { }

         return false;
      }

      public static void UpdateBy(this Singer s1, Singer s2)
      {
         s1.Name = s2.Name;
         s1.Acronym = s2.Acronym;
         s1.Type = s2.Type;
         s1.Alias = s2.Alias;
         s1.Version = s2.Version;
      }

      public static void ConvertToSimplifiedChinese(this Singer singer)
      {
         singer.Name = singer.Name.ToSimplifiedChinese();
         singer.Alias = string.IsNullOrEmpty(singer.Alias) ? singer.Alias : singer.Alias.ToSimplifiedChinese();
      }

      public static void ConvertToTraditionalChinese(this Singer singer)
      {
         singer.Name = singer.Name.ToTraditionalChinese();
         singer.Alias = string.IsNullOrEmpty(singer.Alias) ? singer.Alias : singer.Alias.ToTraditionalChinese();
      }
   }
}
