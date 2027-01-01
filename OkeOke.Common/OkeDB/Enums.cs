using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace OkeOke.Common
{
   public enum PlayMode { Karaoke = 0, OrderedReplay, RandomReplay };

   public enum DisplayOption { None = 0, Primary, Secondary };

   public enum QuickSearchOption { MatchFromStart = 0, ExactMatch, MatchAnySubstring };

   public enum SearchType { KTVQuickSearch = 0, KTVSearchBySinger, MyPerformance, MediaClip, Singer, KTVNameSearch }

   public enum AudioChannel : int { Left = -1, Right = -2 };

   public enum SingerType { Male = 1, Female = 2, Group = 3, Other = 4, Unknown = 10 };
}
