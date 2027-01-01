using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.IO;
using System.Windows.Input;
using System.Windows;

namespace OkeOke.Net.Utilities
{
   [DataContract]
   public enum ShortcutAction
   {
      //window control
      [EnumMember]
      ShowShortCutConfig = 0,
      [EnumMember]
      ShowHideMainWindow,
      [EnumMember]
      MaximizePlayer,

      [EnumMember]
      Tab,
      [EnumMember]
      Enter,

      [EnumMember]
      ArrowUp,
      [EnumMember]
      ArrowDown,
      [EnumMember]
      ArrowLeft,
      [EnumMember]
      ArrowRight,

      [EnumMember]
      PageDown,
      [EnumMember]
      PageUp,

      //12
      //search panel selection
      [EnumMember]
      QuickSearchKTV,
      [EnumMember]
      AdvancedSearchKTV_Singer,
      [EnumMember]
      AdvancedSearchKTV_Song,
      [EnumMember]
      QuickSearchMediaClip,
      [EnumMember]
      QuickSearchMyPerformance,
      
      //17
      // play control
      [EnumMember]
      SkipCurrent,
      [EnumMember]
      ReplayCurrent,
      [EnumMember]
      SwitchAudio,
      [EnumMember]
      PausePlayCurrent,
      //21
      [EnumMember]
      MuteOnOff,
      [EnumMember]
      VolumeUp,
      [EnumMember]
      VolumeDown,
      [EnumMember]
      Forward10Seconds,
      [EnumMember]
      Backword10Seconds,

      [EnumMember]
      PitchUp,
      [EnumMember]
      PitchDown,

      //27
      [EnumMember]
      GoToPlayList,
      [EnumMember]
      AddSelectedItemToPlayList,
      [EnumMember]
      PlayItem_MoveUp,
      [EnumMember]
      PlayItem_MoveDown,
      [EnumMember]
      PlayItem_MoveToTop,

      [EnumMember]
      LockPlayList,

      [EnumMember]
      UnlockPlayList,

      [EnumMember]
      EnableRecorder,
      [EnumMember]
      DisableRecorder,

      [EnumMember]
      PlayItem_Remove,
      [EnumMember]
      PlayItem_RemoveAll,
   }
    
#if !SILVERLIGHT
   [DataContract]
   public class Shortcuts
   {
      [DataMember]
      public static Dictionary<Key, ShortcutAction> Actions { get { return _config.Actions; } }

      //set from ConfigShortcutWindow ctor
      public static Dictionary<ShortcutAction, string> LocalizedShortcutNames { get; set; }

      static ShortcutsConfig _config;

      static Shortcuts()
      {         
         if(!_Load())
            LoadDefault();
      }

      public static void LoadDefault()
      {
         try
         {
            _config = new ShortcutsConfig();
            _config.Actions = new Dictionary<Key, ShortcutAction>();

            Actions.Add(Key.F1, ShortcutAction.ShowShortCutConfig);
            Actions.Add(Key.H, ShortcutAction.ShowHideMainWindow);
            Actions.Add(Key.Z, ShortcutAction.MaximizePlayer);

            Actions.Add(Key.F2, ShortcutAction.Tab);
            Actions.Add(Key.Enter, ShortcutAction.Enter);

            Actions.Add(Key.Up, ShortcutAction.ArrowUp);
            Actions.Add(Key.Down, ShortcutAction.ArrowDown);
            Actions.Add(Key.Left, ShortcutAction.ArrowLeft);
            Actions.Add(Key.Right, ShortcutAction.ArrowRight);

            Actions.Add(Key.PageDown, ShortcutAction.PageDown);
            Actions.Add(Key.PageUp, ShortcutAction.PageUp);

            Actions.Add(Key.F, ShortcutAction.QuickSearchKTV);
            Actions.Add(Key.S, ShortcutAction.AdvancedSearchKTV_Singer);
            Actions.Add(Key.O, ShortcutAction.AdvancedSearchKTV_Song);
            Actions.Add(Key.M, ShortcutAction.QuickSearchMediaClip);
            Actions.Add(Key.P, ShortcutAction.QuickSearchMyPerformance);

            Actions.Add(Key.N, ShortcutAction.SkipCurrent);
            Actions.Add(Key.R, ShortcutAction.ReplayCurrent);
            Actions.Add(Key.A, ShortcutAction.SwitchAudio);
            Actions.Add(Key.Space, ShortcutAction.PausePlayCurrent);

            Actions.Add(Key.V, ShortcutAction.MuteOnOff);
            Actions.Add(Key.VolumeUp, ShortcutAction.VolumeUp);
            Actions.Add(Key.VolumeDown, ShortcutAction.VolumeDown);
            Actions.Add(Key.Multiply, ShortcutAction.Forward10Seconds);
            Actions.Add(Key.Divide, ShortcutAction.Backword10Seconds);

            Actions.Add(Key.L, ShortcutAction.AddSelectedItemToPlayList);
            Actions.Add(Key.Q, ShortcutAction.PlayItem_MoveUp);
            Actions.Add(Key.W, ShortcutAction.PlayItem_MoveDown);

            Actions.Add(Key.Y, ShortcutAction.PitchUp);
            Actions.Add(Key.U, ShortcutAction.PitchDown);

            Actions.Add(Key.J, ShortcutAction.GoToPlayList);
            Actions.Add(Key.K, ShortcutAction.AddSelectedItemToPlayList);
            Actions.Add(Key.E, ShortcutAction.PlayItem_MoveUp);
            Actions.Add(Key.D, ShortcutAction.PlayItem_MoveDown);
            Actions.Add(Key.T, ShortcutAction.PlayItem_MoveToTop);

            _config.Actions = Actions;

            Save();
         }
         catch 
         { }
      }

      private static bool _Load()
      {
         try
         {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "Shortcuts.xml"));
            if (File.Exists(file))
            {
               using (FileStream fstream = new FileStream(file, FileMode.Open, FileAccess.Read))
               {
                  List<Type> knowTypes = new List<Type>();
                  knowTypes.Add(typeof(ShortcutAction));
                  knowTypes.Add(typeof(Key));
                  knowTypes.Add(typeof(Dictionary<Key, ShortcutAction>));
                  DataContractSerializer serializer = new DataContractSerializer(typeof(ShortcutsConfig), knowTypes);
                  _config = serializer.ReadObject(fstream) as ShortcutsConfig;
               }

               return true;
            }
            else
            {
               return false;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return false;
         }
      }

      public static void Save()
      {
         try
         {
            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "Shortcuts.xml"));
            using (FileStream fstream = new FileStream(file, FileMode.Create, FileAccess.Write))
            {
               List<Type> knowTypes = new List<Type>();
               knowTypes.Add(typeof(ShortcutAction));
               knowTypes.Add(typeof(Key));
               knowTypes.Add(typeof(Dictionary<Key, ShortcutAction>));
               DataContractSerializer serializer = new DataContractSerializer(typeof(ShortcutsConfig), knowTypes);
               serializer.WriteObject(fstream, _config);
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return;
         }
      }

     /// <summary>
     /// 
     /// </summary>
     /// <param name="key"></param>
     /// <param name="shortcutName"></param>
      /// <param name="replacedAction">new key assignment if any existing one is replaced</param>
     /// <returns></returns>
      public static Boolean UpdateShortcut(Key key, string shortcutName, out KeyValuePair<Key, ShortcutAction>?  replacedKeyAction)
      {
         replacedKeyAction = null;
         ShortcutAction action;
         try
         {
            action = (ShortcutAction)Enum.Parse(typeof(ShortcutAction), shortcutName, true);

            if (Actions.ContainsKey(key) &&
               Actions[key] == action)
               return false;

            Key currentKey = Actions.Keys.First(k=>Actions[k] == action);

            if (Actions.ContainsKey(key) && 
               Actions[key] != action)
            {
               ShortcutAction replacedAction = Actions[key];
               MessageBoxResult result = MessageBox.Show(
                  string.Format(Properties.Resources.P_ShortcutKeyUsedWarning, LocalizedShortcutNames[replacedAction], LocalizedShortcutNames[replacedAction]),
                  Properties.Resources.N_ShortcutKeyUsed, MessageBoxButton.YesNo, MessageBoxImage.Question);
               if (result == MessageBoxResult.No)
               {
                  return false;
               }
                             
               Key replaceKey = Key.None;
               foreach (Key randomKey in Enum.GetValues(typeof(Key)))
               {
                  if (randomKey == Key.None)
                     continue;

                  if (!Actions.ContainsKey(randomKey))
                  {
                     replaceKey = randomKey;
                     break;
                  }
               }
               Actions.Remove(key);
               Actions.Add(replaceKey, replacedAction);
               replacedKeyAction = new KeyValuePair<Key, ShortcutAction>(replaceKey, replacedAction);
            }

            Actions.Remove(currentKey);
            Actions.Add(key, action);

            return true;
         }
         catch(Exception ex)
         {
            LocalLog.WriteMessage(ex);
         };

         return false;
      }
   }

   [DataContract] 
   public class ShortcutsConfig
   {
      [DataMember]
      public Dictionary<Key, ShortcutAction> Actions { get; set; }
   }
#endif
}

