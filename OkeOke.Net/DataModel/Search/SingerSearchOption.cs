using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   public class SingerSearchOption : BaseSearchOption
   {
      public ObservableCollection<KeyValuePair<string, byte>> SingerTypes { get; set; }

      public KeyValuePair<string, byte>? SelectedSingerType
      {
         get { return _selectedSingerType; }
         set
         {
            if ((_selectedSingerType.HasValue != value.HasValue) ||
               (_selectedSingerType.HasValue &&
               (_selectedSingerType.Value.Key != value.Value.Key ||
               _selectedSingerType.Value.Value != value.Value.Value)))
            {
               _selectedSingerType = value;
               NotifyOfPropertyChange("SelectedSingerType");
            }
         }
      }private KeyValuePair<string, byte>? _selectedSingerType;

      public SingerSearchOption()
         : base()
      {
         RefreshOptions();
      }

      public new bool IsEmptyOption()
      {
         if (!base.IsEmptyOption())
            return false;

         if (SelectedTags.Count > 0)
            return false;

         if (SelectedSingerType != null)
            return false;

         return true;
      }

      public override void RefreshOptions()
      {
         if (SingerTypes == null)
         {
            SingerTypes = new ObservableCollection<KeyValuePair<string, byte>>();
         }

         RefreshSingerTag();

         RefreshSingerTypes();
      }

      public void RefreshSingerTag()
      {
         Guid? selectedTagID = null;
         if (SelectedTag != null)
            selectedTagID = SelectedTag.ID;

         Tags.Clear();
         if (StaticAccessor.OkeDBAccessor != null &&
            StaticAccessor.OkeDBAccessor.Database != null)
         {
            foreach (Tag tag in StaticAccessor.OkeDBAccessor.Database.Tag.Where(t =>
               t.Type == (int)TagType.Any || t.Type == (int)TagType.Singer).OrderBy(t => t.Name))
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

      public void RefreshSingerTypes()
      {
         byte selectedSingerType = SelectedSingerType == null ?
                  (byte)0 : SelectedSingerType.Value.Value;
         SingerTypes.Clear();
         foreach (var pair in OkeDBHelper.SingerTypes)
         {
            SingerTypes.Add(pair);
         }
         try
         {
            var p = SingerTypes.First(pair => pair.Value == selectedSingerType);
            SelectedSingerType = p;
         }
         catch { SelectedSingerType = null; }
      }

      public override void ClearOptions()
      {
         SelectedSingerType = null;
         SelectedTag = null;
      }

      public void TriggerOptionChanges()
      {
         NotifyOfPropertyChange("SelectedSingerType");
         NotifyOfPropertyChange("SelectedTag");
      }
   }
}
