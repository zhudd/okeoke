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
using System.Reflection;

namespace OkeOke.Net
{
    /// <summary>
    /// Interaction logic for AboutBox.xaml
    /// </summary>
    public partial class AboutBox : Window
    {
        public AboutBox()
        {
            InitializeComponent();

            txtComputerID.Text = StaticAccessor.SystemID.ToString();
            txtVersion.Text = Assembly.GetExecutingAssembly().GetName().Version.ToString();

            this.Loaded += new RoutedEventHandler(AboutBox_Loaded);

            if (StaticAccessor.KTVRoom != null && StaticAccessor.KTVRoom.IsLoaded)
               this.Owner = StaticAccessor.KTVRoom;
        }

        void AboutBox_Loaded(object sender, RoutedEventArgs e)
        {
           try
           {
              //Source="pack://siteoforigin:,,,/resources/Acknowledgement.htm" />
              string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine("Resources", "Acknowledgement.htm"));
              if (System.IO.File.Exists(file))
              {
                 frame1.Source = new Uri(file, UriKind.Absolute);
              }
           }
           catch { }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
           OkeOke.Net.Utilities.AppStartHelper.OpenWebpage(e.Uri.AbsoluteUri);
           e.Handled = true; 
        }

        private void Hyperlink_RequestNavigate_Readme(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
           string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Properties.Resources.N_Error == "Error"? "readme.html":"使用指南.htm");
           if (System.IO.File.Exists(file))
           {
              try
              {
                 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file));
              }
              catch { }
              e.Handled = true;
           }
        }
    }
}
