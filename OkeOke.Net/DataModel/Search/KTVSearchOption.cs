using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.Collections.ObjectModel;
using OkeOke.Common;

namespace OkeOke.Net
{
   public class KTVSearchOption : BaseSearchOption
   {
      public ObservableCollection<KTVType> KTVTypes { get; set; }

      public ObservableCollection<KeyValuePair<string, byte>> SingerTypes { get; set; }

      public ObservableCollection<KeyValuePair<string, string>> Languages { get; set; }

      public ObservableCollection<Tag> SingerTags { get; set; }

      public Tag SelectedSingerTag
      {
         get { return _selectedSingerTag; }
         set
         {
            if (_selectedSingerTag != value)
            {
               _selectedSingerTag = value;
               _selectedSingerTags.Clear();
               if (value != null)
                  _selectedSingerTags.Add(value);
               NotifyOfPropertyChange("SelectedSingerTag");
               NotifyOfPropertyChange("SelectedSingerTags");
            }
         }
      }private Tag _selectedSingerTag;

      public List<Tag> SelectedSingerTags
      {
         get { return _selectedSingerTags; }
         set
         {
            if (_selectedSingerTags != value)
            {
               _selectedSingerTags = value;
               NotifyOfPropertyChange("SelectedSingerTags");
            }
         }
      }private List<Tag> _selectedSingerTags;

      public KTVType SelectedKTVType
      {
         get { return _selectedKTVType; }
         set
         {
            if (_selectedKTVType != value)
            {
               _selectedKTVType = value;
               NotifyOfPropertyChange("SelectedKTVType");
            }
         }
      }private KTVType _selectedKTVType;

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

      /// <summary>
      /// key is the short name of language
      /// </summary>
      public KeyValuePair<string, string>? SelectedLanguage
      {
         get { return _selectedLanguage; }
         set
         {
            if ((_selectedLanguage.HasValue != value.HasValue) ||
              (_selectedLanguage.HasValue &&
              (_selectedLanguage.Value.Key != value.Value.Key ||
              _selectedLanguage.Value.Value != value.Value.Value)))
            {
               _selectedLanguage = value;
               NotifyOfPropertyChange("SelectedLanguage");
            }
         }
      }private KeyValuePair<string, string>? _selectedLanguage;

      public Singer SelectedSinger
      {
         get { return _selectedSinger; }
         set
         {
            if (_selectedSinger != value)
            {
               _selectedSinger = value;
               NotifyOfPropertyChange("SelectedSinger");
            }
            else
            { }
         }
      }private Singer _selectedSinger;

      public KTVSearchOption()
         : base()
      {
         RefreshOptions();
      }

      public new bool IsEmptyOption()
      {
         if (!base.IsEmptyOption())
            return false;

         if (SelectedKTVType != null)
            return false;

         if (SelectedLanguage != null)
            return false;

         if (SelectedSinger != null)
            return false;

         if (SelectedSingerTags.Count > 0)
            return false;

         if (SelectedSingerType != null)
            return false;
         
         return true;
      }

      public bool IsEmptyOptionExceptSinger()
      {
         if (!base.IsEmptyOption())
            return false;

         if (SelectedKTVType != null)
            return false;

         if (SelectedLanguage != null)
            return false;
         
         if (SelectedSingerTags.Count > 0)
            return false;

         if (SelectedSingerType != null)
            return false;

         return true;
      }

      public override void RefreshOptions()
      {
         if (KTVTypes == null)
         {
            KTVTypes = new ObservableCollection<KTVType>();
            SingerTypes = new ObservableCollection<KeyValuePair<string, byte>>();
            Languages = new ObservableCollection<KeyValuePair<string, string>>();
            SelectedSingerTags = new List<Tag>();
            Tags = new ObservableCollection<Tag>();
            SingerTags = new ObservableCollection<Tag>();
         }
         else
         {
            KTVTypes.Clear();
            SingerTypes.Clear();
            Languages.Clear();
         }

         if (StaticAccessor.OkeDBAccessor != null && 
            StaticAccessor.OkeDBAccessor.Database != null)
         {
            StaticAccessor.OkeDBAccessor.Database.KTVType.OrderBy(p => p.Name).ToList().ForEach(t => KTVTypes.Add(t));
         }

         RefreshLanguages();
         RefreshTag();
         RefreshSingerTag();
         RefreshSingerTypes();
      }

      public void RefreshLanguages()
      {
         string selectedLanguage = SelectedLanguage == null ?
                  null : SelectedLanguage.Value.Key;
         Languages.Clear();
         foreach (var pair in OkeDBHelper.KTVLanguageMap)
         {
            Languages.Add(pair);
         }
         try
         {
            var p = Languages.First(pair => pair.Key == selectedLanguage);
            SelectedLanguage = p;
         }
         catch
         {
            SelectedLanguage = null;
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
               t.Type == (int)TagType.Any || t.Type == (int)TagType.KTV).OrderBy(t=>t.Name))
            {
               if (tag.OkerID == null ||
                 (StaticAccessor.OkeDBAccessor.CurrentOker != null && tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID))
                  Tags.Add(tag);
            }

            if (selectedTagID == null)
               SelectedTag = null;
            else
               SelectedTag = Tags.FirstOrDefault(t => t.ID == selectedTagID.Value);
         }         
      }

      public void RefreshSingerTag()
      {
         Guid? selectedTagID = null;
         if (SelectedSingerTag != null)
            selectedTagID = SelectedSingerTag.ID;

         SingerTags.Clear();
         if (StaticAccessor.OkeDBAccessor != null &&
            StaticAccessor.OkeDBAccessor.Database != null)
         {
            foreach (Tag tag in StaticAccessor.OkeDBAccessor.Database.Tag.Where(t =>
               t.Type == (int)TagType.Any || t.Type == (int)TagType.Singer).OrderBy(t => t.Name))
            {
               if (tag.OkerID == null ||
                  tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID)
                  SingerTags.Add(tag);
            }

            if (selectedTagID == null)
               SelectedSingerTag = null;
            else
               SelectedSingerTag = SingerTags.FirstOrDefault(t => t.ID == selectedTagID.Value);
         } string a = OkeOke.Net.Properties.Resources.N_ControlBarExtraHeight;
      }

      public override void ClearOptions()
      {
         SelectedTag = null;
         SelectedKTVType = null;
         SelectedLanguage = null;
         SelectedSinger = null;
         SelectedSingerType = null;
         SelectedSingerTag = null;
      }

      public void TriggerOptionChanges()
      {
         NotifyOfPropertyChange("SelectedKTVType");
         NotifyOfPropertyChange("SelectedLanguage");
         NotifyOfPropertyChange("SelectedSinger");
         NotifyOfPropertyChange("SelectedSingerTag");
         NotifyOfPropertyChange("SelectedSingerType");
         NotifyOfPropertyChange("SelectedTag");
      }
   }
}
