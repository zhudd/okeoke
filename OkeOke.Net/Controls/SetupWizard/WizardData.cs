namespace OkeOke.Net.Controls
{
   using System;

   /// <summary>
   /// Data that is collected by the wizard
   /// </summary>
   public class WizardData : NotifyPropertyChangedBase
   {       
      #region browse buttons
      public bool CanGoBack
      {
         get { return _canGoBack; }
         set
         {
            if (_canGoBack != value)
            {
               _canGoBack = value;
               NotifyOfPropertyChange("CanGoBack");
            }
         }
      } private bool _canGoBack;

      public bool CanGoNext
      {
         get { return _canGoNext; }
         set
         {
            if (_canGoNext != value)
            {
               _canGoNext = value;
               NotifyOfPropertyChange("CanGoNext");
            }
         }
      } private bool _canGoNext;

      public bool CanCancel
      {
         get { return _canCancel; }
         set
         {
            if (_canCancel != value)
            {
               _canCancel = value;
               NotifyOfPropertyChange("CanCancel");
            }
         }
      } private bool _canCancel;

      public bool CanFinish
      {
         get { return _canFinish; }
         set
         {
            if (_canFinish != value)
            {
               _canFinish = value;
               NotifyOfPropertyChange("CanFinish");
            }
         }
      } private bool _canFinish;

      #endregion

      public bool AddKTV { get; set; }

      public bool AddMediaClip { get; set; }

      public static WizardData Instance = new WizardData();

      public WizardData()
      {
         AddKTV = false;
         AddMediaClip = false;
      }
   }
}
