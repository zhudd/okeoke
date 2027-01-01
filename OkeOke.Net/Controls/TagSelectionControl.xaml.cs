using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using OkeOke.Common.Data;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for TagSelectionControl.xaml
    /// </summary>
    public partial class TagSelectionControl : UserControl
    {
        public event EventHandler SearchOptionChanged;

        public ObservableCollection<Tag> SelectedTags { get; set; }

        public bool AllowSingerTag { get; set; }
        public bool AllowKTVTag { get; set; }
        public bool AllowMediaClipTag { get; set; }
        public bool AllowMyPerformanceTag { get; set; }

        //public static OkeDBAccessor OkeDBAccessor;
        public OkeDBAccessor OkeDBAccessor
        {
            get { return _okeDBAccessor; }
            set 
            {
                _okeDBAccessor = value;
                OkeDBAccessor.TagChanged += new EventHandler(OkeDBAccessor_TagChanged);
            }
        }private OkeDBAccessor _okeDBAccessor;

        public TagSelectionControl()
        {
            InitializeComponent();

            SelectedTags = new ObservableCollection<Tag>();

            Binding binding = new Binding();
            binding.Source = SelectedTags;
            lbxTags.SetBinding(ListBox.ItemsSourceProperty, binding);
//            OkeDBAccessor.TagChanged += new TagChangedHandler(OkeDBAccessor_TagChanged);
            
        }

        void OkeDBAccessor_TagChanged(object sender, EventArgs e)
        {
            _PopulateMenuItems();
        }

        private void _PopulateMenuItems()
        {
            miAddTag.Items.Clear();

            bool addGroupItem = ((AllowSingerTag ? 1 : 0) +
                (AllowKTVTag ? 1 : 0) +
                (AllowMediaClipTag ? 1 : 0) +
                (AllowMyPerformanceTag ? 1 : 0)) > 1;

            if (AllowSingerTag)
            {
                if (addGroupItem)
                {
                    MenuItem menuItem = new MenuItem();
                    menuItem.Header = Properties.Resources.N_SingerTag;
                    miAddTag.Items.Add(menuItem);
                    _PopulateTags(menuItem.Items, TagType.Singer);
                }
                else
                {
                    _PopulateTags(miAddTag.Items, TagType.Singer);
                }
            }

            if (AllowKTVTag)
            {
                if (addGroupItem)
                {
                    MenuItem menuItem = new MenuItem();
                    menuItem.Header = Properties.Resources.N_KTVTag;
                    miAddTag.Items.Add(menuItem);
                    _PopulateTags(menuItem.Items, TagType.KTV);
                }
                else
                {
                    _PopulateTags(miAddTag.Items, TagType.KTV);
                }
            }

            if (AllowMediaClipTag)
            {
                if (addGroupItem)
                {
                    MenuItem menuItem = new MenuItem();
                    menuItem.Header = Properties.Resources.N_MediaClipTag;
                    miAddTag.Items.Add(menuItem);
                    _PopulateTags(menuItem.Items, TagType.MediaClip);
                }
                else
                {
                    _PopulateTags(miAddTag.Items, TagType.MediaClip);
                }
            }

            if (AllowMyPerformanceTag)
            {
                if (addGroupItem)
                {
                    MenuItem menuItem = new MenuItem();
                    menuItem.Header = Properties.Resources.N_MyPerformanceTag;
                    miAddTag.Items.Add(menuItem);
                    _PopulateTags(menuItem.Items, TagType.MyPerformance);
                }
                else
                {
                    _PopulateTags(miAddTag.Items, TagType.MyPerformance);
                }
            }
        }

        private void _PopulateTags(ItemCollection items, TagType tagType)
        {
           if (OkeDBAccessor.Database == null)
              return;

            var shownTags = from tag in SelectedTags
                            where tag.Type == (int)tagType
                            select tag;
            var allTags = (from tag in OkeDBAccessor.Database.Tag
                          where (tag.Oker == OkeDBAccessor.CurrentOker || tag.OkerID == null)
                            && (tag.Type == (int)tagType || tag.Type == (int)TagType.Any)
                          orderby tag.Name
                          select tag).ToList();
            var tags = allTags.Except(shownTags);
            foreach (Tag tag in tags)
            {
                MenuItem menuItem = new MenuItem();
                switch (tag.Name)
                {
                    case OkeDBHelper.N_MyFavorite:
                        menuItem.Header = Properties.Resources.N_MyFavorite;
                        break;
                    case OkeDBHelper.N_Solo:
                        menuItem.Header = Properties.Resources.N_Solo;
                        break;
                    case OkeDBHelper.N_Twosome:
                        menuItem.Header = Properties.Resources.N_Twosome;
                        break;
                    case OkeDBHelper.N_Threesome:
                        menuItem.Header = Properties.Resources.N_Threesome;
                        break;
                    case OkeDBHelper.N_MultipleSingers:
                        menuItem.Header = Properties.Resources.N_MultipleSingers;
                        break;
                    default:
                        menuItem.Header = tag.Name;
                        break;
                }
                
                menuItem.Click += new RoutedEventHandler(menuItem_Click);
                menuItem.Tag = tag;
                items.Add(menuItem);
            }
         }

        void menuItem_Click(object sender, RoutedEventArgs e)
        {
            SelectedTags.Add((sender as MenuItem).Tag as Tag);

            if (SearchOptionChanged != null)
                SearchOptionChanged(this, null);
        }

        private void ContextMenu_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            miRemoveAll.IsEnabled = lbxTags.Items.Count > 0;
            miRemoveSelected.IsEnabled = lbxTags.SelectedItems.Count > 0;
        }

        private void miRemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            List<Tag> selected = new List<Tag>();
            foreach (Tag tag in lbxTags.SelectedItems)
            {
                selected.Add(tag);
            }
            
            foreach (Tag tag in selected)
                SelectedTags.Remove(tag);

            if (SearchOptionChanged != null)
                SearchOptionChanged(this, null);
        }

        private void miRemoveAll_Click(object sender, RoutedEventArgs e)
        {
            SelectedTags.Clear();

            if (SearchOptionChanged != null)
                SearchOptionChanged(this, null);
        }
    }
}
