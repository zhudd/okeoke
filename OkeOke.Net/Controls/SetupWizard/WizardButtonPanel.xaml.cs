using System;
using System.Collections.Generic;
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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for WizardButtonPanel.xaml
   /// </summary>
   public partial class WizardButtonPanel : UserControl
   {
      public event EventHandler GoBack;
      public event EventHandler GoNext;
      public event EventHandler Cancel;
      public event EventHandler Finish;

      public WizardButtonPanel()
      {
         InitializeComponent();
      }

      private void backButton_Click(object sender, RoutedEventArgs e)
      {
         if (GoBack != null)
            GoBack(this, null);
      }

      private void nextButton_Click(object sender, RoutedEventArgs e)
      {
         if (GoNext != null)
            GoNext(this, null);
      }

      private void cancelButton_Click(object sender, RoutedEventArgs e)
      {
         if (Cancel != null)
            Cancel(this, null);
      }

      private void finishButton_Click(object sender, RoutedEventArgs e)
      {
         if (Finish != null)
            Finish(this, null);
      }
   }
}
