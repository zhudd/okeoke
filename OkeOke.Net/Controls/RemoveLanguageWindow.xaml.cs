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
using System.Globalization;
using OkeOke.Common;
using OkeOke.Net.Converters;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for RemoveCultureWindow.xaml
   /// </summary>
   public partial class RemoveLanguageWindow : Window
   {
      public string SelectedLanguage { get; private set; }

      private Dictionary<string, string> _allLanguages = new Dictionary<string, string>();

      public RemoveLanguageWindow()
      {
         InitializeComponent();
          
         cboCultureNames.ItemsSource = OkeDBHelper.KTVLanguageMap;
         cboCultureNames.DisplayMemberPath = "Value";

         SelectedLanguage = null; 
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         if (cboCultureNames.SelectedItem != null)
         {
            SelectedLanguage = ((KeyValuePair<string, string>)cboCultureNames.SelectedItem).Key;
         }
         this.Close();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         SelectedLanguage = null;
         this.Close();
      }      
   }
}
