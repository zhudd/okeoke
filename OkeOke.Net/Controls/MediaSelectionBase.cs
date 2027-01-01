using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows;


namespace OkeOke.Net.Controls
{
    public class MediaSelectionBase : UserControl
    {

        public Oker CurrentOker
        {
            get { return (Oker)this.GetValue(CurrentOkerProperty); }
            set { this.SetValue(CurrentOkerProperty, value); }
        }
        public static readonly DependencyProperty CurrentOkerProperty = DependencyProperty.Register(
            "CurrentOker", typeof(Oker), typeof(MediaSelectionBase), null);

        public KeyValuePair<string, int> SelectedSingerType
        {
            get { return (KeyValuePair<string, int>)this.GetValue(SelectedSingerTypeProperty); }
            set { this.SetValue(SelectedSingerTypeProperty, value); }
        }
        public static readonly DependencyProperty SelectedSingerTypeProperty = DependencyProperty.Register(
            "SelectedSingerType", typeof(KeyValuePair<string, int>), typeof(MediaSelectionBase), new PropertyMetadata(OkeDBHelper.AllSingerType));//TODO: maybe bug after culture change

        public KTVType SelectedKTVType
        {
            get { return (KTVType)this.GetValue(SelectedKTVTypeProperty); }
            set { this.SetValue(SelectedKTVTypeProperty, value); }
        }
        public static readonly DependencyProperty SelectedKTVTypeProperty = DependencyProperty.Register(
            "SelectedKTVType", typeof(KTVType), typeof(MediaSelectionBase), new PropertyMetadata(OkeDBHelper.AllKTVType));

        public LanguageNameMapping SelectedLanguage
        {
           get { return (LanguageNameMapping)this.GetValue(SelectedLanguageProperty); }
           set { this.SetValue(SelectedLanguageProperty, value); }
        }
        public static readonly DependencyProperty SelectedLanguageProperty = DependencyProperty.Register(
            "SelectedLanguage", typeof(LanguageNameMapping), typeof(MediaSelectionBase), new PropertyMetadata(OkeDBHelper.AllLanguage));

        public string SearchOption
        {
            get { return (string)this.GetValue(SearchOptionProperty); }
            set { this.SetValue(SearchOptionProperty, value); }
        }
        public static readonly DependencyProperty SearchOptionProperty = DependencyProperty.Register(
            "SearchOption", typeof(string), typeof(MediaSelectionBase), new PropertyMetadata(string.Empty));


        public event PlayItemsAddedEventHandler PlayItemsAdded;

        public List<PlayItem> PlayItems { get; protected set; }

        public OkeDBAccessor OkeDBAccessor
        {
            set
            {
                _okeDBAccessor = value;
                UpdateDropDownList();

                _UpdateTagSelectionControl();

                _okeDBAccessor.TagChanged += new EventHandler(_accessor_TagChanged);
            }
        }protected OkeDBAccessor _okeDBAccessor;

        protected virtual void _accessor_TagChanged(object sender, EventArgs e)
        { }

        public virtual void UpdateDropDownList()
        { }

        public virtual void UpdateSearchOption() { }

        protected virtual void _UpdateTagSelectionControl() { }

        public void OnPlayItemsAdded(PlayItemsAddedEventArgs args)
        {
            if (PlayItemsAdded != null)
                PlayItemsAdded(args);
        }
    }

    public delegate void PlayItemsAddedEventHandler(PlayItemsAddedEventArgs args);

    public class PlayItemsAddedEventArgs : EventArgs
    {
       public int InsertIndex { get; private set; }

       public List<PlayItem> PlayItems { get; private set; }

       public PlayItemsAddedEventArgs(List<PlayItem> items, int insertIndex = -1)
       {
          PlayItems = items;
          InsertIndex = insertIndex;
       }
    }

    public class PlayItemsMovedEventArgs : EventArgs
    {
       public int InsertIndex { get; private set; }

       public List<PlayItem> PlayItems { get; private set; }

       public PlayItemsMovedEventArgs(List<PlayItem> items, int insertIndex = -1)
       {
          PlayItems = items;
          InsertIndex = insertIndex;
       }
    }
}
