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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for AddCultureWindow.xaml
   /// </summary>
   public partial class AddLanguageWindow : Window
   {
      public string AddedLanguage { get; private set; }

      private Dictionary<string, string> _allLanguages = new Dictionary<string, string>();

      public AddLanguageWindow()
      {
         InitializeComponent();

         AddedLanguage = null;

         // get culture names
         SortedList<string, CultureInfo> list = new SortedList<string, CultureInfo>();
         foreach (CultureInfo ci in CultureInfo.GetCultures(CultureTypes.AllCultures))
         {
            //string specName = "(none)";
            //try { specName = CultureInfo.CreateSpecificCulture(ci.Name).Name; }
            //catch { }

            ////StringBuilder splitter = new StringBuilder();
            ////if (ci.EnglishName.Length < 20)
            ////{
            ////   for (int i = 0; i < 5 - ci.EnglishName.Length / 4; i++)
            ////   {
            ////      splitter.Append("\t");
            ////   }
            ////}
            ////string item = String.Format("{0}{2}{1}", ci.EnglishName, ci.NativeName, splitter);
            ////string item = String.Format("{0,-12}{1,-12}{2}", ci.Name, ci.EnglishName, ci.NativeName); 
            //string item = String.Format("{0,-20}{1}", 
            //   ci.EnglishName.Length > 20 ? ci.EnglishName.Substring(0, 20) : ci.EnglishName, 
            //   ci.NativeName); 

            //_allLanguages.Add(ci, ci.Name);
            if (!list.ContainsKey(ci.EnglishName))
               list.Add(ci.EnglishName, ci);
         }

         cboCultureNames.ItemsSource = list.Values;
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         if (cboCultureNames.SelectedItem != null)
         {
            AddedLanguage = (cboCultureNames.SelectedItem as CultureInfo).Name; //_allLanguages[cboCultureNames.SelectedValue.ToString()];
         }
         this.Close();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         AddedLanguage = null;
         this.Close();
      }      
   }
}
