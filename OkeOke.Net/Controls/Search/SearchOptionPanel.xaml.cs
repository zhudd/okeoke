using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using OkeOke.Net;
using OkeOke.Net.ValidationRules;
using OkeOke.Net.Converters;
using System.Diagnostics;
using System.Windows.Controls.Primitives;
using System.Reflection;
using OkeOke.Net.DataModel;
using Microsoft.International.Converters.TraditionalChineseToSimplifiedConverter;
using System.Threading;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for SearchOptionPanel.xaml
   /// </summary>
   public partial class SearchOptionPanel : UserControl
   {
      public string FilterString
      {
         get { return txtFilter.Text; }
         set
         {
            if (_textBoxInAutoComplete != null &&
               _textBoxInAutoComplete.SelectionLength > 0)
               _textBoxInAutoComplete.SelectionLength = 0;
            txtFilter.Text = value;
            if (_textBoxInAutoComplete != null &&
               _textBoxInAutoComplete.SelectionLength > 0)
               _textBoxInAutoComplete.SelectionLength = 0;
         }
      }

      private HandwritingRecognizer _recognizer;
      private MacLabel _handWriting;

      private TextBox _textBoxInAutoComplete = null;

      public SearchOptionPanel()
      {
         InitializeComponent();

         this.DataContext = Search.Instance;
         searchType.DataContext = Search.Instance;

         if (StaticAccessor.HandwritingSupported)
         {
            //       <l:MacLabel x:Name="handwriting" Grid.Column="1" Width="Auto" LabelBackground="#FFB0C4DE"  
            //            HorizontalContentAlignment="Center" VerticalContentAlignment="Center"  >
            //    <l:MacLabel.LabelContent>
            //        <Image Source="..\themes\images\pen2.png" />
            //    </l:MacLabel.LabelContent>
            //    <l:MacLabel.PopupContent>
            //        <l:HandwritingRecognizer  Opacity="0.95" />
            //    </l:MacLabel.PopupContent>
            //</l:MacLabel>

            MacLabel handwriting = new MacLabel();
            handwriting.Visibility = System.Windows.Visibility.Visible;
            handwriting.Width = 56;
            handwriting.Height = double.NaN;
            handwriting.SetValue(MacLabel.LabelBackgroundProperty, new SolidColorBrush(Color.FromArgb(0x0f, 0xff, 0xff, 0xff)));
            //handwriting.BackgroundLayer.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(0xFF, 0xB0, 0xC4, 0xDE)));
            //handwriting.BackgroundLayer.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(0xff, 0x53, 0x53, 0x53)));
            Image image = new Image();
            ImageSourceConverter imgs = new ImageSourceConverter();
            image.SetValue(Image.SourceProperty, imgs.ConvertFromString(
                  "pack://application:,,,/OkeOke.net;component/themes/images/pen2.png"));
            handwriting.SetValue(MacLabel.LabelContentProperty, image);
            _recognizer = new HandwritingRecognizer();
            _recognizer.Opacity = 0.95;
            handwriting.SetValue(MacLabel.PopupContentProperty, _recognizer);
            recognizerHolder.Children.Add(handwriting);
            handwriting.SetValue(Grid.ColumnProperty, 1);
            _handWriting = handwriting;

            _recognizer = handwriting.PopupContent as HandwritingRecognizer;

            _recognizer.RaiseInkEvent += new EventHandler<HandwritingRecognizer.InkEventArgs>(recognizer_RaiseInkEvent);
            _recognizer.RaiseClearEvent += new EventHandler(_recognizer_RaiseClearEvent);
            _recognizer.RaiseDeleteEvent += new EventHandler(_recognizer_RaiseDeleteEvent);
            _recognizer.RaiseHideEvent += new EventHandler(_recognizer_RaiseHideEvent);
         }

         UpdateBinding();

         singerOptionPanel.DataContext = Search.Instance.SingerSearchOption;
         mediaClipOptionPanel.DataContext = Search.Instance.MediaClipSearchOption;
         myperfOptionPanel.DataContext = Search.Instance.MyPerformanceSearchOption;

         CommandBinding bChar = new CommandBinding(VirtualKeyboardControl.CharButtonPressedCommand, OnCharButtonPressed);
         CommandBinding bEnter = new CommandBinding(VirtualKeyboardControl.EnterButtonPressedCommand, OnEnterButtonPressed);
         CommandBinding bClear = new CommandBinding(VirtualKeyboardControl.ClearButtonPressedCommand, OnClearButtonPressed);
         CommandBinding bDelete = new CommandBinding(VirtualKeyboardControl.DeleteButtonPressedCommand, OnDeleteButtonPressed);
         CommandBinding bSpace = new CommandBinding(VirtualKeyboardControl.SpaceButtonPressedCommand, OnSpaceButtonPressed);

         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bChar);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bEnter);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bClear);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bDelete);
         CommandManager.RegisterClassCommandBinding(typeof(VirtualKeyboardControl), bSpace);

         txtFilter.FilterMode = AutoCompleteFilterMode.Custom;//.StartsWithOrdinal;
         txtFilter.ItemFilter = new AutoCompleteFilterPredicate<object>(GetSearchStrings);

         this.Loaded += new RoutedEventHandler(SearchOptionPanel_Loaded);

         vkeyboard.popup1.LostFocus += new RoutedEventHandler(popup1_LostFocus);
      }

      public void UpdateBinding()
      {
         if (Search.Instance.SelectedSearchType.Key == SearchType.KTVNameSearch)
         {
            selectedKTVType.DataContext = Search.Instance.KTVNameSearchOption;
            selectedKTVTag.DataContext = Search.Instance.KTVNameSearchOption;
            selectedLanguage.DataContext = Search.Instance.KTVNameSearchOption;
            selectedSingerTag4KTV.DataContext = Search.Instance.KTVNameSearchOption;
            selectedSingerType4KTV.DataContext = Search.Instance.KTVNameSearchOption;
         }
         else
         {
            selectedKTVType.DataContext = Search.Instance.KTVSearchOption;
            selectedKTVTag.DataContext = Search.Instance.KTVSearchOption;
            selectedLanguage.DataContext = Search.Instance.KTVSearchOption;
            selectedSingerTag4KTV.DataContext = Search.Instance.KTVSearchOption;
            selectedSingerType4KTV.DataContext = Search.Instance.KTVSearchOption;
         }
      }

      void _recognizer_RaiseHideEvent(object sender, EventArgs e)
      {
         _handWriting.IsMouseOverMe = false;
      }

      void popup1_LostFocus(object sender, RoutedEventArgs e)
      {
         //throw new NotImplementedException();
      }

      void SearchOptionPanel_Loaded(object sender, RoutedEventArgs e)
      {
         try
         {
            _textBoxInAutoComplete = txtFilter.Template.FindName("Text", txtFilter) as TextBox;
            if (_textBoxInAutoComplete == null)
               LocalLog.WriteMessage("Error! _textBoxInAutoComplete is null!");
            ListBox box = txtFilter.Template.FindName("Selector", txtFilter) as ListBox;

            box.PreviewMouseLeftButtonDown += new MouseButtonEventHandler(Selector_MouseLeftButtonDown);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      bool GetSearchStrings(string search, object value)
      {
         if (!StaticAccessor.Configuration.ShowSearchHistory)
            return false;

         if (string.IsNullOrEmpty(search.Trim()))
            return true;
         else if (value.ToString().StartsWith(search.Trim(), StringComparison.InvariantCultureIgnoreCase))
            return true;

         return false;

      }

      #region handwriting recognizer
      void _recognizer_RaiseDeleteEvent(object sender, EventArgs e)
      {
         try
         {
            if (txtFilter != null && !string.IsNullOrEmpty(txtFilter.Text) && txtFilter.Text.Length > 0)
               txtFilter.Text = txtFilter.Text.Substring(0, txtFilter.Text.Length - 1);
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      void _recognizer_RaiseClearEvent(object sender, EventArgs e)
      {
         if (txtFilter != null && !string.IsNullOrEmpty(txtFilter.Text))
            txtFilter.Text = string.Empty;
      }

      private void txtFilter_TextChanged(object sender, RoutedEventArgs e)
      //private void txtFilter_TextChanged(object sender, TextChangedEventArgs e)
      {
         if (txtFilter.Tag != null && txtFilter.Tag.ToString() == VirtualKeyboard.VKeyboardAction)
            return;

         string filter = txtFilter.Text;
         if (!string.IsNullOrEmpty(filter) &&
            filter.HasChineseChar() &&
            !StaticAccessor.Configuration.IsUINoneChinese)
         {
            if (AdminSetting.Instance.IsCommercialMode)
            {
               filter = ChineseConverter.Convert(filter, ChineseConversionDirection.TraditionalToSimplified);
            }
            else
            {
               filter = ChineseConverter.Convert(filter,
                     StaticAccessor.Configuration.IsUITraditionalChinese ?
                     ChineseConversionDirection.SimplifiedToTraditional :
                     ChineseConversionDirection.TraditionalToSimplified);
            }
         }

         List<string> filters = SearchHelper.ParseSearchString(filter);

         Search.Instance.FilterString = filter;
         Search.Instance.Filters = filters;

         if (txtFilter.Text == null ||
            txtFilter.Text.Trim() == string.Empty)
            txtFilter_GotFocus(this, null);

         if (AdminSetting.Instance.IsCommercialMode)
         {
            if (txtFilter.Text == AdminSetting.Instance.SecretExitCode)
               StaticAccessor.KTVRoom.Close();
            else if (txtFilter.Text == AdminSetting.Instance.SecretConfigurationCode)
               StaticAccessor.KTVRoom.OnConfigureApp(this, null);
            else if (txtFilter.Text == AdminSetting.Instance.SecretFileBrowserCode)
            {
               System.Windows.Forms.OpenFileDialog dlg = new System.Windows.Forms.OpenFileDialog();
               dlg.ShowDialog();
            }
         }
      }

      void recognizer_RaiseInkEvent(object sender, HandwritingRecognizer.InkEventArgs e)
      {
         if (txtFilter.Text == null)
            txtFilter.Text = e.Message;
         else
            txtFilter.Text += e.Message;
      }
      #endregion

      #region listbox helper, hide popup
      private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if ((e.RemovedItems == null ||e.RemovedItems.Count == 0) && 
            (e.AddedItems == null || e.AddedItems.Count == 0))
            return;

         txtFilter.TextChanged -= new RoutedEventHandler(txtFilter_TextChanged);
         try
         {
            BaseSearchOption searchOption = null;
            switch (((KeyValuePair<SearchType, string>)e.AddedItems[0]).Key)
            {
               case SearchType.KTVQuickSearch:
                  searchOption = Search.Instance.KTVSearchOption;
                  break;
               case SearchType.KTVNameSearch:
                  searchOption = Search.Instance.KTVNameSearchOption;
                  break;
               case SearchType.Singer:
                  searchOption = Search.Instance.SingerSearchOption;
                  break;
               case SearchType.MediaClip:
                  searchOption = Search.Instance.MediaClipSearchOption;
                  break;
               case SearchType.MyPerformance:
                  searchOption = Search.Instance.MyPerformanceSearchOption;
                  break;
            }
            txtFilter.Text = searchOption.CachedFilterString;

            //prevent the list being reloaded
            bool resetCancel = !Search.Instance.CancelSearchOptionChangedEvent;
            if (resetCancel)
            {
               Search.Instance.CancelSearchOptionChangedEvent = true;
            }
            txtFilter_TextChanged(this, null);
            if (resetCancel)
               Search.Instance.CancelSearchOptionChangedEvent = false;

            Debug.WriteLine(string.Format("{0} {1}", searchOption.GetType(), txtFilter.Text));
         }
         catch { }
         txtFilter.TextChanged += new RoutedEventHandler(txtFilter_TextChanged);
      }

      private void ListBoxHidePopup_MouseUp(object sender, MouseButtonEventArgs e)
      {
         DependencyObject parent = sender as DependencyObject;
         while (!(parent is System.Windows.Controls.ContentPresenter) ||
           (parent is System.Windows.Controls.ContentPresenter &&
           (parent as System.Windows.Controls.ContentPresenter).Name != "PART_PopupContentPresenter"))
            parent = VisualTreeHelper.GetParent(parent);

         //border
         parent = VisualTreeHelper.GetParent(parent);

         //Grid
         parent = VisualTreeHelper.GetParent(parent);

         //popup
         parent = LogicalTreeHelper.GetParent(parent);

         if (StaticAccessor.Configuration.ClickOpenPopupMenu)
         {
            ((parent as System.Windows.Controls.Primitives.Popup).PlacementTarget as MacLabel).popup1.IsOpen = false;
         }
         else
         {
            ((parent as System.Windows.Controls.Primitives.Popup).PlacementTarget as MacLabel).IsMouseOverMe = false;
         }
      }
      #endregion

      private void btnSelectAll_Click(object sender, RoutedEventArgs e)
      {
         DependencyObject parent = sender as DependencyObject;
         while (!(parent is ListBox))
            parent = VisualTreeHelper.GetParent(parent);
         (parent as ListBox).SelectedItem = null;

         ListBoxHidePopup_MouseUp(parent, null);
      }

      private void btnSelectAllSinger_Click(object sender, RoutedEventArgs e)
      {
         selectedSinger.IsMouseOverMe = false;
         Search.Instance.KTVSearchOption.SelectedSinger = null;
      }

      private void btnClearOption_Click(object sender, RoutedEventArgs e)
      {
         txtFilter.Text = string.Empty;
         Search.Instance.SelectedNameLetterCount = null;
         switch (Search.Instance.SelectedSearchType.Key)
         {
            case SearchType.KTVQuickSearch:
               Search.Instance.KTVSearchOption.ClearOptions();
               break;
            case SearchType.KTVNameSearch:
               Search.Instance.KTVNameSearchOption.ClearOptions();
               break;
            case SearchType.KTVSearchBySinger:
               break;
            case SearchType.MediaClip:
               Search.Instance.MediaClipSearchOption.ClearOptions();
               break;
            case SearchType.MyPerformance:
               Search.Instance.MyPerformanceSearchOption.ClearOptions();
               break;
            case SearchType.Singer:
               Search.Instance.SingerSearchOption.ClearOptions();
               break;
         }
      }

      private void OnCharButtonPressed(object s, ExecutedRoutedEventArgs e)
      {
         if ((e.Source as Button).Content is Grid)
         {
            var content = (e.Source as Button).Content as DependencyObject;
            while (content != null &&
                     !(content is TextBlock) &&
                     !(content is StackPanel))
               content = VisualTreeHelper.GetChild(content, 0);
            if (content is TextBlock)
            {
               txtFilter.Text += (content as TextBlock).Text;
            }
            else if (content is StackPanel)
            {
               string py = OkeOke.SDK.PinYinHelper.MapZhuYin(((content as StackPanel).Children[1] as TextBlock).Text);
               txtFilter.Text += py;
            }
         }
         else
         {
            txtFilter.Text = string.Format("{0}{1}", txtFilter.Text, (e.Source as Button).Content.ToString());
         }
      }

      private void OnEnterButtonPressed(object s, ExecutedRoutedEventArgs e)
      {
         vkeyboard.IsMouseOverMe = false;
      }

      private void OnClearButtonPressed(object s, ExecutedRoutedEventArgs e)
      {
         txtFilter.Text = string.Empty;
      }

      private void OnDeleteButtonPressed(object s, ExecutedRoutedEventArgs e)
      {
         if (string.IsNullOrEmpty(txtFilter.Text))
            return;

         int length = txtFilter.Text.Length;
         txtFilter.Text = txtFilter.Text.Substring(0, length - 1);
      }

      private void OnSpaceButtonPressed(object s, ExecutedRoutedEventArgs e)
      {
         txtFilter.Text = string.Format("{0}{1}", txtFilter.Text, " ");
      }

      private void VirtualKeyboardControl_Loaded(object sender, RoutedEventArgs e)
      {

      }

      //private void ExecutedButtonPressedCommand(object s, ExecutedRoutedEventArgs e)
      //  {
      //      //TODO
      //      VirtualKeyboard kbd = s as VirtualKeyboard;
      //      if (kbd != null)
      //      {
      //          if (e.Command == CharButtonPressedCommand)
      //          {
      //              kbd.Input += (e.Source as Button).Content;
      //          }
      //          else if (e.Command == ClearButtonPressedCommand)
      //          {
      //              kbd.Input = string.Empty;
      //          }
      //          else if (e.Command == EnterButtonPressedCommand)
      //          {
      //              //kbd.Input = default(string);
      //              kbd.Hide();
      //              kbd.RaiseEnterEvent();
      //          }
      //          else if (e.Command == DeleteButtonPressedCommand)
      //          {
      //              kbd.Input = !string.IsNullOrEmpty(kbd.Input) ? kbd.Input.Substring(0, kbd.Input.Length - 1) : string.Empty;
      //          }
      //          else if (e.Command == SpaceButtonPressedCommand)
      //          {
      //              kbd.Input += " ";
      //          }
      //          else
      //          {
      //              throw (new NotImplementedException());
      //          }
      //      }

      public void ForceDropDownHide()
      {
         try
         {
            searchType.IsMouseOverMe = false;
            vkeyboard.IsMouseOverMe = false;
            mlWordCount.IsMouseOverMe = false;
            selectedKTVTag.IsMouseOverMe = false;
            selectedKTVType.IsMouseOverMe = false;
            selectedLanguage.IsMouseOverMe = false;
            selectedSinger.IsMouseOverMe = false;
            selectedSingerTag4KTV.IsMouseOverMe = false;
            selectedSingerType4KTV.IsMouseOverMe = false;
            mediaClipTag.IsMouseOverMe = false;
            myperfTag.IsMouseOverMe = false;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      private void btnSearchLRC_Click(object sender, RoutedEventArgs e)
      {
         LRCSearchWindow window = new LRCSearchWindow();
         if (window.ShowDialog().GetValueOrDefault(false) &&
            !string.IsNullOrEmpty(window.SelectedSingerName) &&
            !string.IsNullOrEmpty(window.SelectedSongName))
         {
            btnClearOption_Click(this, null);

            string singer = window.SelectedSingerName;
            if (singer.Contains("&"))
               singer = singer.Substring(0, singer.IndexOf('&'));

            string filter = string.Format("{0} {1}", window.SelectedSongName, singer);
            txtFilter.Text = filter;
         }
      }

      private void txtFilter_GotFocus(object sender, RoutedEventArgs e)
      {
         if (!StaticAccessor.Configuration.ShowSearchHistory)
            return;

         try
         {
            List<string> filters = (from s in StaticAccessor.OkeDBAccessor.SearchHistoriesAll
                                    where s.Type == (int)Search.Instance.SelectedSearchType.Key
                                    orderby -s.Count
                                    select s.Filter).Take(20).ToList();

            txtFilter.ItemsSource = filters;

            if (txtFilter.Text == string.Empty)
               txtFilter.Text = " ";

            MethodInfo dynMethod = txtFilter.GetType().GetMethod("RefreshView", BindingFlags.NonPublic | BindingFlags.Instance);
            dynMethod.Invoke(txtFilter, null);

            Popup popup = txtFilter.Template.FindName("Popup", txtFilter) as Popup;
            popup.IsOpen = true;
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void txtFilter_LostFocus(object sender, RoutedEventArgs e)
      {
         if (!StaticAccessor.Configuration.ShowSearchHistory)
            return;

         try
         {
            Popup popup = txtFilter.Template.FindName("Popup", txtFilter) as Popup;
            bool f = popup.IsFocused;

            ListBox box = txtFilter.Template.FindName("Selector", txtFilter) as ListBox;
            bool f2 = box.IsFocused;

            popup.IsOpen = false;

         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private void Selector_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         try
         {
            ListBox box = txtFilter.Template.FindName("Selector", txtFilter) as ListBox;
            var item = GetElementFromPoint(box, e.GetPosition(box));
            if (item != null)
            {
               txtFilter.Text = item.ToString();

               mlWordCount.Focus();
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
      }

      private object GetElementFromPoint(ListBox box, Point point)
      {
         try
         {
            UIElement element = (UIElement)box.InputHitTest(point);
            while (true)
            {
               if (element == box)
               {
                  return null;
               }

               object item = box.ItemContainerGenerator.ItemFromContainer(element);
               bool itemFound = !(item.Equals(DependencyProperty.UnsetValue));
               if (itemFound)
               {
                  return item;
               }

               element = (UIElement)VisualTreeHelper.GetParent(element);
            }
         }
         catch
         {
            return null;
         }
      }

      private void btnHelp_Click(object sender, RoutedEventArgs e)
      {
         HelpWindow window = new HelpWindow();
         window.Owner = StaticAccessor.KTVRoom;
         window.ShowDialog();
      }

      private void btnGoBack_Click(object sender, RoutedEventArgs e)
      {
         OkeOke.Net.DataModel.SearchOptionHistory.Instance.GoBack();
      }

      private void btnGoNext_Click(object sender, RoutedEventArgs e)
      {
         OkeOke.Net.DataModel.SearchOptionHistory.Instance.GoNext();
      }

      private void GoToContextMenu_Click(object sender, RoutedEventArgs e)
      {
         MenuItem item = e.OriginalSource as MenuItem;
         if (item != null)
         {
            SearchOption option = item.DataContext as SearchOption;
            if (option != null)
               SearchOptionHistory.Instance.GoTo(option);
         }
      }

      private void txtFilter_KeyDown(object sender, KeyEventArgs e)
      {
         if (e.Key == Key.Escape)
         {
            txtFilter.Text = string.Empty;
         }
      }

      int _keyLock = 0;
      private void btnClearFilterText_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if (0 == Interlocked.CompareExchange(ref _keyLock, 1, 0))
            {
               txtFilter.Text = string.Empty;

               FocusManager.SetFocusedElement(this, txtFilter);
               txtFilter.Focus();
               Key key = Key.Enter;                    // Key to send
               var target = Keyboard.FocusedElement;    // Target element
               RoutedEvent routedEvent = Keyboard.KeyDownEvent; // Event to send

               target.RaiseEvent(
                   new KeyEventArgs(
                       Keyboard.PrimaryDevice,
                       PresentationSource.FromVisual(txtFilter),
                       0,
                       key) { RoutedEvent = routedEvent }
               );
            }
         }
         catch { }
         finally
         {
            _keyLock = 0;
         }
      }

      private void btnManageUser_Click(object sender, RoutedEventArgs e)
      {
         UserManagementWindow window = new UserManagementWindow();
         window.Owner = StaticAccessor.KTVRoom;
         window.ShowDialog();
      }
   }
}
