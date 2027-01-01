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

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for UserConfigurationPanel.xaml
    /// </summary>
    public partial class UserConfigurationPanel : UserControl
    {
        public ObservableCollection<Oker> ActiveOkers { get; private set; }

        public UserConfigurationPanel()
        {
            ActiveOkers = new ObservableCollection<Oker>();
            
            InitializeComponent();

            var activeOkers = from oker in StaticAccessor.OkeDBAccessor.Database.Oker
                              where oker.Active
                              select oker;

            foreach (Oker o in activeOkers)
                ActiveOkers.Add(o);

            Binding binding;

            binding = new Binding();
            binding.Source = ActiveOkers;
            binding.Mode = BindingMode.OneWay;
            cboUser.SetBinding(ComboBox.ItemsSourceProperty, binding);
            cboUser.DisplayMemberPath = "Name";

            binding = new Binding();
            binding.Source = StaticAccessor.OkeDBAccessor;
            binding.Path = new PropertyPath("CurrentOker");
            binding.Mode = BindingMode.TwoWay;
            binding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged; 
            cboUser.SetBinding(ComboBox.SelectedItemProperty, binding);
        }

        private void OnEditUser(object sender, ExecutedRoutedEventArgs e)
        {
           if (StaticAccessor.OkeDBAccessor.CurrentOker != null)
           {
              if (!StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
              {
                 EditOkerWindow editOkerWindow = new EditOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker);
                 editOkerWindow.Title = Properties.Resources.N_EditUserInfo;
                 editOkerWindow.ShowDialog();

                 //condition can be changed in previous step
                 if (StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline)
                 {
                    AddOkerWindow addOkerWindow = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, false);
                    bool result = addOkerWindow.ShowDialog() ?? false;
                    if (!result)
                    {
                       StaticAccessor.OkeDBAccessor.CurrentOker.IsOnline = false;
                    }
                    StaticAccessor.SubmitMyDBChanges();
                 }
              }
              else
              {
                 AddOkerWindow addOkerWindow = new AddOkerWindow(StaticAccessor.OkeDBAccessor.CurrentOker, true);
                 addOkerWindow.ShowDialog();
              }
           }
        }

        private void OnAddUser(object sender, ExecutedRoutedEventArgs e)
        {
            Oker oker = new Oker()
            {
                ID = Guid.NewGuid(),
                Active = true,
                Disabled = false,
                DateCreated = DateTime.Now,
                Deleted = false,
                IsOnline = false,
                Name = Properties.Resources.N_NewUser,
            };


            AddOkerWindow addOkerWindow = new AddOkerWindow(oker);
            bool? result = addOkerWindow.ShowDialog();
            if (result != null && result.Value == true)
            {
               StaticAccessor.OkeDBAccessor.CurrentOker = StaticAccessor.OkeDBAccessor.AddOker(oker);
               ActiveOkers.Add(StaticAccessor.OkeDBAccessor.CurrentOker);
            }
        }

        public void CreateFirstUser()
        {
           this.OnAddUser(this, null);
           if (StaticAccessor.OkeDBAccessor.CurrentOker.ID != Guid.Empty)
           {
              StaticAccessor.Configuration.DefaultOkerID = StaticAccessor.OkeDBAccessor.CurrentOker.ID;
              StaticAccessor.Configuration.Save();
           }
        }
    }
}
