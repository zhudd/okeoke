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
using System.ComponentModel;
using OkeOke.Common.Data;
using OkeOke.Common;
using System.IO;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for WorkInProgressWindow.xaml
   /// </summary>
   public partial class WorkInProgressWindow : Window
   {
      public WorkInProgressWindow(string description, bool canCancel)
      {
         InitializeComponent();

         txtDescription.Text = description;
         if (!canCancel)
            cancelPanel.Visibility = System.Windows.Visibility.Collapsed;
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {

      }
   }
}
