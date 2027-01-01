using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Windows.Controls.Ribbon;
using System.Windows;

namespace OkeOke.Net
{
    /// <summary>
    /// This class holds the global commands used by the application
    /// </summary>
    public static class AppCommands
    {
        public static RibbonCommand About
        {
            get { return (RibbonCommand)Application.Current.Resources["AboutCommand"]; }
        }

        public static RibbonCommand Feedback
        {
           get { return (RibbonCommand)Application.Current.Resources["FeedbackCommand"]; }
        }

        public static RibbonCommand Close
        {
            get { return (RibbonCommand)Application.Current.Resources["CloseCommand"]; }
        }

        public static RibbonCommand AppClose
        {
            get { return (RibbonCommand)Application.Current.Resources["AppCloseCommand"]; }
        }

        public static RibbonCommand ConfigureApp
        {
            get { return (RibbonCommand)Application.Current.Resources["ConfigureAppCommand"]; }
        }

        public static RibbonCommand EnableVirtualKeyboard
        {
            get { return (RibbonCommand)Application.Current.Resources["EnableVirtualKeyboardCommand"]; }
        }

        public static RibbonCommand ManageDatabase
        {
            get { return (RibbonCommand)Application.Current.Resources["ManageDatabaseCommand"]; }
        }

        public static RibbonCommand ManageUser
        {
            get { return (RibbonCommand)Application.Current.Resources["ManageUserCommand"]; }
        }

        public static RibbonCommand AddUser
        {
            get { return (RibbonCommand)Application.Current.Resources["AddUserCommand"]; }
        }

        public static RibbonCommand EditUser
        {
            get { return (RibbonCommand)Application.Current.Resources["EditUserCommand"]; }
        }

        public static RibbonCommand Skip
        {
            get { return (RibbonCommand)Application.Current.Resources["SkipCommand"]; }
        }

        public static RibbonCommand Play
        {
            get { return (RibbonCommand)Application.Current.Resources["PlayCommand"]; }
        }

        public static RibbonCommand Pause
        {
            get { return (RibbonCommand)Application.Current.Resources["PauseCommand"]; }
        }

        public static RibbonCommand SwitchAudio
        {
            get { return (RibbonCommand)Application.Current.Resources["SwitchAudioCommand"]; }
        }

        public static RibbonCommand MoveToTop
        {
            get { return (RibbonCommand)Application.Current.Resources["MoveToTopCommand"]; }
        }

        public static RibbonCommand MoveUp
        {
            get { return (RibbonCommand)Application.Current.Resources["MoveUpCommand"]; }
        }

        public static RibbonCommand MoveDown
        {
            get { return (RibbonCommand)Application.Current.Resources["MoveDownCommand"]; }
        }

        public static RibbonCommand DeletePlayItem
        {
            get { return (RibbonCommand)Application.Current.Resources["DeletePlayItemCommand"]; }
        }

        public static RibbonCommand EnableRecord
        {
            get { return (RibbonCommand)Application.Current.Resources["EnableRecordCommand"]; }
        }

        public static RibbonCommand DisableRecord
        {
            get { return (RibbonCommand)Application.Current.Resources["DisableRecordCommand"]; }
        }

        public static RibbonCommand AddKTV
        {
            get { return (RibbonCommand)Application.Current.Resources["AddKTVCommand"]; }
        }

        public static RibbonCommand AddMediaClip
        {
            get { return (RibbonCommand)Application.Current.Resources["AddMediaClipCommand"]; }
        }

        public static RibbonCommand AddMediaToList
        {
            get { return (RibbonCommand)Application.Current.Resources["AddMediaToListCommand"]; }
        }

        public static RibbonCommand CheckUpgrade
        {
            get { return (RibbonCommand)Application.Current.Resources["CheckUpgradeCommand"]; }
        }

        public static RibbonCommand Replay
        {
            get { return (RibbonCommand)Application.Current.Resources["ReplayCommand"]; }
        }

        public static RibbonCommand AdjustEqualizer
        {
            get { return (RibbonCommand)Application.Current.Resources["AdjustEqualizerCommand"]; }
        }

        public static RibbonCommand PlayListControl
        {
           get { return (RibbonCommand)Application.Current.Resources["PlayListCommand"]; }
        }

        public static RibbonCommand AdjustVolume
        {
           get { return (RibbonCommand)Application.Current.Resources["AdjustVolumeCommand"]; }
        }

        public static RibbonCommand LockPlayList
        {
           get { return (RibbonCommand)Application.Current.Resources["LockPlayListCommand"]; }
        }

        public static RibbonCommand UnlockPlayList
        {
           get { return (RibbonCommand)Application.Current.Resources["UnlockPlayListCommand"]; }
        }

        public static RibbonCommand SearchSettingChanged
        {
           get { return (RibbonCommand)Application.Current.Resources["SearchSettingChangedCommand"]; }
        }
    }
}
