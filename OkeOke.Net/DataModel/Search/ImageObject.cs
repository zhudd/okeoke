using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.IO;

namespace OkeOke.Net
{
   class ImageObject : INotifyPropertyChanged
   {
      public string ImageFile
      {
         get { return _imageFile; }
         set
         {
            if (!string.IsNullOrEmpty(value) && File.Exists(value))
               _imageFile = value;
            else
               _imageFile = @"D:\dev\testCode\WPFSLFx\WPFSLFx\WPF\Demo_wpf\TransitionImages\0.jpg";

            NotifyOfPropertyChange("ImageFile");
         }
      }
      private string _imageFile;

      public string Name
      {
         get { return _name; }
         set
         {
            _name = value;
            NotifyOfPropertyChange("Name");
         }
      }
      private string _name;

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

   class ImageHolderData : INotifyPropertyChanged
   {
      public string PrevImageFile
      {
         get { return _prevImageFile; }
         set
         {
            if (!string.IsNullOrEmpty(value) && File.Exists(value))
               _prevImageFile = value;
            else
               _prevImageFile = @"D:\dev\testCode\WPFSLFx\WPFSLFx\WPF\Demo_wpf\TransitionImages\0.jpg";

            NotifyOfPropertyChange("PrevImageFile");
         }
      }
      private string _prevImageFile;

      public string ImageFile
      {
         get { return _imageFile; }
         set
         {
            PrevImageFile = _imageFile;
            IsHidden = false;

            if (!string.IsNullOrEmpty(value) && File.Exists(value))
               _imageFile = value;
            else
               _imageFile = @"D:\dev\testCode\WPFSLFx\WPFSLFx\WPF\Demo_wpf\TransitionImages\0.jpg";

            NotifyOfPropertyChange("ImageFile");
         }
      }
      private string _imageFile;

      public string Name
      {
         get { return _name; }
         set
         {
            _name = value;
            NotifyOfPropertyChange("Name");
         }
      }
      private string _name;

      public bool IsHidden
      {
         get { return _isHidden; }
         set
         {
            if (_isHidden != value)
            {
               _isHidden = value;
               NotifyOfPropertyChange("IsHidden");
            }
         }
      }
      private bool _isHidden;

      public bool IsMyFavorite
      {
         get { return _isMyFav; }
         set
         {
            if (_isMyFav != value)
            {
               _isMyFav = value;
               NotifyOfPropertyChange("IsMyFavorite");
            }
         }
      }
      private bool _isMyFav = false;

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
