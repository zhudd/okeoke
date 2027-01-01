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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for HelpWindow.xaml
    /// </summary>
   public partial class HelpWindow : Window
   {
      public HelpWindow()
      {
         InitializeComponent();

         this.Loaded += new RoutedEventHandler(HelpWindow_Loaded);

         if (StaticAccessor.KTVRoom != null && StaticAccessor.KTVRoom.IsLoaded)
            this.Owner = StaticAccessor.KTVRoom;
      }

      void HelpWindow_Loaded(object sender, RoutedEventArgs e)
      {
         try
         {
            string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
               StaticAccessor.Configuration.CultureInfo.ToLowerInvariant().StartsWith("zh") ? "使用指南.htm" : "readme.html");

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
   }
}
