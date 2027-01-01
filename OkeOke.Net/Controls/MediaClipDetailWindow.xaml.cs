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
using System.Data.Linq;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for KTVDetailWindow.xaml
    /// </summary>
    public partial class MediaClipDetailWindow : Window
    {
       bool _skipCheckin = false;

        public MediaClipDetailWindow()
        {
            InitializeComponent();

            this.ContentRendered += new EventHandler(MediaClipDetailWindow_ContentRendered);
            this.PreviewKeyUp += new KeyEventHandler(MediaClipDetailWindow_PreviewKeyUp);

            this.Owner = StaticAccessor.KTVRoom;

            if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
               MediaClipDetailsControl.IsEnabled = false;
        }

        void MediaClipDetailWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
           if (e.Key == Key.Enter ||
              e.Key == Key.Escape)
              e.Handled = true;

           if (e.Key == Key.Enter)
              this.Close();
           else if (e.Key == Key.Escape)
           {
              MediaClipDetailsControl.txtPath.Focus();
              MediaClipDetailsControl.cboLanguage.Focus();

              _skipCheckin = true;
              StaticAccessor.OkeDBAccessor.Database.Refresh(RefreshMode.OverwriteCurrentValues, MediaClipDetailsControl.MediaClip);
              this.Close();
           }
        }

        void MediaClipDetailWindow_ContentRendered(object sender, EventArgs e)
        {
           MediaClipDetailsControl.txtName.Focus();
           MediaClipDetailsControl.txtName.SelectAll();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
           if (_skipCheckin)
              return;

            MediaClipDetailsControl.txtPath.Focus();
            MediaClipDetailsControl.cboLanguage.Focus();
            if (MediaClipDetailsControl.DetailsChanged)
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
               MediaClipDetailsControl.MediaClip.Version = MediaClipDetailsControl.MediaClip.Version == null ? 1 : MediaClipDetailsControl.MediaClip.Version.Value + 1;
               StaticAccessor.SubmitMyDBChanges();
               //}
            }
        }
    }
}
