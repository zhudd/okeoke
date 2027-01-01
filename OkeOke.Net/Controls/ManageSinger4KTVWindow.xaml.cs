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
using System.ComponentModel;
using OkeOke.Common.Data;
using OkeOke.Common;
using System.IO;
using System.Collections.ObjectModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ManageSinger4KTVWindow.xaml
   /// </summary>
   public partial class ManageSinger4KTVWindow : Window
   {
      ObservableCollection<Singer> _singers = new ObservableCollection<Singer>();

      KTV _ktv = null;
      List<Singer> _originalSingers;
      ObservableCollection<Singer> _ktvSingers = null;

      public ManageSinger4KTVWindow(KTV ktv)
      {
         _ktv = ktv;
         _originalSingers = (from k in StaticAccessor.OkeDBAccessor.Database.KTV.Where(k => k.ID == _ktv.ID) where k.SingerID != null select k.Singer).ToList();
         _ktvSingers = new ObservableCollection<Singer>(_originalSingers);
         
         InitializeComponent();

         btnOK.IsEnabled = false;

         searchControl.FiltersChanged += new EventHandler(searchControl_FiltersChanged);

         lbxResults.ItemsSource = _singers;

         searchControl.lblResultFound.Visibility = System.Windows.Visibility.Collapsed;
         searchControl.lblResultCount.Visibility = System.Windows.Visibility.Collapsed;
         searchControl.btnShowAll.Visibility = System.Windows.Visibility.Collapsed;

         //lbxResults.MouseDoubleClick += new MouseButtonEventHandler(lbxResults_MouseDoubleClick);

         lbxSingers.ItemsSource = _ktvSingers;

         this.Loaded += new RoutedEventHandler(SelectSingerWindow_Loaded);
      }

      void lbxResults_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         try
         {
            object item = null;

            item = GetElementFromPoint(lbxResults, e.GetPosition(lbxResults));

            if (item == null || !(item is Singer))
               return;

            lbxResults.SelectedItem = item;
            this.Close();
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#else
            LocalLog.WriteMessage(ex);
#endif
         }
      }

      private object GetElementFromPoint(ListBox box, Point point)
      {
         try
         {
            UIElement element = (UIElement)box.InputHitTest(point);
            while (true)
            {
               if (element == box)
               {
                  return null;
               }

               object item = box.ItemContainerGenerator.ItemFromContainer(element);
               bool itemFound = !(item.Equals(DependencyProperty.UnsetValue));
               if (itemFound)
               {
                  return item;
               }

               element = (UIElement)VisualTreeHelper.GetParent(element);
            }
         }
         catch (Exception ex)
         {
#if DEBUG
            ExceptionHandler.HandleException(ex);
#endif
            return null;
         }
      }

      void SelectSingerWindow_Loaded(object sender, RoutedEventArgs e)
      {
         //searchControl_FiltersChanged(this, null);
         searchControl.txtFilter.Focus();
      }

      void searchControl_FiltersChanged(object sender, EventArgs e)
      {
         Execute.OnUIThread(() =>
         {
            List<Singer> results = StaticAccessor.OkeDBAccessor.FindSingers(StaticAccessor.OkeDBAccessor.Database.Singer.AsEnumerable(),
               searchControl.Filters, null, OkeDBHelper.AllSingerType.Value, QuickSearchOption.MatchAnySubstring, 50);

            int count = 50 - results.Count;

            if (count > 0)
            {
               List<Singer> resultsInMasterDB = StaticAccessor.OkeDBAccessor.FindSingers(StaticAccessor.OkeDBAccessor.MasterDatabase.Singer.AsEnumerable(),
                  searchControl.Filters, null, OkeDBHelper.AllSingerType.Value, QuickSearchOption.MatchAnySubstring, 50);

               Dictionary<string, string> names = (from s in results
                                                   select s.Name).Distinct().ToDictionary(n => n, n => n);
               foreach (Singer singer in resultsInMasterDB)
               {
                  if (!names.ContainsKey(singer.Name))
                     results.Add(singer);
               }
            }
            _singers.Clear();
            results.ForEach(s => _singers.Add(s));
         });
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         //Save
         StaticAccessor.OkeDBAccessor.SaveKTVSingerChange(_ktv, _ktvSingers.ToList());
         this.DialogResult = true;
         this.Close();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         this.DialogResult = false;
         this.Close();
      }

      private void lbxResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if (lbxResults.SelectedItems.Count == 0)
            btnAdd.IsEnabled = false;
         else
            btnAdd.IsEnabled = true;
      }

      private void lbxSingers_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if (lbxSingers.SelectedItems.Count == 0)
            btnRemove.IsEnabled = false;
         else
            btnRemove.IsEnabled = true;
      }

      private void btnRemove_Click(object sender, RoutedEventArgs e)
      {
         List<Singer> singers = new List<Singer>();
         foreach (Singer singer in lbxSingers.SelectedItems)
         {
            singers.Add(singer);
         }

         singers.ForEach(singer => _ktvSingers.Remove(singer));

         UpdateOKButtonStatus();
      }

      private void btnAdd_Click(object sender, RoutedEventArgs e)
      {
         foreach (Singer singer in lbxResults.SelectedItems)
         {
            if (!_ktvSingers.Contains(singer))
               _ktvSingers.Add(singer);
         }

         UpdateOKButtonStatus();
      }

      private void UpdateOKButtonStatus()
      {
         //test if singers are modified
         if (_ktvSingers.Count != _originalSingers.Count ||
            _ktvSingers.Except(_originalSingers).Count() > 0)
            btnOK.IsEnabled = true;
         else
            btnOK.IsEnabled = false;
      }
   }
}
