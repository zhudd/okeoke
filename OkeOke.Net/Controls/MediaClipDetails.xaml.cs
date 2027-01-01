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
using OkeOke.Net.Converters;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for MediaClipDetails.xaml
    /// </summary>
    public partial class MediaClipDetails : UserControl
    {
        public MediaClip MediaClip
        {
            get { return _mediaClip; }
            set
            {
                _mediaClip = value;
                this.DataContext = _mediaClip;
                if (_mediaClip != null)
                    _mediaClip.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(_mediaClip_PropertyChanged);
            }
        }private MediaClip _mediaClip;

        public bool DetailsChanged { get; private set; }

        void _mediaClip_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
           DetailsChanged = true;
        }

        public MediaClipDetails()
        {   
            InitializeComponent();

            DetailsChanged = false;

            Binding binding;

            binding = new Binding("Language");
            binding.Converter = ConvertersHolder.LanguageNameConverter;
            cboLanguage.SetBinding(ComboBox.TextProperty, binding);
            cboLanguage.ItemsSource = OkeDBHelper.KTVLanguageMap;
            cboLanguage.DisplayMemberPath = "Value";
        }
    }
}
