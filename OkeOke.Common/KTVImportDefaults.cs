using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Common
{
   [DataContract]
   public class DefaultKTVSetting
   {
      [DataMember]
      public int AccAid { get; set; }

      [DataMember]
      public int OrgAid { get; set; }

      [DataMember]
      public string Language { get; set; }

      [DataMember]
      public Guid? Type { get; set; }

      public DefaultKTVSetting()
      {
         AccAid = (int)AudioChannel.Left;
         OrgAid = (int)AudioChannel.Right;
         Language = "zh-cn";
         Type = null;
      }
   }
}
