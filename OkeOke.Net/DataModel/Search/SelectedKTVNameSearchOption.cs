using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.Collections.ObjectModel;
using OkeOke.Common;

namespace OkeOke.Net
{
   public class SelectedKTVNameSearchOption
   {
      public Guid? SelectedSingerTagID;

      public Guid? SelectedKTVTypeID;

      public byte? SelectedSingerType;

      public string SelectedLanguage;

      public Guid? SelectedSingerID;

      public SelectedKTVNameSearchOption(KTVSearchOption option, out string summary)
      {
         summary = null;
         StringBuilder summaryBuilder = new StringBuilder();

         if (option.SelectedSingerTag == null)
            SelectedSingerTagID = null;
         else
         {
            SelectedSingerTagID = option.SelectedSingerTag.ID;
            summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_SingerTag, option.SelectedSingerTag.Name);
         }

         if (option.SelectedKTVType == null)
            SelectedKTVTypeID = null;
         else
         {
            SelectedKTVTypeID = option.SelectedKTVType.ID;
            summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_KTVType, option.SelectedKTVType.Name);
         }

         if (option.SelectedSingerType == null)
            SelectedSingerType = null;
         else
         {
            SelectedSingerType = option.SelectedSingerType.Value.Value;
            summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_SingerType, option.SelectedSingerType.Value.Key);
         }

         SelectedLanguage = option.SelectedLanguage == null ? null : option.SelectedLanguage.Value.Key;
         if(!string.IsNullOrEmpty(SelectedLanguage))
         {
            summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Language, option.SelectedLanguage.Value.Value);
         }

         if (option.SelectedSinger == null)
            SelectedSingerID = null;
         else
         {
            SelectedSingerID = option.SelectedSinger.ID;
            summaryBuilder.AppendFormat("{0}:{1} ", Properties.Resources.N_Singer, option.SelectedSinger.Name);
         }

         if (summaryBuilder.Length > 0)
            summary = summaryBuilder.ToString();
      }

      public void Restore(KTVNameSearchOption option)
      {
         option.SelectedSingerTag = SelectedSingerTagID == null? null:
            StaticAccessor.OkeDBAccessor.Database.Tag.FirstOrDefault(t=>t.ID == SelectedSingerTagID.Value);

         option.SelectedKTVType = SelectedKTVTypeID == null ? null :
            StaticAccessor.OkeDBAccessor.Database.KTVType.FirstOrDefault(t => t.ID == SelectedKTVTypeID.Value);

         if (SelectedSingerType == null)
            option.SelectedSingerType = null;
         else
            option.SelectedSingerType = option.SingerTypes.FirstOrDefault(t => t.Value == SelectedSingerType.Value);

         if (SelectedLanguage == null)
            option.SelectedLanguage = null;
         else
            option.SelectedLanguage = option.Languages.FirstOrDefault(l => l.Key == SelectedLanguage);
         if (option.SelectedLanguage != null && option.SelectedLanguage.Value.Key == null)
            option.SelectedLanguage = null;


         option.SelectedSinger = SelectedSingerID == null ? null :
            StaticAccessor.OkeDBAccessor.FindSingerByID(StaticAccessor.OkeDBAccessor.Database, SelectedSingerID.Value);
      }

      public override bool Equals(object obj)
      {
         SelectedKTVSearchOption compared = obj as SelectedKTVSearchOption;
         if (compared == null)
            return false;

         if (this.SelectedSingerType != compared.SelectedSingerType ||
            this.SelectedKTVTypeID != compared.SelectedKTVTypeID ||
            this.SelectedLanguage != compared.SelectedLanguage ||
            this.SelectedSingerID != compared.SelectedSingerID ||
            this.SelectedSingerTagID != compared.SelectedSingerTagID)
            return false;

         return true;
      }
   }
}
