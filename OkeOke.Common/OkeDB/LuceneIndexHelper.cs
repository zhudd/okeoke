using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   class LuceneIndexHelper
   {
      /// <summary>
      /// Convert numbers in content with leading n_ and an empty space at the end
      /// </summary>
      /// <param name="content"></param>
      /// <returns></returns>
      static public string FormatContentWithNumbers(string content)
      {
         try
         {
            if (string.IsNullOrEmpty(content))
               return content;

            StringBuilder formatedContent = new StringBuilder();

            foreach (char c in content)
            {
               if (Char.IsNumber(c))
               {
                  int number;
                  if (int.TryParse(c.ToString(), out number))
                  {
                     formatedContent.AppendFormat("number{0}", char.ConvertFromUtf32('a' + number).ToString());
                  }
                  else
                  {
                     formatedContent.Append(c);
                  }
               }
               else
                  formatedContent.Append(c);
            }

            return formatedContent.ToString();
         }
         catch (Exception ex)
         {
#if DEBUG
            throw ex;
#else
            return content;
#endif
         }
      }
   }
}
