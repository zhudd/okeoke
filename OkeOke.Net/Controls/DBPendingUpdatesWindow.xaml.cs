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
using OkeOke.Common.Data;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for DBPendingUpdatesWindow.xaml
   /// </summary>
   public partial class DBPendingUpdatesWindow : Window
   {
      private bool _singerUpdatesChecked = false;

      private Dictionary<KTV, ModifiedKTV> _modifiedKTVs;
      private Dictionary<Singer, ModifiedSinger> _modifiedSingers;

      public DBPendingUpdatesWindow(Dictionary<KTV, ModifiedKTV> modifiedKTVs, Dictionary<Singer, ModifiedSinger> modifiedSingers)
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;

         _modifiedKTVs = modifiedKTVs;
         _modifiedSingers = modifiedSingers;
                  
         lvKTVUpdates.ItemsSource = _modifiedKTVs.Values;

         lvSingerUpdates.ItemsSource = _modifiedSingers.Values;

         this.ContentRendered += new EventHandler(DBPendingUpdatesWindow_ContentRendered);

      }

      void DBPendingUpdatesWindow_ContentRendered(object sender, EventArgs e)
      {
         if(_modifiedKTVs.Values.Count == 0)
            tabSingerUpdates_Selected(this, null);
      }

      private void btnRejectAll_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedKTV item in _modifiedKTVs.Values)
         {
            item.Accepted = false;
         }

         foreach (ModifiedSinger item in _modifiedSingers.Values)
         {
            item.Accepted = false;
         }
      }

      private void btnAcceptAll_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedKTV item in _modifiedKTVs.Values)
         {
            item.Accepted = true;
         }

         foreach (ModifiedSinger item in _modifiedSingers.Values)
         {
            item.Accepted = true;
         }
      }

      private void btnAcceptSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedKTV item in lvKTVUpdates.SelectedItems)
         {
            item.Accepted = true;
         }
      }

      private void btnRejectSelectedKTVs_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedKTV item in lvKTVUpdates.SelectedItems)
         {
            item.Accepted = false;
         }
      }

      private void btnAcceptSelectedSingers_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedSinger item in lvSingerUpdates.SelectedItems)
         {
            item.Accepted = true;
         }
      }

      private void btnRejectSelectedSingers_Click(object sender, RoutedEventArgs e)
      {
         foreach (ModifiedSinger item in lvSingerUpdates.SelectedItems)
         {
            item.Accepted = false;
         }
      }

      private void lvSingerUpdates_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         btnAcceptSelectedSingers.IsEnabled = lvSingerUpdates.SelectedItems.Count > 0;
         btnRejectSelectedSingers.IsEnabled = lvSingerUpdates.SelectedItems.Count > 0;
      }

      private void lvKTVUpdates_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         btnAcceptSelectedKTVs.IsEnabled = lvKTVUpdates.SelectedItems.Count > 0;
         btnRejectSelectedKTVs.IsEnabled = lvKTVUpdates.SelectedItems.Count > 0;
      }

      private void btnClose_Click(object sender, RoutedEventArgs e)
      {
         if (!_singerUpdatesChecked)
         {
            tabSingerUpdates_Selected(this, null);         
         }
         else
            this.Close();
      }
      
      private void tabSingerUpdates_Selected(object sender, RoutedEventArgs e)
      {
         if (!_singerUpdatesChecked)
         {
            tabSingerUpdates.Focus();
            _singerUpdatesChecked = true;

            btnClose.Content = Properties.Resources.N_Close;
         }
      }
   }
}
