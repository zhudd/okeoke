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
   public partial class KTVRoom
   {
      private void OnSearchSettingChanged(object sender, ExecutedRoutedEventArgs e)
      {
         if (!this.IsLoaded)
            return;

         switch (Search.Instance.SelectedSearchType.Key)
         {
            case SearchType.KTVNameSearch:
               UpdateKTVNameSearchResults();
               break;
            case SearchType.KTVQuickSearch:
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

      private void UpdateKTVNameSearchResults()
      {
         Execute.OnUIThread(new Action(() =>
         {
            KTVNameSearchResult.Instance.MaxSearchResults = KTVNameSearchResult.Instance.DefaultMaxSearchResults;
            ktvNameSearchControl.RefreshList(true);
         }));
      }

      private void UpdateKTVSearchResults()
      {
         Execute.OnUIThread(new Action(() =>
            {
               KTVSearchResult.Instance.MaxSearchResults = KTVSearchResult.Instance.DefaultMaxSearchResults;
               ktvSearchControl.RefreshList(true);
            }));
      }

      private void UpdateSingerSearchResults()
      {
         Execute.OnUIThread(new Action(() =>
            {
               singerSearchControl.RefreshList(true);
            }));
      }

      private void UpdateMediaClipSearchResults()
      {
         Execute.OnUIThread(new Action(() =>
            {
               mediaClipSearchControl.RefreshList(true);
            }));
      }

      private void UpdateMyPerformanceSearchResults()
      {
         Execute.OnUIThread(new Action(() =>
            {
               myperfSearchControl.RefreshList(true);
            }));
      }
   }
}
