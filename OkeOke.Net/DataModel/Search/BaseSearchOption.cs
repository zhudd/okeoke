using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using OkeOke.Common.Data;

namespace OkeOke.Net
{
   public abstract class BaseSearchOption : NotifyPropertyChangedBase
   {
      public int? CachedSelectedNameLetterCount { get; set; }

      public List<string> CachedFilters { get; set; }

      public string CachedFilterString { get; set; }

      public ObservableCollection<Tag> Tags { get; set; }

      public Tag SelectedTag
      {
         get { return _selectedTag; }
         set
         {
            if (_selectedTag != value)
            {
               _selectedTag = value;
               _selectedTags.Clear();
               if (value != null)
                  _selectedTags.Add(value);
               NotifyOfPropertyChange("SelectedTag");
               //NotifyOfPropertyChange("SelectedTags");
            }
         }
      }private Tag _selectedTag;

      public List<Tag> SelectedTags
      {
         get { return _selectedTags; }
         set
         {
            if (_selectedTags != value)
            {
               _selectedTags = value;
               NotifyOfPropertyChange("SelectedTags");
            }
         }
      }private List<Tag> _selectedTags;

      public BaseSearchOption()
      {
         Tags = new ObservableCollection<Tag>();
         SelectedTags = new List<Tag>();
      }

      public bool IsEmptyOption()
      {
         if (SelectedTags.Count > 0)
            return false;

         return true;
      }

      public virtual void RefreshOptions() 
      { }

      public abstract void ClearOptions();
   }
}
