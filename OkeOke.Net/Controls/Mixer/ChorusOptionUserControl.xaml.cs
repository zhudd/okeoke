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
using System.Collections.ObjectModel;
using OkeOke.Common;
using OkeOke.Net.Converters;

namespace OkeOke.Net
{
   /// <summary>
   /// Interaction logic for ChorusOptionUserControl.xaml
   /// </summary>
   public partial class ChorusOptionUserControl : UserControl
   {
      public ChorusOptionUserControl()
      {
         InitializeComponent();

         ObservableCollection<string> modulations = new ObservableCollection<string>();
         modulations.Add(Properties.Resources.N_Sinusoidal);
         modulations.Add(Properties.Resources.N_Triangular);

         Binding binding = new Binding();
         binding.Source = modulations;
         cboModulation.SetBinding(ComboBox.ItemsSourceProperty, binding);

         this.DataContextChanged += new DependencyPropertyChangedEventHandler(ChorusOptionUserControl_DataContextChanged);

      }

      void ChorusOptionUserControl_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
      {
         Binding binding = new Binding();
         binding.Source = this.DataContext as ChorusOption;
         binding.Path = new PropertyPath("Modulation");
         binding.Converter = ConvertersHolder.ModulationConverter;
         binding.Mode = BindingMode.TwoWay;
         cboModulation.SetBinding(ComboBox.SelectedItemProperty, binding);
      }
   }
}
