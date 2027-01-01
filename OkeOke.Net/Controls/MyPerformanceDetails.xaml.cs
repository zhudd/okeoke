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
    /// Interaction logic for MyPerformanceDetails.xaml
    /// </summary>
    public partial class MyPerformanceDetails : UserControl
    {
        public MyPerformance MyPerformance
        {
            get { return _myPerformance; }
            set
            {
                _myPerformance = value;
                this.DataContext = _myPerformance;
                _myPerformance.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(_myPerformance_PropertyChanged);
            }
        }private MyPerformance _myPerformance;

        public bool DetailsChanged { get; private set; }

        void _myPerformance_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
           DetailsChanged = true;
        }

        public MyPerformanceDetails()
        {   
            InitializeComponent();

            DetailsChanged = false;

            //Binding binding;

            //binding = new Binding("Language");
            //binding.Converter = ConvertersHolder.LanguageNameConverter;
            //cboLanguage.SetBinding(ComboBox.TextProperty, binding);
            //cboLanguage.ItemsSource = OkeDBHelper.KTVLanguageMap;
            //cboLanguage.DisplayMemberPath = "Value";
        }
    }
}
