using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace OkeOke.SDK.Utilities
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
            SortedList<string, Folder> lowercaseFolders = new SortedList<string, Folder>();
            List<Folder> filteredFolders = new List<Folder>();
            foreach (Folder folder in folders)
            {
                string lowercasePath = folder.Path.ToLower();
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
                    !lowercaseFolders.Keys[i].StartsWith(lowercaseFolders.Keys[i - 1]))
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
                        if (subfolder.ToLower().Contains("system vloume information"))
                            continue;

                        try
                        {
                            files.AddRange(System.IO.Directory.GetFiles(subfolder, "*.*", System.IO.SearchOption.AllDirectories));
                        }
                        catch { }
                    }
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

            
            List<string> matchedFiles = new List<string>();

            if (extensions != null && extensions.Count > 0)
            {
                foreach (string f in files)
                {
                    if (extensions.Contains(System.IO.Path.GetExtension(f).ToLower()))
                    {
                        matchedFiles.Add(f);
                    }
                }
            }
            else
            {
                matchedFiles = files;
            }
            return matchedFiles;
        }
    }
}
