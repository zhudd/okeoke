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
   /// Interaction logic for UserTypeSelector.xaml
   /// </summary>
   public partial class UserTypeSelector : UserControl
   {
      public CreateAccountType SelectedType
      {
         get
         {
            if (rbtnExistingOnline.IsChecked ?? false)
               return CreateAccountType.ExistingOnline;
            else if (rbtnNewLocal.IsChecked ?? false)
               return CreateAccountType.NewLocal;
            else if (rbtnLoginFaceBookAcc.IsChecked ?? false)
               return CreateAccountType.FacebookAcc;
            else
               return CreateAccountType.NewOnline;
         }
      }

      public UserTypeSelector()
      {
         InitializeComponent();

         rbtnLoginFaceBookAcc.IsChecked = true;
      }
   }

   public enum CreateAccountType { NewLocal, NewOnline, ExistingOnline, FacebookAcc }
}
