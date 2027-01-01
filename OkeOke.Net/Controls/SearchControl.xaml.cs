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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for SearchControl.xaml
    /// </summary>
    public partial class SearchControl : UserControl
    {
       private System.Timers.Timer _startSearchTimer;

        public event EventHandler FiltersChanged;

        public string SearchString
        {
           get { return txtFilter.Text; }
           set
           {
              txtFilter.Text = value;
              txtFilter_TextChanged(this, null);
           }
        }

        public List<string> Filters {get; private set;}

        private HandwritingRecognizer _recognizer;

        public SearchControl()
        {
            InitializeComponent();

            Filters = new List<string>();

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
               handwriting.Width = 48;
               handwriting.SetValue(MacLabel.LabelBackgroundProperty, new SolidColorBrush(Color.FromArgb(0x0f, 0xff, 0xff, 0xff)));
               //handwriting.SetValue(MacLabel.LabelBackgroundProperty, new SolidColorBrush(Color.FromArgb(0xFF, 0xB0, 0xC4, 0xDE)));
               //handwriting.BackgroundLayer.SetValue(Border.BackgroundProperty, new SolidColorBrush(Color.FromArgb(0xFF, 0xB0, 0xC4, 0xDE)));
               Image image = new Image();
               ImageSourceConverter imgs = new ImageSourceConverter();
               image.SetValue(Image.SourceProperty, imgs.ConvertFromString(
                     "pack://application:,,,/OkeOke.net;component/themes/images/pen2.png"));
               handwriting.SetValue(MacLabel.LabelContentProperty, image);
               _recognizer = new HandwritingRecognizer();
               _recognizer.Opacity = 0.95;
               handwriting.SetValue(MacLabel.PopupContentProperty, _recognizer);
               grid.Children.Add(handwriting);
               handwriting.SetValue(Grid.ColumnProperty, 1);

               _recognizer = handwriting.PopupContent as HandwritingRecognizer;

               _recognizer.RaiseInkEvent += new EventHandler<HandwritingRecognizer.InkEventArgs>(recognizer_RaiseInkEvent);
               _recognizer.RaiseClearEvent += new EventHandler(_recognizer_RaiseClearEvent);
               _recognizer.RaiseDeleteEvent += new EventHandler(_recognizer_RaiseDeleteEvent);
            }

            _startSearchTimer = new System.Timers.Timer(250);
            _startSearchTimer.Elapsed += new System.Timers.ElapsedEventHandler(_startSearchTimer_Elapsed);
        }

        void _startSearchTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
           _startSearchTimer.Stop();
           Execute.OnUIThreadAsync(new Action(() =>
           {
              BuildFilters();
           }));
        }

        void _recognizer_RaiseDeleteEvent(object sender, EventArgs e)
        {
           if (txtFilter.Text.Length > 0)
              txtFilter.Text = txtFilter.Text.Substring(0, txtFilter.Text.Length - 1);
        }

        void _recognizer_RaiseClearEvent(object sender, EventArgs e)
        {
           if (txtFilter.Text.Length > 0)
              txtFilter.Text = string.Empty;
        }

        private void txtFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
           _startSearchTimer.Stop();
           _startSearchTimer.Start();
        }

        private void BuildFilters()
        {
            if (txtFilter.Tag != null && txtFilter.Tag.ToString() == VirtualKeyboard.VKeyboardAction)
                return;

            List<string> filters = new List<string>();
            if (txtFilter.Text.Trim() != string.Empty)
            {
                filters = txtFilter.Text.ToUpperInvariant().Trim().Split(new char[] { ',', ' ' }).ToList();
                filters = (from s in filters
                           where !string.IsNullOrEmpty(s)
                           select s).Distinct().ToList();
            }

            if (filters.Count == 0)
               filters.Add("*");

            //compare filters
            bool filtersChanged = false;
            if (Filters != null && Filters.Count == filters.Count)
            {
                foreach (string filter in filters)
                {
                    if (!Filters.Contains(filter))
                    {
                        filtersChanged = true;
                        break;
                    }
                }
            }
            else
            {
                filtersChanged = true;
            }

            Filters = filters;

            if (filtersChanged && FiltersChanged != null)
            {
                FiltersChanged(this, null);
            }
        }

        public void TriggerFiltersChangedEvent()
        {
           if (FiltersChanged != null)
           {
              FiltersChanged(this, null);
           }
        }

        void recognizer_RaiseInkEvent(object sender, HandwritingRecognizer.InkEventArgs e)
        {
           txtFilter.Text += e.Message;
        }
    }
}
