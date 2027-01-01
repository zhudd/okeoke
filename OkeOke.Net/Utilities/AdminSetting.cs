using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.IO;

namespace OkeOke.Net
{
   [DataContract]
   public class AdminSetting
   {
      public static AdminSetting Instance;

      private static string SettingFile;

      #region properties
      /// <summary>
      /// Commercial Mode will disable any action to resize window, also certain functions will be disabled
      /// </summary>
      [DataMember]
      public bool IsCommercialMode { get; set; }

      /// <summary>
      /// Text information to be displayed in the title bar
      /// </summary>
      [DataMember]
      public List<string> TitleStrings{ get; set; }

      public string Title
      {
         get
         {
            if (TitleStrings == null || TitleStrings.Count == 0)
               return null;
            else
               return TitleStrings[0];
         }
         set 
         {
            TitleStrings = new List<string>();
            TitleStrings.Add(value);
         }
      }

      /// <summary>
      /// Secret code to exit the program by typing in search box
      /// </summary>
      [DataMember]
      public string SecretExitCode { get; set; }

      /// <summary>
      /// Secret code to open config by typing in search box
      /// </summary>
      [DataMember]
      public string SecretConfigurationCode { get; set; }

      /// <summary>
      /// Secret code to open file browser
      /// </summary>
      [DataMember]
      public string SecretFileBrowserCode { get; set; }

      /// <summary>
      /// Time interval in seconds for title to be rotated in the title bar
      /// </summary>
      [DataMember]
      public int TitleUpdateInterval { get; set; }

      /// <summary>
      /// Index of screen that hosts player, 0 or 1 (default)
      /// </summary>
      [DataMember]
      public int PlayerScreen { get; set; }

      /// <summary>
      /// Registration Code, with out this, player only plays 1min
      /// </summary>
      [DataMember]
      public Guid RegistrationCode { get; set; }

      [DataMember]
      public List<string> Folders { get; set; }

      [DataMember]
      public List<string> BackupSongDisks { get; set; }
      #endregion

      #region ctor
      static AdminSetting()
      {
         SettingFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "AdminSettings.xml"));
         Instance = Read();
         if (Instance == null)
         {
            Instance = new AdminSetting();
            Save();
         }

         if (string.IsNullOrEmpty(Instance.SecretFileBrowserCode))
         {
            Instance.SecretFileBrowserCode = "!f";
            Save();
         }

         if (Instance.Folders == null)
         {
            Instance.Folders = new List<string>();
            Save();
         }

         if (Instance.BackupSongDisks == null)
         {
            Instance.BackupSongDisks = new List<string>();
            Save();
         }
      }

      public AdminSetting()
      {
         LoadDefault();
      }
      #endregion

      #region methods
      private void LoadDefault()
      {
         IsCommercialMode = false;
         TitleStrings = new List<string>();
         TitleStrings.Add(@"Create your own headline!");
         TitleUpdateInterval = 30;

         PlayerScreen = 1;

         SecretExitCode = "!q";
         SecretConfigurationCode = "!s";
         SecretFileBrowserCode = "!f";

         BackupSongDisks = new List<string>();
      }

      public static AdminSetting Read()
      {
         try
         {
            if (!File.Exists(SettingFile))
               return null;

            DataContractSerializer serializer = new DataContractSerializer(typeof(AdminSetting));

            using (StreamReader reader = new StreamReader(SettingFile))
            {
               return serializer.ReadObject(reader.BaseStream) as AdminSetting;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }

      public static void Save()
      {
         try
         {
            DataContractSerializer serializer = new DataContractSerializer(typeof(AdminSetting));

            using (StreamWriter writer = new StreamWriter(SettingFile))
            {
               serializer.WriteObject(writer.BaseStream, Instance);
            }
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }
      #endregion


   }
}
