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
    public partial class MyPerformanceDetailWindow : Window
    {
       bool _skipCheckin = false;

        public MyPerformanceDetailWindow()
        {
            InitializeComponent();

            this.Owner = StaticAccessor.KTVRoom;

            if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
               MyPerformanceDetailsControl.IsEnabled = false;

            this.PreviewKeyUp += new KeyEventHandler(MyPerformanceDetailWindow_PreviewKeyUp);
        }

        void MyPerformanceDetailWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
           if (e.Key == Key.Enter ||
              e.Key == Key.Escape)
              e.Handled = true;

           if (e.Key == Key.Enter)
              this.Close();
           else if (e.Key == Key.Escape)
           {
              StaticAccessor.OkeDBAccessor.Database.Refresh(RefreshMode.OverwriteCurrentValues, MyPerformanceDetailsControl.MyPerformance);
              _skipCheckin = true;
              this.Close();
           }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
           if (_skipCheckin)
              return;
                      
            if (MyPerformanceDetailsControl.DetailsChanged)
            {
                MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SaveChangeQuestion,
                   Properties.Resources.N_ItemModified,
                   MessageBoxButton.YesNoCancel,
                   MessageBoxImage.Question);

                if (result == MessageBoxResult.Cancel)
                {
                    e.Cancel = true;
                }
                else if (result == MessageBoxResult.Yes)
                {
                    StaticAccessor.SubmitMyDBChanges();
                }
            }
        }
    }
}
