using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using Microsoft.Windows.Controls.Ribbon;

namespace OkeOke.Net
{
   class ApplicationMenuItems
   {
      public ObservableCollection<RibbonCommand> Commands { get; set; }

      public static ApplicationMenuItems Instance { get; set; }

      static ApplicationMenuItems()
      {
         Instance = new ApplicationMenuItems();
      }

      public ApplicationMenuItems()
      {
         Commands = new ObservableCollection<RibbonCommand>();
         Commands.Add(AppCommands.ConfigureApp);
         Commands.Add(AppCommands.AddKTV);
         Commands.Add(AppCommands.AddMediaClip);
         Commands.Add(AppCommands.ManageDatabase);
         Commands.Add(AppCommands.CheckUpgrade);
         Commands.Add(AppCommands.Feedback);
         Commands.Add(AppCommands.About);
         Commands.Add(AppCommands.Close);
      }
   }
}
