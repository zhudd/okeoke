using System;
using System.Collections.Generic;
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
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Data.Linq.SqlClient;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for AddNewTag.xaml
    /// </summary>
    public partial class AddNewTag : UserControl
    {
        public event EventHandler NewTagAdded;

        public TagType TagType { get; set; }

        public IEnumerable<KTV> KTVs { get; set; }
        public IEnumerable<Singer> Singers { get; set; }
        public IEnumerable<MyPerformance> MyPerformances { get; set; }
        public IEnumerable<MediaClip> MediaClips { get; set; }

        public event EventHandler<NewTagEventArgs> NewTagEntered;

        public AddNewTag()
        {
            InitializeComponent();
        }

        private void txtTagName_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtTagName.Text))
            {
                return;
            }

            if (NewTagEntered != null)
            {
                NewTagEventArgs args = new NewTagEventArgs() { TagName = txtTagName.Text };
                NewTagEntered(this, args);

                
            }

            if (_AddAssignNewTag(txtTagName.Text))
            {
                if (NewTagAdded != null)
                    NewTagAdded(this, null);
            }

            txtTagName.Text = string.Empty;
        }

        private bool _AddAssignNewTag(string tagName)
        {
            tagName = tagName.Trim();

            if (string.IsNullOrEmpty(tagName))
                return false;

            Tag newTag = null;

            //check if tag already exist
            var tags = StaticAccessor.OkeDBAccessor.Database.Tag.Where(
                tag => SqlMethods.Like(tag.Name, tagName)
                    && tag.OkerID == StaticAccessor.OkeDBAccessor.CurrentOker.ID);

            if (tags.Count() > 0)
            {
                MessageBoxResult result = 
                    MessageBox.Show(string.Format(Properties.Resources.P_TagAlreadyExist, tagName),
                    Properties.Resources.N_TagAlreadyExist, MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    newTag = tags.First();
                }
                else
                {
                    return false;
                }
            }
            else
            {
                //create new tag
                newTag = new Tag()
                {
                    ID = Guid.NewGuid(),
                    Name = tagName,
                    Type = (int)TagType,
                    Culture = StaticAccessor.Configuration.CultureInfo,
                    OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                };

                StaticAccessor.OkeDBAccessor.Database.Tag.InsertOnSubmit(newTag);
                StaticAccessor.SubmitMyDBChanges();
            }

            //assign tag
            switch (TagType)
            {
                case TagType.Any:
                    throw new NotImplementedException();
                case TagType.Singer:
                    //List<SingerTag> singerTags = new List<SingerTag>();
                    //foreach (Singer singer in Singers)
                    //{
                    //    SingerTag singerTag = new SingerTag()
                    //    {
                    //        OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                    //        SingerID = singer.ID,
                    //        TagID = newTag.ID,
                    //    };
                    //    singerTags.Add(singerTag);
                    //}
                    //StaticAccessor.OkeDBAccessor.Database.SingerTag.InsertAllOnSubmit<SingerTag>(singerTags);

                    StaticAccessor.OkeDBAccessor.AddSingerTags(Singers.ToList(), newTag);
                    break;
                case TagType.KTV:
                    StaticAccessor.OkeDBAccessor.AddKTVTags(KTVs.ToList(), newTag);
                    break;
                case TagType.MediaClip:
                    List<MediaClipTag> mediaClipTags = new List<MediaClipTag>();
                    foreach (MediaClip mediaClip in MediaClips)
                    {
                        if (mediaClip.ID == null)
                            continue;

                        MediaClipTag mediaClipTag = new MediaClipTag()
                        {
                            OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                            MediaClipID = mediaClip.ID.Value,
                            TagID = newTag.ID,
                        };
                        mediaClipTags.Add(mediaClipTag);
                    }
                    StaticAccessor.OkeDBAccessor.Database.MediaClipTag.InsertAllOnSubmit<MediaClipTag>(mediaClipTags);
                    break;
                case TagType.MyPerformance:
                    List<MyPerformanceTag> myPerformanceTags = new List<MyPerformanceTag>();
                    foreach (MyPerformance myPerformance in MyPerformances)
                    {
                        MyPerformanceTag myPerformanceTag = new MyPerformanceTag()
                        {
                            OkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID,
                            MyPerformanceID = myPerformance.ID,
                            TagID = newTag.ID,
                        };
                        myPerformanceTags.Add(myPerformanceTag);
                    }
                    StaticAccessor.OkeDBAccessor.Database.MyPerformanceTag.InsertAllOnSubmit<MyPerformanceTag>(myPerformanceTags);
                    break;
            }
            StaticAccessor.SubmitMyDBChanges();

            StaticAccessor.OkeDBAccessor.TriggerTagChangedEvent();

            return true;
        }
    }

    public class NewTagEventArgs : EventArgs
    {
        public string TagName { get; set; }
    }

    
}
