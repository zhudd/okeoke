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
    /// Interaction logic for AddedKTVFilesWindow.xaml
    /// </summary>
    public partial class AddedKTVFilesWindow : Window
    {
        public ObservableCollection<KTV> AddedKTVs 
        {
            set 
            {
                _addedKTVs = value;
                _shownKTVs = value;
                Binding binding = new Binding();
                binding.Source = _shownKTVs;
                lvAddedKTV.SetBinding(ListView.ItemsSourceProperty, binding);

                searchAddedKTV.lblResultCount.Text = _shownKTVs.Count.ToString();
            }
        }private ObservableCollection<KTV> _addedKTVs;

        private ObservableCollection<KTV> _shownKTVs;

        public AddedKTVFilesWindow()
        {
            InitializeComponent();

            searchAddedKTV.FiltersChanged += new EventHandler(searchAddedKTV_FiltersChanged);

        }

        void searchAddedKTV_FiltersChanged(object sender, EventArgs e)
        {
            Func<KTV, bool> filt = new Func<KTV, bool>((k) => 
            {
                foreach (string f in searchAddedKTV.Filters)
                {
                    if (!System.IO.Path.GetFileName(k.Path).ToLowerInvariant().Contains(f.ToLowerInvariant()))
                        return false;
                }
                return true;
            });
            _shownKTVs = new ObservableCollection<KTV>(from k in _addedKTVs where filt(k) select k);
            Binding binding = new Binding();
            binding.Source = _shownKTVs;
            lvAddedKTV.SetBinding(ListView.ItemsSourceProperty, binding);

            searchAddedKTV.lblResultCount.Text = _shownKTVs.Count.ToString();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void lvAddedKTV_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            KTVDetailsControl.KTV = lvAddedKTV.SelectedItem as KTV;
        }

        private void lvAddedKTV_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvAddedKTV.SelectedItem != null)
            {
                StaticAccessor.Player.Play((lvAddedKTV.SelectedItem as KTV).Path);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
           if (lvAddedKTV.Items.Count > 0)
           {
              lvAddedKTV.SelectedIndex = 0;
           }
        }
    }
}
