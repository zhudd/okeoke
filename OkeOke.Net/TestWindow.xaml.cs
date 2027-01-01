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
using System.Windows.Shapes;
using OkeOke.SDK.Controls;
using OkeOke.Net.Controls;
using Microsoft.Windows.Controls.Ribbon;

namespace OkeOke.Net
{
    /// <summary>
    /// Interaction logic for Window1.xaml
    /// </summary>
    public partial class Window1
    {
        public Window1()
        {
            this.Resources.MergedDictionaries
                .Add(Microsoft.Windows.Controls.Ribbon.PopularApplicationSkins.Office2007Black);

            InitializeComponent();

            this.ContentRendered += new EventHandler(Window1_ContentRendered);
        }

        void Window1_ContentRendered(object sender, EventArgs e)
        {
            //Ribbon ribbon = this.Ribbon;
            //RibbonApplicationMenuItem mni = new RibbonApplicationMenuItem();
            //RibbonCommand cmd = new RibbonCommand();
            //cmd.LabelTitle = "test";
            //mni.Command = cmd;
            
            //ribbon.ApplicationMenu.Items.Add(mni);

            //ribbon.IsMinimized = true;

            //this.RibbonbarGrid.Children.Add(new UserConfigurationPanel());

            //UserConfigurationPanel up = new UserConfigurationPanel();
        }

        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {

        }
    }
}
