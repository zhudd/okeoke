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
using OkeOke.Net.Utilities;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for ConfigShortcutWindow.xaml
   /// </summary>
   public partial class ConfigShortcutWindow : Window
   {
      bool _changed = false;

      Dictionary<ShortcutAction, string> _localizedShortcutNames = new Dictionary<ShortcutAction, string>();

      List<Key> _disabledKeys = new List<Key>();

      Brush _txtBrush;

      public ConfigShortcutWindow()
      {
         InitializeComponent();

         this.Owner = StaticAccessor.KTVRoom;

         Grid[] grids = new Grid[] {grid1, grid2, grid3 };
         foreach (Grid grid in grids)
         {
            foreach (UIElement element in grid.Children)
            {
               if (element is TextBox)
               {
                  (element as TextBox).KeyUp += new KeyEventHandler(txtKey_KeyUp);
                  (element as TextBox).GotFocus += new RoutedEventHandler(txtKey_GotFocus);
                  (element as TextBox).LostFocus += new RoutedEventHandler(txt_LostFocus);

                  (element as TextBox).Text = Shortcuts.Actions.First(pair => "txt" + pair.Value.ToString() == (element as TextBox).Name).Key.ToString();
               }
               else if(element is TextBlock)
               {
                  var controls = ((element as TextBlock).Parent as Grid).GetElements<UIElement>(Grid.GetRow(element as TextBlock), Grid.GetColumn(element as TextBlock) - 1);

                  if (controls.Count == 1 && controls[0] is TextBox)
                  {
                     _localizedShortcutNames.Add((ShortcutAction)Enum.Parse(typeof(ShortcutAction), (controls[0] as TextBox).Name.Substring(3)), (element as TextBlock).Text);
                  }
               }
            }
         }

         Shortcuts.LocalizedShortcutNames = _localizedShortcutNames;

         _disabledKeys.Add(Key.Tab);
         _disabledKeys.Add(Key.Enter);
         _disabledKeys.Add(Key.Up);
         _disabledKeys.Add(Key.Down);
         _disabledKeys.Add(Key.Left);
         _disabledKeys.Add(Key.Right);
         _disabledKeys.Add(Key.PageDown);
         _disabledKeys.Add(Key.PageUp);

         this.KeyUp += new KeyEventHandler(ConfigShortcutWindow_KeyUp);

         _txtBrush = textBlock.Foreground;
      }

      void ConfigShortcutWindow_KeyUp(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Enter)
         {
            e.Handled = true;
            this.Close();
         }
         else
            e.Handled = false;
      }

      private void txtKey_KeyUp(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Enter)
            return;

         TextBox txt = sender as TextBox;

         if (txt.IsReadOnly)
         {
            e.Handled = true;
            return;
         }

         if (_disabledKeys.Contains(e.Key))
         {
            e.Handled = true;
            MessageBox.Show(Properties.Resources.N_KeyDisabledDetail, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            
            return;
         }

         //find the shortcut and update
         KeyValuePair<Key, ShortcutAction>? replacedAction = null;
         if (Shortcuts.UpdateShortcut(e.Key, txt.Name.Substring(3), out replacedAction))
         {
            txt.Text = e.Key.ToString();
            if (replacedAction != null)
            {
               Grid[] grids = new Grid[] { grid1, grid2, grid3 };
               foreach (Grid grid in grids)
               {
                  foreach (UIElement element in grid.Children)
                  {
                     if (element is TextBox && (element as TextBox).Name == "txt"+replacedAction.Value.Value.ToString())
                     {
                        (element as TextBox).Text = replacedAction.Value.Key.ToString();
                     }
                  }
               }
            }
            _changed = true;
         }
      }

      private void txtKey_GotFocus(object sender, RoutedEventArgs e)
      {
         var controls = ((sender as TextBox).Parent as Grid).GetElements<UIElement>(Grid.GetRow(sender as UIElement), Grid.GetColumn(sender as UIElement) + 1);

         foreach (UIElement element in controls)
         {
            if (element is TextBlock)
            {
               (element as TextBlock).FontWeight = FontWeights.Bold;
               (element as TextBlock).Foreground = Brushes.Red;
            }
         }
      }

      private void txt_LostFocus(object sender, RoutedEventArgs e)
      {
         var controls = ((sender as TextBox).Parent as Grid).GetElements<UIElement>(Grid.GetRow(sender as UIElement), Grid.GetColumn(sender as UIElement) + 1);

         foreach (UIElement element in controls)
         {
            if (element is TextBlock)
            {
               (element as TextBlock).FontWeight = FontWeights.Normal;
               (element as TextBlock).Foreground = _txtBrush; //Brushes.Black;
            }
         }
      }

      private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         //save settings
         if(_changed)
            Shortcuts.Save();
      }

      private void btnClose_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }

      private void btnReset_Click(object sender, RoutedEventArgs e)
      {
         MessageBoxResult result = MessageBox.Show(Properties.Resources.N_AreYouSureToLoadDefaultShortcuts, Properties.Resources.N_AreYouSure, MessageBoxButton.YesNo, MessageBoxImage.Question);
         if (result == MessageBoxResult.No)
            return;

         Shortcuts.LoadDefault();
         _changed = false;

         Grid[] grids = new Grid[] { grid1, grid2, grid3 };
         foreach (Grid grid in grids)
         {
            foreach (UIElement element in grid.Children)
            {
               if (element is TextBox)
               {
                  (element as TextBox).Text = Shortcuts.Actions.First(pair => "txt" + pair.Value.ToString() == (element as TextBox).Name).Key.ToString();
               }
            }
         }

      }
   }
}