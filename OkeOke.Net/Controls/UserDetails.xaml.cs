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
using OkeOke.Common.Data;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for UserDetails.xaml
    /// </summary>
    public partial class UserDetails : UserControl
    {
        public Oker Oker
        {
            get { return _oker; }
            set
            {
                _oker = value;
                this.DataContext = _oker;
            }
        }
        private Oker _oker;

        public UserDetails()
        {
            InitializeComponent();
        }
    }
}
