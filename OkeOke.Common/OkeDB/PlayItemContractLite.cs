using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using OkeOke.Common;
using System.ComponentModel;
using System.Runtime.Serialization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Windows.Threading;
using System.Threading;
using System.Windows;

namespace OkeOke.Net
{
   [DataContract]
   public class PlayItemContractLite
   {
      [DataMember]
      public Guid ID { get; set; }

      [DataMember]
      public string SingerName { get; set; } 

      [DataMember]
      public string Name { get; set; } 

      [DataMember]
      public double Duration { get; set; } 

      [DataMember]
      public bool IsPlaying { get; set; } 

      /// <summary>
      /// Is current playing
      /// </summary>
      [DataMember]
      public bool IsCurrent {get; set;}

      public PlayItemContractLite(PlayItemContract contract)
      {
         ID = contract.ID;
         Name = contract.Name;
         Duration = contract.Duration;
         IsPlaying = contract.IsPlaying;
         SingerName = contract.KTV != null ? contract.KTV.SingerName : null;
      }
   }
}
