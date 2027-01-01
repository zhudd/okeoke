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
using OkeOke.Common;
using System.Data.Linq;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for SingerDetailWindow.xaml
    /// </summary>
    public partial class SingerDetailWindow : Window
    {
        public bool ChangeSaved { get; private set; }

        bool _autoSubmit;
        bool _skipCheckin = false;

        public SingerDetailWindow()
        {
            ChangeSaved = false;
            InitializeComponent();

            this.Owner = StaticAccessor.KTVRoom;

            this.ContentRendered += new EventHandler(SingerDetailWindow_ContentRendered);
            this.PreviewKeyUp += new KeyEventHandler(SingerDetailWindow_PreviewKeyUp);

            if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
               SingerDetailsControl.IsEnabled = false;
        }

        void SingerDetailWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
           if (e.Key == Key.Enter ||
              e.Key == Key.Escape)
              e.Handled = true;

           if (e.Key == Key.Enter)
              this.Close();
           else if (e.Key == Key.Escape)
           {
              SingerDetailsControl.cboType.Focus();
              SingerDetailsControl.txtNote.Focus();

              try
              {
                 StaticAccessor.OkeDBAccessor.Database.Refresh(RefreshMode.OverwriteCurrentValues, SingerDetailsControl.Singer);
              }
              catch 
              {
                 //singer may not in database yet.
              }
              _skipCheckin = true;
              this.Close();
           }
        }

        void SingerDetailWindow_ContentRendered(object sender, EventArgs e)
        {
           SingerDetailsControl.txtName.Focus();
        }

        public SingerDetailWindow(bool autoSubmit) :this()
        {
           _autoSubmit = autoSubmit;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
           if (_skipCheckin)
              return;

            SingerDetailsControl.cboType.Focus();
            SingerDetailsControl.txtNote.Focus();
            if (SingerDetailsControl.DetailsChanged)
            {
               //MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SaveChangeQuestion,
               //   Properties.Resources.N_ItemModified,
               //   MessageBoxButton.YesNoCancel,
               //   MessageBoxImage.Question);

               //if (result == MessageBoxResult.Cancel)
               //{
               //    e.Cancel = true;
               //}
               //else if (result == MessageBoxResult.Yes)
               //{
               ChangeSaved = true;
               try
               {
                  SingerDetailsControl.Singer.Version = SingerDetailsControl.Singer.Version == null ? -1 : -Math.Abs(SingerDetailsControl.Singer.Version.Value) - 1;
               }
               catch
               {
                  SingerDetailsControl.Singer.Version = -1;
               }
               if (_autoSubmit)
               {
                  StaticAccessor.SubmitMyDBChanges();
                  DBUpdateManager.ChangeMade();
               }

               try
               {
                  LuceneSearchSinger.Reload((new Common.Data.Singer[] { this.SingerDetailsControl.Singer }).ToList());
                  LuceneSearchKTV.Reload(this.SingerDetailsControl.Singer.KTV.ToList());
               }
               catch 
               {
                  LuceneSearchHelper.RebuildIndex();
               }
               //}
            }
        }
    }
}
