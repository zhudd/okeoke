using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace OkeOke.Net
{
   public class BusyModel : INotifyPropertyChanged
   {
      public bool IsBusy
      {
         get { return _isBusy; }
         set
         {
            if (_isBusy != value)
            {
               //force to disable the keypad
               _canEnterCode = false;
               
               _isBusy = value;
               NotifyOfPropertyChange("IsBusy");
               NotifyOfPropertyChange("CanEnterCode");
            }
         }
      }
      private bool _isBusy;

      public virtual bool CanCancel
      {
         get { return _canCancel; }
         set
         {
            if (_canCancel)
               CancelButtonVisibility = Visibility.Visible;
            else
               CancelButtonVisibility = Visibility.Hidden;

            if (_canCancel != value)
            {
               _canCancel = value;
               NotifyOfPropertyChange("CanCancel");
               NotifyOfPropertyChange("CancelButtonVisibility");
            }
         }
      }
      private bool _canCancel;

      public Visibility CancelButtonVisibility { get; set; }

      public ICommand CancelCommand
      {
         get { return _cancelCommand; }
         set
         {
            if (_cancelCommand != value)
            {
               _cancelCommand = value;
               NotifyOfPropertyChange("CancelCommand");

               if (value != null)
                  CanCancel = true;
            }
         }
      }
      private ICommand _cancelCommand;

      public virtual bool CanEnterCode
      {
         get { return _canEnterCode; }
         set
         {
            if (_canEnterCode != value)
            {
               _canEnterCode = value;
               NotifyOfPropertyChange("CanEnterCode");
            }
         }
      }
      private bool _canEnterCode;

      public string BusyMessage
      {
         get { return _busyMessage; }
         set
         {
            if (_busyMessage != value)
            {
               _busyMessage = value;
               NotifyOfPropertyChange("BusyMessage");
            }
         }
      }
      private string _busyMessage;

      public string LockMessage
      {
         get { return _lockMessage; }
         set
         {
            if (_lockMessage != value)
            {
               _lockMessage = value;
               NotifyOfPropertyChange("LockMessage");
            }
         }
      }
      private string _lockMessage;

      public string ButtonContent
      {
         get { return _buttonText; }
         set
         {
            if (_buttonText != value)
            {
               _buttonText = value;
               NotifyOfPropertyChange("ButtonContent");
            }
         }
      }
      private string _buttonText;

      public BusyModel()
      {
         BusyMessage = Properties.Resources.N_PleaseWait;
         IsBusy = false;
         CanCancel = false;
         CancelButtonVisibility = Visibility.Hidden;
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
