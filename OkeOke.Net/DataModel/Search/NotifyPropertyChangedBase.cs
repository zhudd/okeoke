using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;

namespace OkeOke.Net
{
   public class NotifyPropertyChangedBase : INotifyPropertyChanged
   {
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
