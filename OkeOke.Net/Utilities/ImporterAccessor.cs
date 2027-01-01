using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Reflection;
using OkeOke.Common;

namespace OkeOke.Net
{
    public class ImporterAccessor
    {
        public static List<IImporter> Importers { get; private set; }

        static ImporterAccessor()
        {
           try
           {
              Importers = new List<IImporter>();

              IImporter importer = new OkeOke.Import.NamePatternImporter() as IImporter;
              importer.PluginFolder = string.Empty;
              importer.OkeDBAccessor = StaticAccessor.OkeDBAccessor;
              Importers.Add(importer);

              string[] pluginFolders;
              try
              {
                 pluginFolders = Directory.GetDirectories(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Plugins\Importers"));
              }
              catch
              {
                 return;
              }

              if (pluginFolders != null && pluginFolders.Length > 0)
              {
                 foreach (string pluginFolder in pluginFolders)
                 {
                    bool pluginFound = false;

                    string[] dlls = Directory.GetFiles(pluginFolder, "OkeOke.Import.*.dll");

                    foreach (string dll in dlls)
                    {
                       try
                       {
                          Assembly plugin = Assembly.LoadFile(dll);

                          foreach (Type type in plugin.GetTypes())
                          {
                             if (type.GetInterface("OkeOke.Common.IImporter") != null)
                             {
                                importer = plugin.CreateInstance(type.FullName) as IImporter;
                                importer.PluginFolder = pluginFolder;
                                importer.OkeDBAccessor = StaticAccessor.OkeDBAccessor;
                                Importers.Add(importer);

                                pluginFound = true;
                                break;
                             }
                          }

                          if (pluginFound)
                             break;
                       }
                       catch(Exception ex)
                       {
                          LocalLog.WriteMessage(dll);
                          LocalLog.WriteMessage(ex);
                          if (ex is ReflectionTypeLoadException)
                          {
                             foreach (Exception e in (ex as ReflectionTypeLoadException).LoaderExceptions)
                                LocalLog.WriteMessage(e);
                          }
                       }
                    }
                 }
              }
           }
           catch (Exception ex)
           {
              ExceptionHandler.HandleException(ex);
           }
        }
    }
}
