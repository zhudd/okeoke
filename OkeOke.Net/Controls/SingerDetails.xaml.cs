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
    /// Interaction logic for UserDetails.xaml
    /// </summary>
    public partial class SingerDetails : UserControl
    {
        public Singer Singer
        {
            get { return _singer; }
            set
            {
                _singer = value;
                this.DataContext = _singer;
                _singer.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(_singer_PropertyChanged);
            }
        }
        private Singer _singer;

        public bool DetailsChanged { get; private set; }

        void _singer_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            DetailsChanged = true;
        }

        public SingerDetails()
        {
            InitializeComponent();

            DetailsChanged = false;

            Binding binding;

            binding = new Binding();
            binding.Source = OkeDBHelper.SingerTypes;
            binding.Mode = BindingMode.OneWay;
            cboType.SetBinding(ComboBox.ItemsSourceProperty, binding);
            cboType.DisplayMemberPath = "Key";

            binding = new Binding();
            binding.Path = new PropertyPath("Type");
            binding.Converter = ConvertersHolder.SingerTypeConverter;
            binding.Mode = BindingMode.TwoWay;
            cboType.SetBinding(ComboBox.TextProperty, binding);
        }
    }
}
