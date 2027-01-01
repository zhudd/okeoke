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
using System.ComponentModel;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for GroupVolumeAdjustWindow.xaml
   /// </summary>
   public partial class GroupVolumeAdjustWindow : Window, INotifyPropertyChanged
   {
      public float VolumeAdjust
      {
         get { return _volumeAdjust; }
         set
         {
            _volumeAdjust = value;
            NotifyOfPropertyChange("VolumeAdjust");
         }
      }
      private float _volumeAdjust = 0;

      List<KTV> _selectedKTVs;

      public GroupVolumeAdjustWindow(List<KTV> selectedKTVs)
      {
         InitializeComponent();

         slider.DataContext = this;
         txtValue.DataContext = this;

         txtCount.Text = selectedKTVs.Count.ToString();
         _selectedKTVs = selectedKTVs;
      }

      private void Button_Click(object sender, RoutedEventArgs e)
      {
         float value = StaticAccessor.GetClosestVolumeAdjust(VolumeAdjust);
         _selectedKTVs.ForEach(k => k.VolumeAdjust = value);
         StaticAccessor.SubmitMyDBChanges();

         LuceneSearchKTV.Reload(_selectedKTVs);

         this.Close();
      }

      private void Button_Click_1(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void Button_Click_2(object sender, RoutedEventArgs e)
      {
         VolumeAdjust = 0;
      }

      #region INotifyPropertyChanged
      /// <summary>
      /// Occurs when a property value changes.
      /// </summary>
      public event PropertyChangedEventHandler PropertyChanged = delegate { };

      /// <summary>
      /// Notifies the of property change.
      /// </summary>
      /// <param name="propertyName">Name of the property.</param>
      public void NotifyOfPropertyChange(string propertyName)
      {
         Execute.OnUIThread(() =>
         {
            PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
         });
      }
      #endregion
   }
}
