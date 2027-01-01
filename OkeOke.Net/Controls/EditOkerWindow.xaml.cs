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
using OkeOke.Common.Data;
using System.Data.Linq.SqlClient;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for EditOkerWindow.xaml
   /// </summary>
   public partial class EditOkerWindow : Window
   {
      private Oker _oker;

      private Oker _originalOker;

      private bool _saved = false;

      public EditOkerWindow(Oker oker)
      {
         InitializeComponent();

         _oker = oker;
         userDetails.Oker = _oker;
         _originalOker = OkeDBHelper.CloneEntity(oker) as Oker;
         this.Closing += new System.ComponentModel.CancelEventHandler(EditOkerWindow_Closing);
      }

      void EditOkerWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (!_saved)
         {
            //Oker okerInDB = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => o.ID == _oker.ID);
            _oker.Name = _originalOker.Name;
            _oker.Email = _originalOker.Email;
            _oker.Token = _originalOker.Token;
         }
      }

      private void btnSave_Click(object sender, RoutedEventArgs e)
      {
         try
         {
            StaticAccessor.SubmitMyDBChanges();
            _saved = true;
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }
         this.Close();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         this.Close();
      }
   }
}
