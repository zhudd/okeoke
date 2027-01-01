using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;

namespace OkeOke.Common
{
    public abstract class ImporterBase : IImporter
    {
       public event EventHandler<MessageEventArgs> NewMessage;

        public abstract string Name { get; }

        public bool Initialized { get; protected set; }

        public bool IsTraditionalChinese { get; set; }

        public bool InitializationSucceed { get; protected set; }

        public OkeDBAccessor OkeDBAccessor { get; set; }

        public string PluginFolder { get; set; }

        public virtual bool FolderReprocessRequired { get; protected set; }

       /// <summary>
       /// Flag used to indicate that the plugin does not need to search local file first, e.g. newage db plugin
       /// </summary>
        public virtual bool FileSearchNotRequired { get; protected set; }

        public bool IgnoreFileExistedCheck { get; protected set; }

        public virtual List<string> ReprocessFolder(List<Folder> folders)
        {
            return null;
        }

        public ImporterBase()
        {
            Initialized = false;
            InitializationSucceed = false;
            IsTraditionalChinese = false;
            IgnoreFileExistedCheck = false;
        }

        public virtual void Initialize()
        {
            if (Initialized)
                return;
            Initialized = true;

            try 
            {
                Initializing();
                InitializationSucceed = true;
            }
            catch 
            {
                InitializationSucceed = false;
                throw;
            }
        }

        public virtual void Configure()
        {
        }

        protected abstract void Initializing();

        public abstract bool AddFile(string file, KTV ktv, out List<KTV> addedKTVs, out List<Singer> addedSingers, out List<KTVTag> addedKTVTaggings);

        public abstract void StartBatchImport();

        protected virtual void OnNewMessage(MessageEventArgs e)
        {
           if (NewMessage != null)
              NewMessage(this, e);
        }

    }
}
