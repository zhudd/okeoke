using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

namespace OkeOke.Common
{
    public class FileSystemHelper
    {
        /// <summary>
        /// Get files in selected folder with desired extensions
        /// </summary>
        /// <param name="folders">a list of folders</param>
        /// <param name="extensions">a list of desired extensions in lower case, e.g. ".mpg .avi"</param>
        /// <returns></returns>
        public static List<string> GetFiles(List<Folder> folders, List<string> extensions)
        {
            if (folders.Count == 0)
                return new List<string>();

            SortedList<string, Folder> lowercaseFolders = new SortedList<string, Folder>();
            List<Folder> filteredFolders = new List<Folder>();
            foreach (Folder folder in folders)
            {
                string lowercasePath = folder.Path.ToLowerInvariant();
                if (!lowercaseFolders.ContainsKey(lowercasePath))
                {
                    lowercaseFolders.Add(lowercasePath, folder);
                }
                else
                {
                    lowercaseFolders[lowercasePath].SubFolderIncluded |= folder.SubFolderIncluded;
                }
            }

            filteredFolders.Add(lowercaseFolders.Values[0]);
            //foreach (KeyValuePair<string, Folder> folder in lowercaseFolders)
            for (int i = 1; i < lowercaseFolders.Count; i++)
            {
                if (!filteredFolders.Contains(lowercaseFolders.Values[i]) &&
                    (!lowercaseFolders.Keys[i].StartsWith(lowercaseFolders.Keys[i - 1]) ||
                   !lowercaseFolders.Values[i - 1].SubFolderIncluded))
                {
                    filteredFolders.Add(lowercaseFolders.Values[i]);
                }
            }

            List<string> files = new List<string>();
            foreach (Folder folder in filteredFolders)
            {
                if (folder.Path[1] == ':' && folder.Path.Length <= 3 && folder.SubFolderIncluded)
                {
                    foreach (string subfolder in System.IO.Directory.GetDirectories(folder.Path))
                    {
                       if (subfolder.EndsWith("system volume information", StringComparison.InvariantCultureIgnoreCase) ||
                           subfolder.EndsWith("$recycle.bin", StringComparison.InvariantCultureIgnoreCase))
                          continue;

                        try
                        {
                            files.AddRange(System.IO.Directory.GetFiles(subfolder, "*.*", System.IO.SearchOption.AllDirectories));
                        }
                        catch { }
                    }

                    try
                    {
                       files.AddRange(System.IO.Directory.GetFiles(folder.Path, "*.*", System.IO.SearchOption.TopDirectoryOnly));
                    }
                    catch { }
                }
                else
                {
                    try
                    {
                        if (folder.SubFolderIncluded)
                        {
                            files.AddRange(System.IO.Directory.GetFiles(folder.Path, "*.*", System.IO.SearchOption.AllDirectories));
                        }
                        else
                        {
                            files.AddRange(System.IO.Directory.GetFiles(folder.Path));
                        }
                    }
                    catch { }
                }
            }

            files = files.Distinct().ToList();
            
            List<string> matchedFiles = new List<string>();

            if (extensions != null && extensions.Count > 0)
            {
               foreach (string f in files)
               {
                  string extention = System.IO.Path.GetExtension(f).ToLowerInvariant();
                  if (extention.Length > 1)
                  {
                     if (extensions.Contains(extention.Substring(1)))
                     {
                        matchedFiles.Add(f);
                     }
                  }
               }
            }
            else
            {
                matchedFiles = files;
            }
            return matchedFiles;
        }

       public static string GetLegitFileName(string input)
       {
          try
          {
             StringBuilder regexString = new StringBuilder();
             regexString.Append("[");
             string regex = "[" + Path.GetInvalidFileNameChars() + "]";
             foreach (char c in Path.GetInvalidFileNameChars())
             {
                regexString.Append(c);
             }
             regexString.Append("]");
             Regex removeInvalidChars = new Regex(regexString.ToString(), RegexOptions.Singleline | RegexOptions.Compiled | RegexOptions.CultureInvariant);
             return removeInvalidChars.Replace(input, string.Empty);
          }
          catch
          {
             return string.Empty;
          }
       }

       public static string GetFullPath(string path)
       {
          if (path == null)
             return null;

          if (path.StartsWith(@"\\"))
             return path;

          string fullPath = path;

          if (path.StartsWith(@"\") && path.Length > 1)
          {
             fullPath = System.IO.Path.Combine(System.IO.Path.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory), path.Substring(1));
          }
          else
          {
             fullPath = System.IO.Path.GetFullPath(path);
          }

          return fullPath;
       }

       public static bool FileExist(string file)
       {
          if (file == null)
             return false;

          return File.Exists(GetFullPath(file));
       }
    }
}
