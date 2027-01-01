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
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net.Converters;
using System.Data.Linq.SqlClient;
using System.ComponentModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for KTVDetails.xaml
   /// </summary>
   public partial class KTVDetails : UserControl
   {
      public KTV KTV
      {
         get { return _ktv; }
         set
         {
            _ktv = value;
            this.DataContext = _ktv;
            if (_ktv != null)
            {
               SetSingerData(_ktv);

               _ktv.PropertyChanged += new System.ComponentModel.PropertyChangedEventHandler(_ktv_PropertyChanged);
            }
         }
      }private KTV _ktv;

      private void SetSingerData(KTV ktv)
      {
         object[] values = new object[2];
         values[0] = ktv.SingerID == null ? Guid.Empty : ktv.SingerID.GetValueOrDefault();
         values[1] = ktv.ID.GetValueOrDefault();
         string singerValue = MultiSingerNameConverter.Instance.Convert(values, typeof(string), null, System.Globalization.CultureInfo.CurrentCulture).ToString();

         if (StaticAccessor.OkeDBAccessor.SongWithMultiSingerMapping.ContainsKey(ktv.ID.Value))
         {
            pnlMultiSingers.Visibility = System.Windows.Visibility.Visible;
            pnlSingleSinger.Visibility = System.Windows.Visibility.Collapsed;

            txtSingers.Text = singerValue;
         }
         else
         {
            pnlMultiSingers.Visibility = System.Windows.Visibility.Collapsed;
            pnlSingleSinger.Visibility = System.Windows.Visibility.Visible;

            txtSinger.Text = singerValue;
         }
      }

      public bool DetailsChanged { get; private set; }

      void _ktv_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
      {
         DetailsChanged = true;
      }

      public KTVDetails()
      {
         InitializeComponent();

         if (DesignerProperties.GetIsInDesignMode(this))
            return;

         DetailsChanged = false;

         Binding binding;

         binding = new Binding("Type");
         binding.Converter = ConvertersHolder.KTVTypeConverter;
         cboType.SetBinding(ComboBox.TextProperty, binding);
         cboType.ItemsSource = StaticAccessor.OkeDBAccessor.Database.KTVType.ToList();
         cboType.DisplayMemberPath = "Name";

         binding = new Binding("Language");
         binding.Converter = ConvertersHolder.LanguageNameConverter;
         cboLanguage.SetBinding(ComboBox.TextProperty, binding);
         cboLanguage.ItemsSource = OkeDBHelper.KTVLanguageMap;
         cboLanguage.DisplayMemberPath = "Value";

         binding = new Binding("AidOrg");
         binding.Converter = ConvertersHolder.AudioIDConverter;
         cboAidOrg.SetBinding(ComboBox.TextProperty, binding);
         cboAidOrg.ItemsSource = OkeDBHelper.AudioChannelMapNoVocalRemoval;
         cboAidOrg.DisplayMemberPath = "Value";

         binding = new Binding("AidAcc");
         binding.Converter = ConvertersHolder.AudioIDConverter;
         cboAidAcc.SetBinding(ComboBox.TextProperty, binding);
         cboAidAcc.ItemsSource = OkeDBHelper.AudioChannelMap;
         cboAidAcc.DisplayMemberPath = "Value";
      }

      private void txtSinger_LostFocus(object sender, RoutedEventArgs e)
      {
         if (_ktv == null || _ktv.Singer == null)
            return;

         if (!string.Equals(_ktv.Singer.Name, txtSinger.Text, StringComparison.InvariantCultureIgnoreCase))
         {
            string filter = txtSinger.Text.ToUpperInvariant();
            string paddedFilter = string.Format("%{0}%", filter);
            var singers = StaticAccessor.OkeDBAccessor.Database.Singer.Where(
               s => SqlMethods.Like(s.Name, paddedFilter) || SqlMethods.Like(s.Acronym, paddedFilter));
            int matchCount = singers.Count();
            bool isSingerInMasterDB = false;
            if (matchCount == 0)
            {
               singers = StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.Where(
                   s => SqlMethods.Like(s.Name, paddedFilter) || SqlMethods.Like(s.Acronym, paddedFilter));
               matchCount = singers.Count();
               isSingerInMasterDB = true;
            }

            if (matchCount == 0)
            {
               MessageBox.Show(Properties.Resources.N_NoMatchSingerFound, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               if (_ktv.Singer == null)
                  txtSinger.Text = "";
               else
                  txtSinger.Text = _ktv.Singer.Name ?? string.Empty;
            }
            else
            {
               if (matchCount > 1)
               {
                  MessageBox.Show(Properties.Resources.N_MoreThan1MatchSingerFound, Properties.Resources.N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
               }

               Singer singer = singers.First();

               if (isSingerInMasterDB)
               {
                  singer = StaticAccessor.OkeDBAccessor.AddSinger(singer, false, false);
                  StaticAccessor.SubmitMyDBChanges();
               }

               _ktv.Singer = singer;
               txtSinger.Text = singer.Name;
            }
         }
      }

      private void Button_Click(object sender, RoutedEventArgs e)
      {
         KTV.VolumeAdjust = null;
      }

      private void btnSelectSinger_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            SelectSingerWindow window = new SelectSingerWindow();
            window.Owner = StaticAccessor.KTVRoom;
            window.ShowDialog();
            if (window.SelectedSinger != null)
            {
               List<KTV> newItems = new List<KTV>();
               Guid singerID = window.SelectedSinger.ID;
               Singer singer = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == singerID);
               //check if database has the singer
               if (singer == null)
               {
                  singer = StaticAccessor.OkeDBAccessor.AddSinger(window.SelectedSinger, false);
                  StaticAccessor.SubmitMyDBChanges();
               }

               KTV.Singer = singer;

               txtSinger.Text = singer.Name;
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnManageSinger_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            ManageSinger4KTVWindow window = new ManageSinger4KTVWindow(_ktv);
            window.Owner = StaticAccessor.KTVRoom;
            window.ShowDialog();
            if (window.DialogResult == true)
               SetSingerData(_ktv);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void btnAddSinger_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            SelectSingerWindow window = new SelectSingerWindow();
            window.Title = Properties.Resources.N_AddSingerToSelectedKTVs;
            window.Owner = StaticAccessor.KTVRoom;
            window.ShowDialog();
            if (window.SelectedSinger != null)
            {
               List<KTV> newItems = new List<KTV>();
               Guid singerID = window.SelectedSinger.ID;
               Singer singer = StaticAccessor.OkeDBAccessor.Database.Singer.FirstOrDefault(s => s.ID == singerID);
               //check if database has the singer
               if (singer == null)
               {
                  singer = StaticAccessor.OkeDBAccessor.AddSinger(window.SelectedSinger, false);
                  StaticAccessor.SubmitMyDBChanges();
               }

               KTV newKTV = OkeDBHelper.CloneEntity(KTV) as KTV;
               newKTV.Singer = singer;

               StaticAccessor.OkeDBAccessor.Database.KTV.InsertOnSubmit(newKTV);
               StaticAccessor.SubmitMyDBChanges();

               StaticAccessor.OkeDBAccessor.UpdateMultiSingerMapping(KTV.ID.Value, KTV.ID.Value, null);

               SetSingerData(_ktv);
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }
   }
}
