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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for FileTypeSelector.xaml
   /// </summary>
   public partial class FileTypeSelector : UserControl
   {
      public List<string> Extentions
      {
         get { return GetExtentions(); }
         set { SetExtentions(value); }
      }

      public FileTypeSelector()
      {
         InitializeComponent();
      }

      public void SetExtentions(List<string> extentions)
      {
         List<string> extentionList = (from e in extentions select e.ToLowerInvariant()).ToList();
         foreach (CheckBox cbx in grid.Children)
         {
            cbx.IsChecked = extentionList.Contains(cbx.Content.ToString());

            if (cbx.IsChecked.HasValue && cbx.IsChecked.Value)
               extentionList.Remove(cbx.Content.ToString());
         }

         StringBuilder others = new StringBuilder();
         extentionList.ForEach(e => others.AppendFormat("{0},", e));
         txtOtherFileTypes.Text = others.ToString();
      }

      public List<string> GetExtentions()
      {
         List<string> extentions = new List<string>();

         foreach (CheckBox cbx in grid.Children)
         {
            if (cbx.IsChecked.HasValue && cbx.IsChecked.Value)
               extentions.Add(cbx.Content.ToString());
         }

         string[] others = txtOtherFileTypes.Text.Split(new char[]{',', ' '}, StringSplitOptions.RemoveEmptyEntries);
         foreach (string e in others)
         {
            string extention = e.Trim();
            if (!string.IsNullOrEmpty(extention))
            {
               if (!extentions.Contains(extention.ToLowerInvariant()))
                  extentions.Add(extention.ToLowerInvariant());
            }
         }

         return extentions;
      }
   }
}
