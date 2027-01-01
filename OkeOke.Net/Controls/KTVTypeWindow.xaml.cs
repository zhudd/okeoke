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
using OkeOke.Common.Data;
using System.Data.Linq.SqlClient;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for FeedbackWindow.xaml
   /// </summary>
   public partial class KTVTypeWindow : Window
   {
      KTVType _ktvType;

      public KTVTypeWindow(KTVType ktvType)
      {
         _ktvType = ktvType;
         InitializeComponent();

         txtTypeName.Text = _ktvType.Name;
      }

      private void ButtonYes_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            string name = txtTypeName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
               MessageBox.Show(Properties.Resources.N_KTVTypeIsEmpty, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            if (StaticAccessor.OkeDBAccessor.Database.KTVType.FirstOrDefault(t => SqlMethods.Like(t.Name, name)) != null)
            {
               MessageBox.Show(Properties.Resources.N_KTVTypeAlreadyExist, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            if (name.Length > 32)
            {
               MessageBox.Show(Properties.Resources.N_KTVTypeTooLong, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return;
            }

            _ktvType.Name = name;
         }
         catch { }

         this.DialogResult = true;
         this.Close();
      }

      private void ButtonNo_Click(object sender, RoutedEventArgs e)
      {
         this.DialogResult = false;
         this.Close();
      }
   }
}
