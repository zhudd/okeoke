using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   public class MyPerformanceSearchOption : BaseSearchOption
   {
      public new bool IsEmptyOption()
      {
         if (!base.IsEmptyOption())
            return false;

         return true;
      }

      public MyPerformanceSearchOption()
         : base()
      {
         RefreshOptions();
      }

      public override void RefreshOptions()
      {
         if (Tags == null)
         {
            Tags = new System.Collections.ObjectModel.ObservableCollection<Tag>();
         }

         RefreshTag();
      }

      public void RefreshTag()
      {
         Guid? selectedTagID = null;
         if (SelectedTag != null)
            selectedTagID = SelectedTag.ID;

         Tags.Clear();
         if (StaticAccessor.OkeDBAccessor != null &&
            StaticAccessor.OkeDBAccessor.Database != null)
         {
            foreach (Tag tag in StaticAccessor.OkeDBAccessor.Database.Tag.Where(t =>
               t.Type == (int)TagType.Any || t.Type == (int)TagType.MyPerformance))
            {
               if (tag.OkerID == null ||
                  tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID)
                  Tags.Add(tag);
            }
            
            if (selectedTagID == null)
               SelectedTag = null;
            else
               SelectedTag = Tags.FirstOrDefault(t => t.ID == selectedTagID.Value);
         }
      }

      public override void ClearOptions()
      {
         SelectedTag = null;
      }

      public void TriggerOptionChanges()
      {
         NotifyOfPropertyChange("SelectedTag");       
      }
   }
}
