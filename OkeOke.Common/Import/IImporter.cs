using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;

namespace OkeOke.Common
{
    public interface IImporter
    {
        OkeDBAccessor OkeDBAccessor { get; set; }

        bool Initialized { get; }

        bool IsTraditionalChinese { get; set; }

        bool InitializationSucceed { get; }

        string Name { get; }

        string PluginFolder { get; set; }

        void Initialize();

        void Configure();

        bool FolderReprocessRequired { get; }

        bool FileSearchNotRequired { get; }

        bool IgnoreFileExistedCheck { get; }

        List<string> ReprocessFolder(List<Folder> folders);

        bool AddFile(string file, KTV ktv, out List<KTV> addedKTVs, out List<Singer> addedSingers, out List<KTVTag> addedKTVTaggings);

        void StartBatchImport();

        event EventHandler<MessageEventArgs> NewMessage;

    }

    public class MessageEventArgs : EventArgs
    {
       public string Message { get; private set; }
       
       public MessageEventArgs(string message)
       {
          Message = message;
       }

    } 
}
