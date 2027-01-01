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
using System.Windows.Controls.Primitives;
using System.ComponentModel;
using System.Collections.ObjectModel;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ImageContainer.xaml
   /// </summary>
   public partial class ImageCollectionContainer : UserControl, INotifyPropertyChanged
   {
      private static int ImageMinWidth = 120;
      private static int ImageMinHeight = 180;
      private static int ImageMaxRows = 2;
      private static int ImageMaxColumns = 5;

      //private int _endIndex = 0;
      private int _availableHolderCount = 0;

      private ObservableCollection<ImageObject> _images = new ObservableCollection<ImageObject>();
      private List<ImageHolderData> _holderDatas = new List<ImageHolderData>();

      public ImageCollectionContainer()
      {
         InitializeComponent();

         this.DataContextChanged += new DependencyPropertyChangedEventHandler(ImageCollectionContainer_DataContextChanged);

         this.Loaded += new RoutedEventHandler(ImageCollectionContainer_Loaded);

         this.SizeChanged += new SizeChangedEventHandler(ImageCollectionContainer_SizeChanged);
      }

      void ImageCollectionContainer_SizeChanged(object sender, SizeChangedEventArgs e)
      {
         int rows = Convert.ToInt32(pnlHolder.ActualHeight) / ImageMinHeight;
         int cols = Convert.ToInt32(pnlHolder.ActualWidth) / ImageMinWidth;
         if (rows > ImageMaxRows)
            rows = ImageMaxRows;

         if (cols > ImageMaxColumns)
            cols = ImageMaxColumns;

         if (rows != pnlHolder.Rows ||
            cols != pnlHolder.Columns)
         {
            BuildGrid();

            LoadImages();
         }
      }

      void ImageCollectionContainer_Loaded(object sender, RoutedEventArgs e)
      {
         BuildGrid();

         LoadImages();
      }

      void ImageCollectionContainer_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         _images = this.DataContext as ObservableCollection<ImageObject>;

         if (this.IsLoaded)
         {
            BuildGrid();

            LoadImages();
         }
      }

      public void BuildGrid()
      {
         int rows = Convert.ToInt32(pnlHolder.ActualHeight) / ImageMinHeight;
         int cols = Convert.ToInt32(pnlHolder.ActualWidth) / ImageMinWidth;
         if (rows > ImageMaxRows)
            rows = ImageMaxRows;

         if (cols > ImageMaxColumns)
            cols = ImageMaxColumns;

         pnlHolder.Children.Clear();
         pnlHolder.Rows = rows;
         pnlHolder.Columns = cols;

         _availableHolderCount = pnlHolder.Rows * pnlHolder.Columns;

         double cellHeight = pnlHolder.ActualHeight / pnlHolder.Rows;
         double cellWidth = pnlHolder.ActualWidth / pnlHolder.Columns;

         if (cellHeight / cellWidth > 1.5)
         {
            cellHeight = cellWidth * 1.5;
         }
         else
         {
            cellWidth = cellHeight / 1.5;
         }

         //StartIndex = 0;
         //if (_availableHolderCount < _images.Count)
         //   EndIndex = _availableHolderCount - 1;
         //else
         //   EndIndex = _images.Count - 1;

         _holderDatas = new List<ImageHolderData>(_availableHolderCount);

         //ImageHolder.SetNextEffect();
         for (int i = 0; i < _availableHolderCount; i++)
         {
            ImageHolderData data = new ImageHolderData();
            _holderDatas.Add(data);

            ImageHolder holder = new ImageHolder();
            holder.MouseDown += new MouseButtonEventHandler(holder_MouseDown);
            holder.DataContext = data;

            pnlHolder.Children.Add(holder);
         }
      }

      void holder_MouseDown(object sender, MouseButtonEventArgs e)
      {
         if (e.LeftButton == MouseButtonState.Pressed)
         {
         }
      }

      public void LoadImages()
      {
         //ImageHolder.SetNextEffect();

         //int counter = 0;
         //int total = EndIndex - StartIndex + 1;
         //int i = 0;
         //while (i < total)
         //{
         //   _holderDatas[i].ImageFile = _images[StartIndex + i].ImageFile;
         //   _holderDatas[i].Name = _images[StartIndex + i].Name;

         //   counter++;
         //   i++;
         //}

         //for (int j = counter; j < _availableHolderCount - 1; j++)
         //{
         //   _holderDatas[j].IsHidden = true;
         //}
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
