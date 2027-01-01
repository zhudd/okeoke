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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DeleteDuplicateKTVSettingWindow.xaml
   /// </summary>
   public partial class DeleteDuplicateKTVSettingWindow : Window
   {
      public string KeepFileInFolder { get; set; }

      public DeleteDuplicateKTVSettingWindow()
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;

         txtFolder.Text = StaticAccessor.Configuration.KeepFileInFolder;
      }

      private void btnSelectFolder_Click(object sender, RoutedEventArgs e)
      {
         System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog();
         
         if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
         {
            txtFolder.Text = StaticAccessor.Configuration.HideDiskName && dlg.SelectedPath[0] == AppDomain.CurrentDomain.BaseDirectory[0] ? dlg.SelectedPath.Substring(2) : dlg.SelectedPath;
         }
      }

      private void ButtonCancel_Click(object sender, RoutedEventArgs e)
      {
         this.DialogResult = false;
      }

      private void ButtonOK_Click(object sender, RoutedEventArgs e)
      {
         StaticAccessor.Configuration.KeepFileInFolder = txtFolder.Text;
         StaticAccessor.Configuration.Save();

         this.DialogResult = true;
      }
   }
}
