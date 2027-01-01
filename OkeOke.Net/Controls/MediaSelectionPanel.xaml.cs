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
using System.Windows.Navigation;
using System.Windows.Shapes;
using OkeOke.SDK.Controls;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for MediaSelectionPanel.xaml
    /// </summary>
    public partial class MediaSelectionPanel : UserControl
    {
        public OkeDBAccessor OkeDBAccessor
        {
            set 
            {
                pnlSearchKTV.OkeDBAccessor = value;

                pnlAdvSearchKTV.OkeDBAccessor = value;

                pnlSearchMediaClip.OkeDBAccessor = value;

                pnlSearchMyPerform.OkeDBAccessor = value;
            }
        }

        public MediaSelectionPanel()
        {
            InitializeComponent();
        }

        private void TabOpened(object source, RoutedEventArgs args)
        {
            TabItem theTab = args.Source as TabItem; // get the chosen tab
            ((UIElement)theTab.Content).Visibility = Visibility.Visible; // show its contents
            theTab.Visibility = Visibility.Visible; // show the tab itself
            theTab.IsSelected = true; // select it
        }

        private void TabClosed(object source, RoutedEventArgs args)
        {
            ClosableTabItem tabItem = (ClosableTabItem)args.Source; // get chosen tab
            ((UIElement)tabItem.Content).Visibility = Visibility.Collapsed; // collapse tab contents
            tabItem.Visibility = Visibility.Collapsed; // collapse tab
            tabItem.CIsVisible = false; // WPF bug workaround: set the binded property to false, as to change the IsChecked status

            if (tbcSearchSelect.SelectedItem == tabItem)
            { // if no visible tab is selected
                // first, try to find a visible tab after the just-collapsed-tab
                for (int newIndex = tbcSearchSelect.Items.IndexOf(tabItem) + 1;
                        newIndex < tbcSearchSelect.Items.Count; newIndex++)
                {
                    TabItem newSelectedItem = tbcSearchSelect.Items.GetItemAt(newIndex) as TabItem;
                    if (newSelectedItem != null && newSelectedItem.Visibility == Visibility.Visible)
                    {
                        newSelectedItem.IsSelected = true;
                        return; // a visible tab has been selected
                    }
                }
                // second, try to find a visible tab before it
                for (int newIndex = tbcSearchSelect.Items.IndexOf(tabItem) - 1;
                        newIndex >= 0; newIndex--)
                {
                    TabItem newSelectedItem = tbcSearchSelect.Items.GetItemAt(newIndex) as TabItem;
                    if (newSelectedItem != null && newSelectedItem.Visibility == Visibility.Visible)
                    {
                        newSelectedItem.IsSelected = true;
                        return; // a visible tab has been selected
                    }
                }
            }
        }
    }
}
