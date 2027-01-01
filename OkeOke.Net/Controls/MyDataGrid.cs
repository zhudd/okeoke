using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Windows.Automation.Peers;

namespace OkeOke.Net.Controls
{
   public class MyDataGrid : DataGrid
   {
      protected override AutomationPeer OnCreateAutomationPeer()
      {
         return null;
      }
   }
}

