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
using OkeOke.Net.Converters;
using OkeOke.Common;
using OkeOke.Net;

namespace OkeOke.Import
{
   /// <summary>
   /// Interaction logic for NamePatternConfigWindow.xaml
   /// </summary>
   public partial class NamePatternConfigWindow : Window
   {
      public NamePatternConfig NamePatternConfig { get; set; }

      public NamePatternConfigWindow(NamePatternConfig config)
      {
         InitializeComponent();

         //Binding binding;

         //binding = new Binding("DefaultType");
         //binding.Converter = ConvertersHolder.KTVTypeConverter;
         //cboType.SetBinding(ComboBox.TextProperty, binding);
         //cboType.ItemsSource = StaticAccessor.OkeDBAccessor.Database.KTVType;
         //cboType.DisplayMemberPath = "Name";

         //binding = new Binding("DefaultLanguage");
         //binding.Converter = ConvertersHolder.LanguageNameConverter;
         //cboLanguage.SetBinding(ComboBox.TextProperty, binding);
         //cboLanguage.ItemsSource = OkeDBHelper.KTVLanguageMap;
         //cboLanguage.DisplayMemberPath = "Value";

         //binding = new Binding("DefaultOrgAid");
         //binding.Converter = ConvertersHolder.AudioIDConverter;
         //cboAidOrg.SetBinding(ComboBox.TextProperty, binding);
         //cboAidOrg.ItemsSource = OkeDBHelper.AudioChannelMap;
         //cboAidOrg.DisplayMemberPath = "Value";

         //binding = new Binding("DefaultAccAid");
         //binding.Converter = ConvertersHolder.AudioIDConverter;
         //cboAidAcc.SetBinding(ComboBox.TextProperty, binding);
         //cboAidAcc.ItemsSource = OkeDBHelper.AudioChannelMap;
         //cboAidAcc.DisplayMemberPath = "Value";

         NamePatternConfig = config;
         this.DataContext = NamePatternConfig;

         txtPattern.Text = NamePatternConfig.GetLocalizedPattern();
         txtSingerSplitter.Text = NamePatternConfig.SingerSplitter;
      }

      private void Button_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void TestText_TextChanged(object sender, TextChangedEventArgs e)
      {
         List<string> singers;
         string song;
         lblSingers.Content = string.Empty;
         lblSong.Content = string.Empty;
         if (!NamePatternConfig.TryParse(txtTest.Text, out singers, out song))
         {
            //lblSingers.Content = "$error";
            //lblSong.Content = "$error";
         }
         else
         {
            StringBuilder singerNames = new StringBuilder();
            singers.ForEach((s) => singerNames.AppendFormat("{0}, ", s));
            lblSingers.Content = singerNames.ToString();
            lblSong.Content = song;
         }
      }

      private void txtPattern_TextChanged(object sender, TextChangedEventArgs e)
      {
         NamePatternConfig.SavePattern(txtPattern.Text);
         TestText_TextChanged(this, null);
      }

      private void txtSingerSplitter_TextChanged(object sender, TextChangedEventArgs e)
      {
         NamePatternConfig.SingerSplitter = txtSingerSplitter.Text;
         TestText_TextChanged(this, null);
      }
   }
}
