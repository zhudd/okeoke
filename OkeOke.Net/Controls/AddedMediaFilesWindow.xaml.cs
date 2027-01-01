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
using System.Windows.Shapes;
using OkeOke.Common.Data;
using OkeOke.ZMPlayer;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for AddedMediaClipFilesWindow.xaml
    /// </summary>
    public partial class AddedMediaClipFilesWindow : Window
    {
        public ObservableCollection<MediaClip> AddedMediaClips 
        {
            set 
            {
                _addedMediaClips = value;
                _shownMediaClips = value;
                Binding binding = new Binding();
                binding.Source = _shownMediaClips;
                lvAddedMediaClip.SetBinding(ListView.ItemsSourceProperty, binding);

                searchAddedMediaClip.lblResultCount.Text = _shownMediaClips.Count.ToString();
            }
        }private ObservableCollection<MediaClip> _addedMediaClips;

        private ObservableCollection<MediaClip> _shownMediaClips;

        public AddedMediaClipFilesWindow()
        {
            InitializeComponent();

            searchAddedMediaClip.FiltersChanged += new EventHandler(searchAddedMediaClip_FiltersChanged);

        }

        void searchAddedMediaClip_FiltersChanged(object sender, EventArgs e)
        {
            Func<MediaClip, bool> filt = new Func<MediaClip, bool>((k) => 
            {
                foreach (string f in searchAddedMediaClip.Filters)
                {
                    if (!System.IO.Path.GetFileName(k.Path).ToLowerInvariant().Contains(f.ToLowerInvariant()))
                        return false;
                }
                return true;
            });
            _shownMediaClips = new ObservableCollection<MediaClip>(from k in _addedMediaClips where filt(k) select k);
            Binding binding = new Binding();
            binding.Source = _shownMediaClips;
            lvAddedMediaClip.SetBinding(ListView.ItemsSourceProperty, binding);

            searchAddedMediaClip.lblResultCount.Text = _shownMediaClips.Count.ToString();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void lvAddedMediaClip_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            MediaClipDetailsControl.MediaClip = lvAddedMediaClip.SelectedItem as MediaClip;
        }

        private void lvAddedMediaClip_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvAddedMediaClip.SelectedItem != null)
            {
                StaticAccessor.Player.Play((lvAddedMediaClip.SelectedItem as MediaClip).Path);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
           if (lvAddedMediaClip.Items.Count > 0)
           {
              lvAddedMediaClip.SelectedIndex = 0;
           }
        }
    }
}
