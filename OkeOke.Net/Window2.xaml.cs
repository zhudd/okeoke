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
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for Window2.xaml
   /// </summary>
   public partial class Window2 
   {
      WinFormMPlayer _mPlayer;

      public Window2()
      {
         InitializeComponent();

         _mPlayer = new WinFormMPlayer(System.IO.Path.Combine(@"mplayer", "mplayer.exe"), AppDomain.CurrentDomain.BaseDirectory);

         _mPlayer.TopLevel = false;
         _mPlayer.IsIntegrated = false;
         playerHost.Child = _mPlayer;
      }

      private void Button_Click(object sender, RoutedEventArgs e)
      {

      }
   }
}
