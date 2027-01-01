using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Serialization;
using System.IO;
using System.Reflection;
using System.Globalization;

namespace OkeOke.SDK
{
    public enum PlayMode { Karaoke = 0, OrderedReplay, RandomReplay };

    public enum DisplayOption { None = 0, Primary, Secondary };

    [Serializable]
    public class Configuration
    {
        public event EventHandler VKeyboardVisibilityChanged;

        public event EventHandler ShowMediaClipSelectionChanged;

        public event EventHandler ShowMyPerformanceSelectionChanged;

        public event EventHandler PlayModeChanged;

        [XmlIgnore]
        public string Version;
        
        //[XmlAttribute]
        //public PlayMode PlayMode { get; set; }

        public PlayMode PlayMode 
        {
            get { return _playMode; }
            set
            {
                _playMode = value;
                OnPlayModeChanged();
            }
        }private PlayMode _playMode;

        [XmlAttribute]
        public string CultureInfo { get; set; }

        [XmlAttribute]
        public string MyDatabaseLocation { get; set; }

        [XmlAttribute]
        public string MasterDatabaseLocation { get; set; }

        [XmlAttribute]
        public bool ShowUncopiedKTV { get; set; }

        [XmlAttribute]
        public string SelectedPlayer { get; set; }

        [XmlArrayItem]
        public List<Folder> KTVFolders;

        [XmlArrayItem]
        public List<string> MediaFileExtensions;

        [XmlAttribute]
        public string RecordedKTVFolder { get; set; }

        [XmlAttribute]
        public Guid DefaultOkerID { get; set; }

        [XmlAttribute]
        public bool IsFullScreen { get; set; }

        [XmlAttribute]
        public bool EnableVirtualKeyboard { get; set; }

        [XmlAttribute]
        public bool ShowMediaClipSelection { get; set; }

        [XmlAttribute]
        public bool ShowMyPerformanceSelection { get; set; }

        /// <summary>
        /// Monitor DisplayName of which to maximize the player automatically, set the value to DisplayOption.None to disable the auto-max function
        /// </summary>
        [XmlAttribute]
        public DisplayOption AutoMaxPlayer { get; set; }

        /// <summary>
        /// use path like "\abc.mpg", instead of "d:\abc.mpg". useful for portable device
        /// </summary>
        [XmlAttribute]
        public bool HideDiskName { get; set; }

        /// <summary>
        /// Automatically disable MIC if not recording
        /// </summary>
        [XmlAttribute]
        public bool AutoDisableMIC { get; set; }

        public Configuration()
        {
        }

        public static Configuration GetConfigs()
        {
            string configFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,  OkeOke.SDK.Properties.Resources.N_ConfigFile);
            if (!File.Exists(configFile))
                throw (new FileNotFoundException("No local configuration file found"));
            else
            {
                return Configuration.GetConfigs(configFile);
            }
        }

        public static Configuration GetConfigs(string configFile)
        {
            Configuration configs = null;
            try
            {
                XmlSerializer ConfigsSerializer = new XmlSerializer(typeof(Configuration));
                TextReader reader = new StreamReader(configFile);

                configs = (Configuration)ConfigsSerializer.Deserialize(reader);

                reader.Close();
            }
            catch (Exception ex)
            {
                ExceptionHandler.HandleException(ex);
                throw;
            }
            return configs;
        }

        public void LoadDefaultSetting()
        {
            PlayMode = PlayMode.Karaoke;

            KTVFolders = new List<Folder>();
            
            SelectedPlayer = @"MPlayer\MPlayer.exe";

            MyDatabaseLocation = @"data\MyOkeDB.sdf";
            MasterDatabaseLocation = @"data\MasterOkeDB.sdf";

            MediaFileExtensions = new List<string>();
            MediaFileExtensions.Add("mpg");
            MediaFileExtensions.Add("avi");
            MediaFileExtensions.Add("rmvb");
            MediaFileExtensions.Add("rm");

            ShowUncopiedKTV = false;

            EnableVirtualKeyboard = true;

            DefaultOkerID = Guid.Empty;

            CultureInfo = "en";

            //do not fullscreen at playback start up
            AutoMaxPlayer = DisplayOption.None;

            AutoDisableMIC = false;

            ShowMediaClipSelection = true;

            ShowMyPerformanceSelection = true;
        }

        public void Save()
        {
            try
            {
                TextWriter writer = new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, OkeOke.SDK.Properties.Resources.N_ConfigFile));
                XmlSerializer configsSerializer = new XmlSerializer(typeof(Configuration));
                configsSerializer.Serialize(writer, this);
                writer.Close();
            }
            catch (Exception ex)
            {
                ExceptionHandler.HandleException(ex);
            }
        }

        public void OnShowMediaClipSelectionChanged()
        {
            if (ShowMediaClipSelectionChanged != null)
                ShowMediaClipSelectionChanged(this, null);
        }

        public void OnShowMyPerformanceSelectionChanged()
        {
            if (ShowMyPerformanceSelectionChanged != null)
                ShowMyPerformanceSelectionChanged(this, null);
        }

        public void OnVKeyboardVisibilityChanged()
        {
            if (VKeyboardVisibilityChanged != null)
                VKeyboardVisibilityChanged(this, null);
        }

        public void OnPlayModeChanged()
        {
            if (PlayModeChanged != null)
                PlayModeChanged(this, null);
        }
    }

    [Serializable]
    public class Folder
    {
        [XmlAttribute]
        public string Path { get; set; }

        [XmlAttribute]
        public bool SubFolderIncluded { get; set; }

        public Folder()
        { }
    }

}
