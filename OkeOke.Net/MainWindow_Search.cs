using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using OkeOke.Common;
using System.Windows.Media;
using System.Windows.Controls;
using System.ComponentModel;
using OkeOke.ZMPlayer;
using System.Windows.Input;

namespace OkeOke.Net
{
   public partial class MainWindow
   {
      private void OnSearchSettingChanged(object sender, ExecutedRoutedEventArgs e)
      {
         if (!this.IsLoaded)
            return;

         switch (Search.Instance.SelectedSearchType.Key)
         {
            case  SearchType.KTVQuickSearch:
               UpdateKTVSearchResults();
               break;
            case SearchType.Singer:
               UpdateSingerSearchResults();
               break;
            case SearchType.MediaClip:
               UpdateMediaClipSearchResults();
               break;
            case SearchType.MyPerformance:
               UpdateMyPerformanceSearchResults();
               break;
         }
      }

      private void UpdateKTVSearchResults()
      {
         ktvSearchControl.RefreshList(true);
      }

      private void UpdateSingerSearchResults()
      {
         singerSearchControl.RefreshList(true);
      }

      private void UpdateMediaClipSearchResults()
      {
         mediaClipSearchControl.RefreshList(true);
      }

      private void UpdateMyPerformanceSearchResults()
      {
         myperfSearchControl.RefreshList(true);
      }
   }
}
