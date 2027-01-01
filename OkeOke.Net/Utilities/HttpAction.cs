using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Net
{
   public enum HttpAction
   {
      // Action
      GotoQuickSearchKTV,
      GotoSearchMedia,
      GotoSearchMyPerformance,
      GotoPlayList,

      QuickSearchKTV,
      SearchMedia,
      SearchMyPerformance,

      AddKTVToPlayList,
      AddMediaToPlayList,
      AddMyPerformanceToPlayList,
      //Arg: ID

      //PlayListControl:
      SkipCurrentItem,
      RepeatCurrentItem,
      PausePlayCurrentItem,
      SwitchAudio,
      VolumeUp,
      VolumeDown,

      MoveSelectedItemToTop,
      MoveSelectedItemUp,
      MoveSelectedItemDown,
      DeleteSelectedItem,
      //Arg: ID
   }
}
