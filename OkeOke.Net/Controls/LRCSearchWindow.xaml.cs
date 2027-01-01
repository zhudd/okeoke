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
using System.Collections.ObjectModel;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for LRCSearchWindow.xaml
   /// </summary>
   public partial class LRCSearchWindow : Window
   {
      public string SelectedSongName 
      { 
         get 
         {
            if (lvResults.SelectedItem != null && lvResults.SelectedItem is LRCSearchResult)
               return (lvResults.SelectedItem as LRCSearchResult).SongName;
            else
               return null;
         } 
      }

      public string SelectedSingerName
      {
         get
         {
            if (lvResults.SelectedItem != null && lvResults.SelectedItem is LRCSearchResult)
               return (lvResults.SelectedItem as LRCSearchResult).SingerName;
            else
               return null;
         }
      }

      ObservableCollection<LRCSearchResult> _results = new ObservableCollection<LRCSearchResult>();

      int _startIndex = 0;

      public LRCSearchWindow()
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;

         btnOK.IsEnabled = false;

         searchControl.lblResultFound.Visibility = System.Windows.Visibility.Collapsed;
         searchControl.lblResultCount.Visibility = System.Windows.Visibility.Collapsed;
         searchControl.btnShowAll.Visibility = System.Windows.Visibility.Collapsed;

         searchControl.txtFilter.KeyDown += new KeyEventHandler(txtFilter_KeyDown);

         lvResults.ItemsSource = _results;

         lvResults.MouseDoubleClick += new MouseButtonEventHandler(lvResults_MouseDoubleClick);  
         
         this.Loaded += new RoutedEventHandler(LRCSearchWindow_Loaded);

         this.Closing += new System.ComponentModel.CancelEventHandler(LRCSearchWindow_Closing);

         if (StaticAccessor.Configuration.LRCSearchWindowHeight > 0 &&
            StaticAccessor.Configuration.LRCSearchWindowWidth > 0)
         {
            this.Height = StaticAccessor.Configuration.LRCSearchWindowHeight;
            this.Width = StaticAccessor.Configuration.LRCSearchWindowWidth;
         }
      }

      void LRCSearchWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (Math.Abs(StaticAccessor.Configuration.LRCSearchWindowHeight - this.ActualHeight) >1 ||
            Math.Abs(StaticAccessor.Configuration.LRCSearchWindowWidth - this.ActualWidth) >1)
         {
            StaticAccessor.Configuration.LRCSearchWindowHeight = this.ActualHeight;
            StaticAccessor.Configuration.LRCSearchWindowWidth = this.ActualWidth;
            StaticAccessor.Configuration.Save();
         }
      }

      void txtFilter_KeyDown(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Enter)
         {
            btnSearch_Click(this, null);
         }
      }

      void lvResults_MouseDoubleClick(object sender, MouseButtonEventArgs e)
      {
         try
         {
            object item = null;

            item = GetElementFromPoint(lvResults, e.GetPosition(lvResults));

            if (item == null || !(item is LRCSearchResult))
               return;

            lvResults.SelectedItem = item;
            this.DialogResult = true;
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

      private object GetElementFromPoint(ListView box, Point point)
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

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         lvResults.SelectedItem = null;
         this.DialogResult = false;
      }

      private void btnOK_Click(object sender, RoutedEventArgs e)
      {
         this.DialogResult = true;
      }

      void LRCSearchWindow_Loaded(object sender, RoutedEventArgs e)
      {
         searchControl.txtFilter.Focus();

         string error;
         if (!LRCServiceClientWrapper.Initialize(out error))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_FailedToInitLRCService, error),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            this.Close();
         }
      }

      private void lvResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if (lvResults.SelectedItem != null)
         {
            btnOK.IsEnabled = true;

            txtLyrics.Text = (lvResults.SelectedItem as LRCSearchResult).LRC;
         }
         else
            btnOK.IsEnabled = false;
      }

      private void btnSearch_Click(object sender, RoutedEventArgs e)
      {
         _startIndex = 0;

         ReloadList();
      }

      private void ReloadList()
      {
         txtLyrics.Text = string.Empty;
         _results.Clear();

         string[] filters = searchControl.Filters.ToArray();

         if(filters.Length == 0)
            return;

         List<string> filterList = new List<string>();
         if (!searchControl.txtFilter.Text.HasChineseChar())
         {
            filters = searchControl.txtFilter.Text.Split(',');
            for (int i = 0; i < filters.Length; i++)
            {
               if (!string.IsNullOrEmpty(filters[i].Trim()))
                  filterList.Add(filters[i].Trim());
            }
            filters = filterList.ToArray();
            if (filters.Length == 0)
               return;
         }
         else
         {
            for (int i = 0; i < filters.Length; i++)
            {
               try
               {
                  filters[i] = filters[i].ToSimplifiedChinese();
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
         }

         string error;
         LRCSearchResults results = LRCServiceClientWrapper.GetSongs(out error, filters, _startIndex);

         if (results == null ||
            !string.IsNullOrEmpty(results.Error) ||
            !string.IsNullOrEmpty(error))
         {
            if (results != null && !string.IsNullOrEmpty(results.Error))
               error = results.Error;

            MessageBox.Show(string.Format(Properties.Resources.P_FailedToCallLRCService, error),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
         }

         for (int i = 0; i < results.Results.Length; i++)
         {
            results.Results[i].HighlightedLRC = BuildHighlightedLRC(results.Results[i].LRC, filters);
            _results.Add(results.Results[i]);
         }

         if (_results.Count == 0)
         {
            if (_startIndex == 0)
               lblMessage.Content = Properties.Resources.N_NoMatchLRCFound;
            else
               lblMessage.Content = Properties.Resources.N_NoMoreMatchLRCFound;
         }
         else
         {
            lblMessage.Content = string.Format("{0} - {1}", _startIndex + 1, _startIndex + _results.Count);
         }
      }

      private string BuildHighlightedLRC(string lrc, string[] filters)
      {
         try
         {
            string highlight = null;

            lrc = lrc.Replace("\r\n", "  ");

            int index = lrc.ToUpperInvariant().IndexOf(filters[0].ToUpperInvariant());

            int startIndex = index - 10;
            if (startIndex < 0)
               startIndex = 0;
            int count = 30;
            if (startIndex + count > lrc.Length)
               count = lrc.Length - startIndex;

            highlight = string.Format("...{0}...", lrc.Substring(startIndex, count));

            return highlight;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            return null;
         }
      }

      private void btnPageUp_Click(object sender, RoutedEventArgs e)
      {
         _startIndex -= 10;
         if (_startIndex < 0)
            _startIndex = 0;

         ReloadList();
      }

      private void btnPageDown_Click(object sender, RoutedEventArgs e)
      {
         _startIndex += _results.Count;

         ReloadList();
      }
   }
}
