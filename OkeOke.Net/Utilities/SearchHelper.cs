using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Net
{
   class SearchHelper
   {
      static public List<string> ParseSearchString(string filterString)
      {         
         List<string> filters = new List<string>();
         if (string.IsNullOrEmpty(filterString))
            return filters;

         string wholeTxt = filterString.Trim().ToUpperInvariant();
         if (wholeTxt != string.Empty)
         {
            if (wholeTxt.Contains('"'))
            {
               StringBuilder builder = new StringBuilder();
               for (int i = 0; i < wholeTxt.Length; i++)
               {
                  if (wholeTxt[i] != '"')
                  {
                     builder.Append(wholeTxt[i]);
                  }
                  else
                  {
                     filters.Add(builder.ToString());
                     builder = new StringBuilder();
                  }
               }
               filters.Add(builder.ToString());
            }
            else
            {
               filters = filterString.ToUpperInvariant().Trim().Split(new char[] { ',', ' ' }).ToList();
            }
            filters = (from s in filters
                       where !string.IsNullOrEmpty(s.Trim())
                       select s.Trim()).Distinct().ToList();
         }

         if (filters.Count == 0)
            filters.Add("*");

         return filters;
      }
   }
}
