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

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for MessageBoxEx.xaml
   /// </summary>
   public partial class MessageBoxEx : Window
   {
      public bool DontAskMeAgain { get; set; }

      public MessageBoxResult Result { get; private set; }  

      public MessageBoxEx()
      {
         InitializeComponent();

         this.DataContext = this;
      }

      public static MessageBoxResult Show(string message, string title, out bool dontAskMeAgain)
      {
         return MessageBoxEx.Show(message, title, MessageBoxButton.YesNo, out dontAskMeAgain);
      }

      public static MessageBoxResult Show(string message, string title, MessageBoxButton button, out bool dontAskMeAgain)
      {
         MessageBoxEx window = new MessageBoxEx();
         window.Title = title;
         window.txtMessage.Text = message;
         if (button == MessageBoxButton.OK)
         {
            window.btnNo.Visibility = Visibility.Collapsed;
            window.btnYes.Visibility = Visibility.Collapsed;
         }
         else
         {
            window.btnOK.Visibility = Visibility.Collapsed;
         }
         window.Measure(new Size(640,480));

         window.ShowDialog();
         dontAskMeAgain = window.DontAskMeAgain;
         return window.Result;
      }

      private void btnYes_Click(object sender, RoutedEventArgs e)
      {
         Result = MessageBoxResult.Yes;
         this.Close();
      }

      private void btnNo_Click(object sender, RoutedEventArgs e)
      {
         Result = MessageBoxResult.No;
         this.Close();
      }
   }
}
