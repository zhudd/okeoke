using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   public class SelectedSingerSearchOption
   {
      public byte? SelectedSingerType;

      public SelectedSingerSearchOption(SingerSearchOption option, out string summary)
      {
         summary = null;
         if (option.SelectedSingerType == null)
            SelectedSingerType = null;
         else
         {
            SelectedSingerType = option.SelectedSingerType.Value.Value;
            summary = string.Format("{0}:{1} ", Properties.Resources.N_SingerType, option.SelectedSingerType.Value.Key);
         }
      }

      public void Restore(SingerSearchOption option)
      {
         if (SelectedSingerType == null)
            option.SelectedSingerType = null;
         else
            option.SelectedSingerType = option.SingerTypes.FirstOrDefault(t => t.Value == SelectedSingerType.Value);
      }

      public override bool Equals(object obj)
      {
         SelectedSingerSearchOption compared = obj as SelectedSingerSearchOption;
         if (compared == null)
            return false;

         if (this.SelectedSingerType != compared.SelectedSingerType)
            return false;

         return true;
      }
   }
}
