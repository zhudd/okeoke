using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;

namespace OkeOke.Net
{
   class SearchTypeChangedEventArgs : EventArgs
   {
      public SearchType PreviousSearchType { get; set; }

      public SearchType CurrentSearchType { get; set; }
   }
}
