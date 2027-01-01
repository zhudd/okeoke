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
using System.Windows.Threading;
using Microsoft.Ink;
using System.Windows.Ink;
using System.Drawing;
using System.IO;
using System.Diagnostics;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for HandwritingRecognizer.xaml
   /// </summary>
   public partial class HandwritingRecognizer : UserControl
   {
      private DispatcherTimer _timer = null;
      private RecognizerContext _recoContext = null;
      private Ink _currentInk = null;
      private static Recognizers _recognizers = null;

      private static bool _instanceUpdated = false;

      public event EventHandler<InkEventArgs> RaiseInkEvent;
      public event EventHandler RaiseClearEvent;
      public event EventHandler RaiseDeleteEvent;
      public event EventHandler RaiseHideEvent;

      private static Dictionary<string, short[]> _availableRecognizers = null;

      private static List<HandwritingRecognizer> _instances;
      
      public static List<string> AvailableRecognizerLanguages
      {
         get 
         {
            if (_availableRecognizers == null)
            {
               //build dictionary
               _availableRecognizers = new Dictionary<string, short[]>();

               if (_recognizers != null)
               {
                  foreach (var rec in _recognizers)
                  {
                     if (rec.Languages == null || rec.Languages.Length == 0)
                        continue;
                     if (!_availableRecognizers.ContainsKey(rec.Name))
                        _availableRecognizers.Add(rec.Name, rec.Languages);
                     foreach (short lcid in rec.Languages)
                     {
                        Debug.WriteLine(string.Format("{0}: {1}", lcid, rec.Name));
                     }
                  }
               }
            }

            return _availableRecognizers.Keys.OrderByDescending(a => a).ToList();
         }
      }

      private string GetRecognizerNameByLcid(short lcid)
      {
         //force to populate the dictionary
         List<string> temp = AvailableRecognizerLanguages;
         foreach (var pair in _availableRecognizers)
         {
            if (pair.Value.Contains(lcid))
               return pair.Key;
         }

         return null;
      }

      // Define a class to hold custom event info
      public class InkEventArgs : EventArgs
      {
         public InkEventArgs(string s)
         {
            _message = s;
         }
         private string _message;

         public string Message
         {
            get { return _message; }
            set { _message = value; }
         }
      }

      #region lcid, obsoleted
      //public int Lcid
      //{
      //   get { return _lcid; }
      //   set
      //   {
      //      _lcid = value;
      //      _recoContext = null;
      //      try
      //      {
      //         _recoContext = _recognizers.GetDefaultRecognizer(Lcid).CreateRecognizerContext();
      //      }
      //      catch 
      //      {
      //         foreach (var rec in _recognizers)
      //         {
      //            if (rec.Languages[0] == value)
      //            {
      //               try
      //               {
      //                  _recoContext = rec.CreateRecognizerContext();
      //               }
      //               catch { }
      //               break;
      //            }
      //         }
      //      }
      //      if (_recoContext == null)
      //      {
      //         MessageBox.Show(Properties.Resources.N_LanguageNotSupported4Recognization, 
      //            Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //         _lcid = 1033;
      //         _recoContext = _recognizers.GetDefaultRecognizer(1033).CreateRecognizerContext();
      //      }

      //      _recoContext.RecognitionFlags = RecognitionModes.None;
      //      Rectangle wBox = new Rectangle(0, 0, 3969, 3969);
      //      Rectangle dBox = new Rectangle(0, 0, 3969, 3969);
      //      if (Lcid != 1033)
      //      {
      //         try
      //         {
      //            _recoContext.Guide = new RecognizerGuide(1, 1, 0, dBox, wBox);
      //         }
      //         catch { }
      //      }
      //      _recoContext.RecognitionWithAlternates += new RecognizerContextRecognitionWithAlternatesEventHandler(_recoContext_Recognition);
      //      switch (_lcid)
      //      {
      //         case 1033:
      //            _recoContext.Factoid = Factoid.Default;
      //            break;
      //         case 17:
      //         case 1041:
      //            _recoContext.Factoid = Factoid.JapaneseCommon;
      //            break;
      //         case 18:
      //         case 1042:
      //            _recoContext.Factoid = Factoid.KoreanCommon;
      //            break;
      //         case 2052:
      //            _recoContext.Factoid = Factoid.ChineseSimpleCommon;
      //            break;
      //         case 1028:
      //            _recoContext.Factoid = Factoid.ChineseTraditionalCommon;
      //            break;
      //      }
      //   }
      //}private int _lcid = 1033;
      #endregion

      public string WritingLanguage
      {
         get { return _writingLanguage; }
         set
         {
            try
            {
               if (_writingLanguage == value)
                  return;

               _writingLanguage = value;
               _recoContext = null;
               try
               {
                  foreach (var rec in _recognizers)
                  {
                     if (rec.Name == value)
                     {
                        try
                        {
                           _recoContext = rec.CreateRecognizerContext();
                        }
                        catch { }
                        break;
                     }
                  }
               }
               catch
               {

               }
               if (_recoContext == null)
               {
                  //MessageBox.Show(Properties.Resources.N_LanguageNotSupported4Recognization,
                  //   Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

                  _recoContext = _recognizers.GetDefaultRecognizer(1033).CreateRecognizerContext();
               }

               try
               {
                  _recoContext.RecognitionFlags = RecognitionModes.None;
               }
               catch { }
               Rectangle wBox = new Rectangle(0, 0, 3969, 3969);
               Rectangle dBox = new Rectangle(0, 0, 3969, 3969);

               try
               {
                  _recoContext.Guide = new RecognizerGuide(1, 1, 0, dBox, wBox);
               }
               catch { }

               _recoContext.RecognitionWithAlternates += new RecognizerContextRecognitionWithAlternatesEventHandler(_recoContext_Recognition);
               //switch (_lcid)
               //{
               //   case 1033:
               //      _recoContext.Factoid = Factoid.Default;
               //      break;
               //   case 17:
               //   case 1041:
               //      _recoContext.Factoid = Factoid.JapaneseCommon;
               //      break;
               //   case 18:
               //   case 1042:
               //      _recoContext.Factoid = Factoid.KoreanCommon;
               //      break;
               //   case 2052:
               //      _recoContext.Factoid = Factoid.ChineseSimpleCommon;
               //      break;
               //   case 1028:
               //      _recoContext.Factoid = Factoid.ChineseTraditionalCommon;
               //      break;
               //}
            }
            catch { }
         }        
      }private string _writingLanguage = null;

      static HandwritingRecognizer()
      {
         _instances = new List<HandwritingRecognizer>();
      }

      static public void Initialize()
      {
         try
         {
            _recognizers = new Recognizers();

            //force to build cache
            var list = AvailableRecognizerLanguages;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      static public void UpdateInstances()
      {
         Execute.OnUIThread(() =>
         {
            try
            {
               foreach (var instance in _instances)
               {
                  instance.UpdateLanguages();
                  instance.IsEnabled = true;
               }

               _instanceUpdated = true;
            }
            catch (Exception ex)
            {
               //未能加载文件或程序集“Microsoft.Ink, Version=1.7.2600.2180, Culture=neutral, PublicKeyToken=31bf3856ad364e35”或它的某一个依赖项。找到的程序集清单定义与程序集引用不匹配。 (异常来自 HRESULT:0x80131040)
               if (ex.Message.Contains("PublicKeyToken=31bf3856ad364e35"))
               {
                  MessageBox.Show(Properties.Resources.N_FailedToLoadMicrosoftInkWarning, 
                     Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error); 
               }
               else
               {
                  ExceptionHandler.HandleException(ex);
               }
            }
         });
      }

      public HandwritingRecognizer()
      {
         InitializeComponent();

         try
         {
            inkCanvas.Strokes.StrokesChanged += new StrokeCollectionChangedEventHandler(Strokes_StrokesChanged);
            inkCanvas.PreviewMouseDown += new MouseButtonEventHandler(inkCanvas_PreviewMouseDown);

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(0.5);
            _timer.IsEnabled = true;
            _timer.Stop();
            _timer.Tick += new EventHandler(_timer_Tick);

            foreach (Button button in this.resultGrid.Children)
            {
               button.Click += new RoutedEventHandler(button_Click);
            }

            cboLanguage.SelectionChanged += new SelectionChangedEventHandler(cboLanguage_SelectionChanged);

            this.IsEnabled = false;
            _instances.Add(this);

            if (_instanceUpdated)
            {
               this.UpdateLanguages();
               this.IsEnabled = true;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      public void UpdateLanguages()
      {
         if (AvailableRecognizerLanguages.Count == 0)
         {
            recogGrid.Visibility = System.Windows.Visibility.Collapsed;
            resultGrid.Visibility = System.Windows.Visibility.Collapsed;
            languageSelectionPanel.Visibility = System.Windows.Visibility.Collapsed;
            warningPanel.Visibility = System.Windows.Visibility.Visible;
            return;
         }

         cboLanguage.ItemsSource = AvailableRecognizerLanguages;
         if (string.IsNullOrEmpty(StaticAccessor.Configuration.HandwritingRecognizerLanguage))
         {
            switch (StaticAccessor.Configuration.CultureInfo.ToUpperInvariant())
            {
               case "EN":
                  string name = GetRecognizerNameByLcid(1033);
                  if (!string.IsNullOrEmpty(name))
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = name;
                  else if (_availableRecognizers.Count > 0)
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = _availableRecognizers.Keys.First();
                  break;
               case "ZH-HANS":
                  name = GetRecognizerNameByLcid(2052);
                  if (string.IsNullOrEmpty(name))
                     name = GetRecognizerNameByLcid(1033);

                  if (!string.IsNullOrEmpty(name))
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = name;
                  else if (_availableRecognizers.Count > 0)
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = _availableRecognizers.Keys.First();
                  break;
               case "ZH-HANT":
                  name = GetRecognizerNameByLcid(1028);
                  if (string.IsNullOrEmpty(name))
                     name = GetRecognizerNameByLcid(2052);
                  if (string.IsNullOrEmpty(name))
                     name = GetRecognizerNameByLcid(1033);

                  if (!string.IsNullOrEmpty(name))
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = name;
                  else if (_availableRecognizers.Count > 0)
                     StaticAccessor.Configuration.HandwritingRecognizerLanguage = _availableRecognizers.Keys.First();

                  break;
            }
            StaticAccessor.Configuration.Save();
         }
         cboLanguage.SelectedItem = StaticAccessor.Configuration.HandwritingRecognizerLanguage;

         WritingLanguage = StaticAccessor.Configuration.HandwritingRecognizerLanguage;
      }

      void cboLanguage_SelectionChanged(object sender, SelectionChangedEventArgs e)
      {
         if (cboLanguage.SelectedItem == null)
            return;

         StaticAccessor.Configuration.HandwritingRecognizerLanguage = cboLanguage.SelectedItem.ToString();
         StaticAccessor.Configuration.Save();

         WritingLanguage = StaticAccessor.Configuration.HandwritingRecognizerLanguage;
      }

      void button_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            if ((sender as Button).Content != null)
               OnRaiseInkEvent(new InkEventArgs((sender as Button).Content.ToString()));
         }
         catch { }
         inkCanvas.Strokes.Clear();
         if (_recoContext != null)
            _recoContext.Strokes = null;
         e.Handled = true;
      }

      protected virtual void OnRaiseInkEvent(InkEventArgs e)
      {
         // Make a temporary copy of the event to avoid possibility of
         // a race condition if the last subscriber unsubscribes
         // immediately after the null check and before the event is raised.
         EventHandler<InkEventArgs> handler = RaiseInkEvent;

         // Event will be null if there are no subscribers
         if (handler != null)
         {
            //在这里过滤数据
            // Format the string to send inside the CustomEventArgs parameter
            //e.Message += String.Format(" at {0}", DateTime.Now.ToString());

            // Use the () operator to raise the event.
            handler(this, e);
         }
      }

      protected virtual void OnRaiseClearEvent(EventArgs e)
      {
         // Make a temporary copy of the event to avoid possibility of
         // a race condition if the last subscriber unsubscribes
         // immediately after the null check and before the event is raised.
         EventHandler handler = RaiseClearEvent;

         // Event will be null if there are no subscribers
         if (handler != null)
         {
            //在这里过滤数据
            // Format the string to send inside the CustomEventArgs parameter
            //e.Message += String.Format(" at {0}", DateTime.Now.ToString());

            // Use the () operator to raise the event.
            handler(this, e);
         }
      }

      protected virtual void OnRaiseDeleteEvent(EventArgs e)
      {
         // Make a temporary copy of the event to avoid possibility of
         // a race condition if the last subscriber unsubscribes
         // immediately after the null check and before the event is raised.
         EventHandler handler = RaiseDeleteEvent;

         // Event will be null if there are no subscribers
         if (handler != null)
         {
            //在这里过滤数据
            // Format the string to send inside the CustomEventArgs parameter
            //e.Message += String.Format(" at {0}", DateTime.Now.ToString());

            // Use the () operator to raise the event.
            handler(this, e);
         }
      }

      protected virtual void OnRaiseHideEvent(EventArgs e)
      {
         // Make a temporary copy of the event to avoid possibility of
         // a race condition if the last subscriber unsubscribes
         // immediately after the null check and before the event is raised.
         EventHandler handler = RaiseHideEvent;

         // Event will be null if there are no subscribers
         if (handler != null)
         {
            //在这里过滤数据
            // Format the string to send inside the CustomEventArgs parameter
            //e.Message += String.Format(" at {0}", DateTime.Now.ToString());

            // Use the () operator to raise the event.
            handler(this, e);
         }
      }

      void _recoContext_Recognition(object sender, RecognizerContextRecognitionWithAlternatesEventArgs e)
      {
         this.Dispatcher.BeginInvoke(DispatcherPriority.Normal, new DispatcherOperationCallback(UI_recoContext_Recognition), (object)e);
      }

      object UI_recoContext_Recognition(object e)
      {
         string _ResultsStr = string.Empty;
         RecognizerContextRecognitionWithAlternatesEventArgs _e = (RecognizerContextRecognitionWithAlternatesEventArgs)e;
         if (RecognitionStatus.NoError == _e.RecognitionStatus)
         {
            // get the rest of the alternates
            RecognitionAlternates allAlternates = _e.Result.GetAlternatesFromSelection(0, -1, 6);

            foreach (Button button in this.resultGrid.Children)
            {
               button.Content = "";
            }

            // show each of the other alternates
            int counter = 0;
            foreach (RecognitionAlternate oneAlternate in allAlternates)
            {
               if (counter >= this.resultGrid.Children.Count)
                  break;
               try
               {
                  string _str = oneAlternate.ToString();
                  if (string.IsNullOrEmpty(_str))
                     continue;
                  (this.resultGrid.Children[counter] as Button).Content = _str;

                  (this.resultGrid.Children[counter] as Button).FontSize = 30;
                  (this.resultGrid.Children[counter] as Button).FontSize = 32;

                  ValueSource s = DependencyPropertyHelper.GetValueSource((this.resultGrid.Children[counter] as Button), TextBlock.FontSizeProperty);

                  counter++;

                  char _ch = _str[0];
                  if ((int)_ch >= 0x4E00 && (int)_ch <= 0x9FA5)
                  {
                     _ResultsStr += oneAlternate.ToString();
                  }
               }
               catch (Exception ex)
               {
                  LocalLog.WriteMessage(ex);
               }
            }
            
            //for (int i = 0; i < _ResultsStr.Length; i++)
            //{
            //   (this.resultGrid.Children[i] as Button).Content = _ResultsStr.Substring(i, 1);
            //   (this.resultGrid.Children[i] as Button).Tag = _ResultsStr.Substring(i, 1);
            //}
         }

         return null;
      }

      void inkCanvas_PreviewMouseDown(object sender, MouseButtonEventArgs e)
      {
         _timer.Stop();
      }

      protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
      {
         base.OnMouseDoubleClick(e);
      }

      void _timer_Tick(object sender, EventArgs e)
      {
         _timer.Stop();
         if (inkCanvas.Strokes.Count == 0 || _recoContext == null)
            return;

         try
         {
            using (MemoryStream ms = new MemoryStream())
            {
               inkCanvas.Strokes.Save(ms);
               _currentInk = new Ink();
               _currentInk.Load(ms.ToArray());

               _recoContext.StopBackgroundRecognition();
               _recoContext.Strokes = _currentInk.Strokes;
               _recoContext.BackgroundRecognizeWithAlternates();
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
         }
      }

      void Strokes_StrokesChanged(object sender, StrokeCollectionChangedEventArgs e)
      {
         _timer.Stop();
         if (inkCanvas.Strokes.Count > 0)
         {
            _timer.Start();
         }
      }
 
      private void btnMoreLanguage_Click(object sender, RoutedEventArgs e)
      {
         HowToEnableRecognizerWindow window = new HowToEnableRecognizerWindow();
         window.Owner = StaticAccessor.KTVRoom;
         window.ShowDialog();
      }

      private void btnClear_Click(object sender, RoutedEventArgs e)
      {
         OnRaiseClearEvent(new EventArgs());
      }

      private void btnDelete_Click(object sender, RoutedEventArgs e)
      {
         OnRaiseDeleteEvent(new EventArgs());
      }

      private void btnSpace_Click(object sender, RoutedEventArgs e)
      {
         OnRaiseInkEvent(new InkEventArgs(" "));
      }

      private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
      {
         OkeOke.Net.Utilities.AppStartHelper.OpenWebpage(e.Uri.AbsoluteUri);
         e.Handled = true;
      }

      private void btnErase_Click(object sender, RoutedEventArgs e)
      {
         inkCanvas.Strokes.Clear();
         if (_recoContext != null)
            _recoContext.Strokes = null;

         foreach (Button button in this.resultGrid.Children)
         {
            button.Content = "";
         }
      }

      private void btnFinished_Click(object sender, RoutedEventArgs e)
      {
         OnRaiseHideEvent(new EventArgs());
      }
   }
}