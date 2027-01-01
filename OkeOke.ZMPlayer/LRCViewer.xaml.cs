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
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Diagnostics;

namespace OkeOke.ZMPlayer
{
   /// <summary>
   /// Interaction logic for LRCViewer.xaml
   /// </summary>
   public partial class LRCViewer : UserControl
   {
      public WinFormMPlayer Player;

      DispatcherTimer _lineTimer = new DispatcherTimer();
      DispatcherTimer _wordTimer = new DispatcherTimer();

      DateTime _startTime;
      TimeSpan _currentLineTime;
      int _currentLineIndex;
      TimeSpan _currentWordTime;
      int _currentWordIndex;

      LRCLine _previousLine;
      LRCWord _previousWord;
      LRCLine _currentLine;
      LRCWord _currentWord;

      LRCFile _lrcFile;

      Dictionary<TimeSpan, LRCWord> _lrcWordRuns = new Dictionary<TimeSpan, LRCWord>();

      ColorAnimation _highlightAnim;
      ColorAnimation _dehighlightAnim;

      BlurEffect _glowEffect;

      bool _isMouseInScroll = false;

      private System.Drawing.Point _distanceFormMouse;

      double _startOffset;
      double _endOffset;
      double _currentOffset;
      double _deltaOffset = 0;
      DispatcherTimer _scrollTimer;

      public LRCViewer()
      {
         InitializeComponent();

         this.Loaded += new RoutedEventHandler(LRCViewer_Loaded);
         _lineTimer.Tick += new EventHandler(_lineTimer_Tick);
         _wordTimer.Tick += new EventHandler(_wordTimer_Tick);

         holder.ScrollOwner = scrollViewer;

         MouseMove += new MouseEventHandler(LRCViewer_MouseMove);
         PreviewMouseLeftButtonDown += new MouseButtonEventHandler(LRCViewer_PreviewMouseLeftButtonDown);
         PreviewMouseLeftButtonUp += new MouseButtonEventHandler(LRCViewer_PreviewMouseLeftButtonUp);

         _highlightAnim = new ColorAnimation(Colors.LawnGreen, new Duration(TimeSpan.FromMilliseconds(500)));
         _dehighlightAnim = new ColorAnimation(SettingAccessor.Setting.LRCMediaFontColor.Value, new Duration(TimeSpan.FromMilliseconds(500)));

         _glowEffect = new BlurEffect();
         _glowEffect.Radius = 3;

         SetLRCBackground();
      }

      public void SetLRCBackground()
      {         
         try
         {
            if (System.IO.File.Exists(SettingAccessor.Setting.LRCBackgroundImage))
            {
               imgBackground.Source = new BitmapImage(new Uri(System.IO.Path.GetFullPath(SettingAccessor.Setting.LRCBackgroundImage)));
               imgBackground.Opacity = SettingAccessor.Setting.LRCBackgroundOpacity;
               imgBackground.Visibility = System.Windows.Visibility.Visible;
            }
            else
               imgBackground.Visibility = System.Windows.Visibility.Collapsed;
         }
         catch
         {
            imgBackground.Visibility = System.Windows.Visibility.Collapsed;
         }
      }

      public void ChangeFontColor()
      {
         //force to refresh
         SettingAccessor.Setting.LRCMediaFontColor = null;
         _dehighlightAnim = new ColorAnimation(SettingAccessor.Setting.LRCMediaFontColor.Value, new Duration(TimeSpan.FromMilliseconds(500)));
      }

      void _scrollTimer_Tick(object sender, EventArgs e)
      {
         _currentOffset += _deltaOffset;
         holder.ScrollOwner.ScrollToVerticalOffset(_currentOffset);
         if (_deltaOffset > 0 ? _currentOffset >= _endOffset : _currentOffset <= _endOffset)
         {
            _scrollTimer.Stop();
         }
      }
      
      void LRCViewer_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
      {
         _isMouseInScroll = false;
      }

      void LRCViewer_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
      {
         _distanceFormMouse = new System.Drawing.Point(System.Windows.Forms.Form.MousePosition.X - this.Player.Location.X,
               System.Windows.Forms.Form.MousePosition.Y - this.Player.Location.Y);
      }
      
      void LRCViewer_MouseMove(object sender, MouseEventArgs e)
      {
         if (e.LeftButton == MouseButtonState.Pressed)
         {
            if (_isMouseInScroll)
               return;

            Point p = e.GetPosition(holder);
            if (p.X > holder.ActualWidth)
            {
               _isMouseInScroll = true;
               return;
            }

            Player.Location = new System.Drawing.Point(System.Windows.Forms.Form.MousePosition.X - _distanceFormMouse.X, 
               System.Windows.Forms.Form.MousePosition.Y - _distanceFormMouse.Y);
         }
      }

      void _wordTimer_Tick(object sender, EventArgs e)
      {
         try
         {
            _wordTimer.Stop();

            if (_previousWord != null)
               DehighlightTextBlock(_previousWord.TextBlock);

            if (_currentWord != null)
               HighlightTextBlock(_currentWord.TextBlock);

            _currentWordIndex++;
            if (_currentWordIndex < _lrcWordRuns.Count)
            {
               _currentWordTime = _lrcWordRuns.Keys.ToList()[_currentWordIndex];
               TimeSpan interval = _currentWordTime - (DateTime.Now - _startTime);
               while (interval <= TimeSpan.Zero && _currentWordIndex < _lrcWordRuns.Count - 1)
               {
                  _currentWordIndex++;
                  _currentWordTime = _lrcWordRuns.Keys.ToList()[_currentWordIndex];
                  interval = _currentWordTime - (DateTime.Now - _startTime);
               }
               if (interval > TimeSpan.Zero)
               {
                  _previousWord = _currentWord;
                  _currentWord = _lrcWordRuns[_currentWordTime];
                  _wordTimer.Interval = interval;
                  _wordTimer.Start();
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message + ex.StackTrace);
         }
      }

      void _lineTimer_Tick(object sender, EventArgs e)
      {
         try
         {
            if (_previousLine != null && _previousLine.Words.Count == 0)
               DehighlightTextBlock(_previousLine.TextBlock);

            if (_lrcWordRuns.Count > 0)
            {
               foreach (LRCWord word in _lrcWordRuns.Values)
               {
                  DehighlightTextBlock(word.TextBlock);
               }
               _lrcWordRuns.Clear();
               _currentWord = null;
               _previousWord = null;
            }

            if (_currentLine != null)
               HightlightLine(_currentLine);

            _lineTimer.Stop();

            _currentLineIndex++;
            if (_currentLineIndex < _lrcFile.Data.Count)
            {
               _currentLineTime = _lrcFile.Data.Keys[_currentLineIndex];
               TimeSpan interval = _currentLineTime - (DateTime.Now - _startTime);

               while (interval <= TimeSpan.Zero && _currentLineIndex < _lrcFile.Data.Count - 1)
               {
                  _currentLineIndex++;
                  _currentLineTime = _lrcFile.Data.Keys[_currentLineIndex];
                  interval = _currentLineTime - (DateTime.Now - _startTime);
               }

               if (interval > TimeSpan.Zero)
               {
                  _previousLine = _currentLine;
                  _currentLine = _lrcFile.Data[_currentLineTime];
                  _lineTimer.Interval = interval;
                  _lineTimer.Start();
               }
            }
         }
         catch (Exception ex)
         {
            MessageBox.Show(ex.Message + ex.StackTrace);
         }
      }

      void LRCViewer_Loaded(object sender, RoutedEventArgs e)
      {
#if DEBUG
         //ShowLRC("sample.lrc");
#endif
         
         _scrollTimer = new DispatcherTimer(DispatcherPriority.Normal, this.Dispatcher);
         _scrollTimer.Interval = TimeSpan.FromMilliseconds(100);
         _scrollTimer.Tick += new EventHandler(_scrollTimer_Tick);
      }
      
      void HightlightLine(LRCLine lrcLine, bool ignoreWords = false)
      {
         if (lrcLine.Words.Count > 0 && !ignoreWords)
         {
            foreach (LRCWord word in lrcLine.Words.Values)
            {
               _lrcWordRuns.Add(word.StartTime, word);
            }

            //start word timer
            _currentWordIndex = -1;
            TimeSpan interval = _currentWordTime - (DateTime.Now - _startTime);
            while (interval <= TimeSpan.Zero && _currentWordIndex < lrcLine.Words.Count - 1)
            {
               _currentWordIndex++;
               _currentWordTime = lrcLine.Words.Keys[_currentWordIndex];
               interval = _currentWordTime - (DateTime.Now - _startTime);

               if (interval <= TimeSpan.Zero)
               {
                  if (_previousWord != null)
                  {
                     DehighlightTextBlock(_previousWord.TextBlock);
                     _previousWord = null;
                  }
                  _previousWord = lrcLine.Words[_currentWordTime];
                  HighlightTextBlock(_previousWord.TextBlock, true);
               }
            }
            if (interval > TimeSpan.Zero && _currentWordIndex >= 0)
            {
               try
               {
                  _currentWord = lrcLine.Words[_currentWordTime];
               }
               catch { }
               _wordTimer.Interval = interval;
               _wordTimer.Start();
            }
         }
         else
         {
            _currentLine = lrcLine;
            HighlightTextBlock(lrcLine.TextBlock, true);
         }
      }

      void HighlightTextBlock(TextBlock txt, bool doScroll = false)
      {
         try
         {
            _scrollTimer.Stop();

            txt.Foreground.BeginAnimation(SolidColorBrush.ColorProperty, _highlightAnim);
            txt.FontWeight = FontWeights.Bold;

            txt.FontSize = SettingAccessor.Setting.LRCFontSize + 4;

            txt.Effect = _glowEffect as Effect;

            if (doScroll)
            {
               //double newOffset = scrollViewer.VerticalOffset + (rectangle.Bottom - scrollViewer.ViewportHeight);

               //ensure visibility
               UIElement control = txt;
               GeneralTransform transform = control.TransformToVisual(scrollViewer);
               Rect rectangle = transform.TransformBounds(new Rect(new Point(txt.Margin.Left, txt.Margin.Top), txt.RenderSize));

               double controlOffset = scrollViewer.VerticalOffset + rectangle.Bottom;// -scrollViewer.ViewportHeight;
               if (controlOffset < 0)
                  controlOffset = 0;

               Debug.WriteLine(string.Format("rectangle.Bottom: {0}, \tscrollViewer.ViewportHeight: {1}, \toffset: {2}",
                  rectangle.Bottom, scrollViewer.ViewportHeight, controlOffset.ToString()));

               //for (int i = 0; i < holder.Children.IndexOf(control); i++)
               //{
               //   FrameworkElement element = holder.Children[i] as FrameworkElement;
               //   controlOffset += element.ActualHeight + 8;//margin is 4
               //}

               double minOffset = controlOffset - holder.ScrollOwner.ActualHeight * 2 / 3 - (txt.ActualHeight + 4);
               if (minOffset < 0)
                  minOffset = 0;

               double maxOffset = minOffset + holder.ScrollOwner.ActualHeight / 3 - (txt.ActualHeight + 4);
               if (minOffset > maxOffset)
               {
                  double tempVal = minOffset;
                  minOffset = maxOffset;
                  maxOffset = tempVal;
               }

               if (holder.ScrollOwner.VerticalOffset < minOffset || holder.ScrollOwner.VerticalOffset > maxOffset)
               {
                  _startOffset = holder.ScrollOwner.VerticalOffset;
                  _endOffset = maxOffset;
                  _currentOffset = _startOffset;

                  Debug.WriteLine("maxOffset: "+ maxOffset.ToString());

                  //finish in 1.5 seconds
                  _deltaOffset = (_endOffset - _startOffset) / 15;
                  if (Math.Abs(_deltaOffset) < 2)
                     _deltaOffset = 2 * Math.Sign(_deltaOffset);
                  //holder.ScrollOwner.ScrollToVerticalOffset(_endOffset);     
                  _scrollTimer.Start();
               }
            }
         }
         catch
         {
            throw;
         }
      }

      void DehighlightTextBlock(TextBlock txt)
      {
         try
         {
            txt.Foreground.BeginAnimation(SolidColorBrush.ColorProperty, _dehighlightAnim);
            txt.FontWeight = FontWeights.Normal;
            txt.FontSize = SettingAccessor.Setting.LRCFontSize;
            txt.Effect = null;
         }
         catch
         {
            throw;
         }
      }

      public void ShowLRC(string file, bool isFileName = true)
      {
         _lrcFile = new LRCFile(file, isFileName);
         
         _showLRC();
      }

      public void ShowLRC(LRCFile lrc)
      {
         _lrcFile = lrc;

         _showLRC();
      }

      public void _showLRC()
      {
         holder.Children.Clear();
                  
         if(_lrcFile.Data.Count == 0)
            return;

         _startTime = DateTime.Now;
         _currentLineIndex = 0;
         _currentLineTime = _lrcFile.Data.Keys[0];
         _lineTimer.Interval = _currentLineTime;
         _currentLine = _lrcFile.Data[_currentLineTime];
         
         foreach (var line in _lrcFile.Data.Values)
         {
            if (line.Words.Count == 0)
            {
               TextBlock txt = new TextBlock();
               txt.FontFamily = new System.Windows.Media.FontFamily(SettingAccessor.Setting.LRCFontName);
               txt.TextWrapping = TextWrapping.Wrap;
               txt.Margin = new Thickness(0,4,0,4);
               txt.Text = line.Text;
               txt.Foreground = new SolidColorBrush(SettingAccessor.Setting.LRCMediaFontColor.Value);
               txt.FontSize = SettingAccessor.Setting.LRCFontSize;
               txt.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
               line.TextBlock = txt;
               holder.Children.Add(txt);
            }
            else
            {
               WrapPanel panel = new WrapPanel();
               panel.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
               foreach (var word in line.Words.Values)
               {
                  TextBlock txt = new TextBlock();
                  txt.FontFamily = new System.Windows.Media.FontFamily(SettingAccessor.Setting.LRCFontName);
                  txt.TextWrapping = TextWrapping.Wrap;
                  txt.Margin = new Thickness(0, 4, 0, 4);
                  txt.Text = word.Text;
                  txt.FontSize = SettingAccessor.Setting.LRCFontSize;
                  txt.Foreground = new SolidColorBrush(SettingAccessor.Setting.LRCMediaFontColor.Value);
                  word.TextBlock = txt;
                  panel.Children.Add(txt);
               }
               holder.Children.Add(panel);
            }
         }

         holder.ScrollOwner.ScrollToVerticalOffset(0);

         _lineTimer.Start();
      }

      public void HideLRC()
      {
         _lrcFile = null;
         _lineTimer.Stop();
         _wordTimer.Stop();

         _lrcWordRuns.Clear();
         _previousLine = null;
         _previousWord = null;
         _currentLine = null;
         _currentWord = null;
         _currentLineIndex = 0;
         
      }

      public void Seek(double position)
      {
         if (_lrcFile != null &&
             _lrcFile.Data != null)
         {
            _startTime = DateTime.Now.AddSeconds(-position);

            if (_previousLine != null && _previousLine.Words.Count == 0)
               DehighlightTextBlock(_previousLine.TextBlock);

            if (_lrcWordRuns.Count > 0)
            {
               foreach (LRCWord word in _lrcWordRuns.Values)
               {
                  DehighlightTextBlock(word.TextBlock);
               }
               _lrcWordRuns.Clear();
               _currentWord = null;
               _previousWord = null;
            }

            _currentLineIndex = 0;
            if (_lrcFile.Data.Count > 0)
               _currentLineTime = _lrcFile.Data.Keys[0];

            _lineTimer_Tick(this, null);
         }
      }

      public void Pause(bool isPaused, double position=0)
      {
         if (isPaused)
         {
            _lineTimer.Stop();
            _wordTimer.Stop();
         }
         else
         {
            Seek(position);
            //_startTime = DateTime.Now.AddSeconds(-position);
            //_lineTimer_Tick(this, null);
         }
      }
   }
}
