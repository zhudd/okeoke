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

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for UploadWindow.xaml
   /// </summary>
   public partial class UploadWindow : Window
   {
      public Uploader Uploader = new Uploader();

      public UploadWindow()
      {
         InitializeComponent();

         CollectionViewSource cvs = new CollectionViewSource();
         cvs.Source = Uploader.Items;

         Binding binding = new Binding();
         //binding.Source = Uploader;
         //binding.Path = new PropertyPath("Items");
         //lvItems.SetBinding(ListView.ItemsSourceProperty, binding);
         binding.Source = cvs;
         BindingOperations.SetBinding(lvItems, ListBox.ItemsSourceProperty, binding);

         Uploader.ProcessedNumberChanged += new EventHandler<NumberChangedArgs>(Uploader_ProcessedNumberChanged);
         Uploader.TotalNumberChanged += new EventHandler<NumberChangedArgs>(Uploader_TotalNumberChanged);
      }

      void Uploader_TotalNumberChanged(object sender, NumberChangedArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            lblUploadedNumber.Content = e.NewNumber.ToString();
         }));
      }

      void Uploader_ProcessedNumberChanged(object sender, NumberChangedArgs e)
      {
         this.Dispatcher.BeginInvoke(new Action(() =>
         {
            lblTotalNumber.Content = e.NewNumber.ToString();

            Binding binding = new Binding();
            binding.Source = Uploader;
            binding.Path = new PropertyPath("Items");
            lvItems.SetBinding(ListView.ItemsSourceProperty, binding);
         }));
      }

      private void btnClose_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (!Uploader.IsAllProcessed)
         {
            MessageBoxResult result = MessageBox.Show(Properties.Resources.N_StillUploading, Properties.Resources.N_ConfirmToExit, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.No)
               e.Cancel = true;
            else
            {
               Cursor = Cursors.Wait;
               Uploader.CancelUpload();
               Cursor = Cursors.Arrow;
            }
         }
      }

      public void StartUploading()
      {
         Uploader.Start();
      }
   }
}
