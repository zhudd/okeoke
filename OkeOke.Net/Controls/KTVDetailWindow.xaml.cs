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
using System.IO;
using System.Data.Linq;
using System.Data.Linq.Mapping;
using System.Reflection;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
    /// <summary>
    /// Interaction logic for KTVDetailWindow.xaml
    /// </summary>
    public partial class KTVDetailWindow : Window
    {
       bool _skipCheckin = false;

        public KTVDetailWindow()
        {
            InitializeComponent();

            this.ContentRendered += new EventHandler(KTVDetailWindow_ContentRendered);
            this.PreviewKeyUp += new KeyEventHandler(KTVDetailWindow_PreviewKeyUp);

            this.Owner = StaticAccessor.KTVRoom;

            if (!OkeOke.Net.Utilities.AdminAuthHelper.Authenticate())
               KTVDetailsControl.IsEnabled = false;
        }

        void KTVDetailWindow_PreviewKeyUp(object sender, KeyEventArgs e)
        {
           if (e.Key == Key.Enter ||
              e.Key == Key.Escape)
              e.Handled = true;

           if (e.Key == Key.Enter)
              this.Close();
           else if (e.Key == Key.Escape)
           {
              KTVDetailsControl.txtSinger.Focus();
              KTVDetailsControl.cboAidAcc.Focus();

              _skipCheckin = true;
              StaticAccessor.OkeDBAccessor.Database.Refresh(RefreshMode.OverwriteCurrentValues, KTVDetailsControl.KTV);
              this.Close();
           }
        }

        void KTVDetailWindow_ContentRendered(object sender, EventArgs e)
        {
           KTVDetailsControl.txtSongName.Focus();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
           if (_skipCheckin)
              return;

           KTVDetailsControl.txtSinger.Focus();
           KTVDetailsControl.cboAidAcc.Focus();
           if (KTVDetailsControl.DetailsChanged)
           {
              #region validate changes
              bool isChangeValid = true;

              int length;
              if (isChangeValid && KTVDetailsControl.KTV.SongName != null)
              {
                 length = System.Text.Encoding.UTF8.GetByteCount(KTVDetailsControl.KTV.SongName.ToCharArray());
                 if (length > 128)
                 {
                    MessageBox.Show(Properties.Resources.N_SongName + string.Format(Properties.Resources.P_CantBeLongerThan, 128),
                      Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                    isChangeValid = false;
                 }
              }
              if (isChangeValid && KTVDetailsControl.KTV.SongAcronym != null)
              {
                 length = System.Text.Encoding.UTF8.GetByteCount(KTVDetailsControl.KTV.SongAcronym.ToCharArray());
                 if (length > 128)
                 {
                    MessageBox.Show(Properties.Resources.N_Acronym + string.Format(Properties.Resources.P_CantBeLongerThan, 128),
                       Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                    isChangeValid = false;
                 }
              }
              if (isChangeValid && KTVDetailsControl.KTV.Path != null)
              {
                 length = System.Text.Encoding.UTF8.GetByteCount(KTVDetailsControl.KTV.Path.ToCharArray());
                 if (length > 500)
                 {
                    MessageBox.Show(Properties.Resources.N_Path + string.Format(Properties.Resources.P_CantBeLongerThan, 500),
                      Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

                    isChangeValid = false;
                 }
              }
              if (isChangeValid && KTVDetailsControl.KTV.Note != null)
              {
                 length = System.Text.Encoding.UTF8.GetByteCount(KTVDetailsControl.KTV.Note.ToCharArray());
                 if (length > 500)
                 {
                    MessageBox.Show(Properties.Resources.N_Note + string.Format(Properties.Resources.P_CantBeLongerThan, 500),
                      Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                    isChangeValid = false;
                 }
              }

              if (isChangeValid && KTVDetailsControl.KTV.Codec != null)
              {
                 length = System.Text.Encoding.UTF8.GetByteCount(KTVDetailsControl.KTV.Codec.ToCharArray());
                 if (length > 10)
                 {
                    MessageBox.Show(Properties.Resources.N_Codec + string.Format(Properties.Resources.P_CantBeLongerThan, 10),
                      Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                    isChangeValid = false;
                 }
              }

              if (!isChangeValid)
              {
                 e.Cancel = true;
                 return;
              }
              #endregion

              //MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SaveChangeQuestion,
              //   Properties.Resources.N_ItemModified,
              //   MessageBoxButton.YesNoCancel,
              //   MessageBoxImage.Question);

              //if (result == MessageBoxResult.Cancel)
              //{
              //    e.Cancel = true;
              //}
              //else if (result == MessageBoxResult.Yes)
              //{
              KTVDetailsControl.KTV.Version = KTVDetailsControl.KTV.Version == null ? -1 : -Math.Abs(KTVDetailsControl.KTV.Version.Value) - 1;
              //StaticAccessor.OkeDBAccessor.Database.Refresh(System.Data.Linq.RefreshMode.KeepChanges, KTVDetailsControl.KTV);
              try
              {
                 StaticAccessor.SubmitMyDBChanges();
              }
              catch (ChangeConflictException ex)
              {
                 LocalLog.WriteMessage(ex);
              }

              DBUpdateManager.ChangeMade();

              LuceneSearchKTV.Reload((new Common.Data.KTV[] { this.KTVDetailsControl.KTV }).ToList());
              //}
           }

        }

        //public static string SerializeForLog(this ChangeConflictException e, DataContext context)
        //{
        //   StringBuilder builder = new StringBuilder();

        //   using (StringWriter sw = new StringWriter(builder))
        //   {
        //      sw.WriteLine("Optimistic concurrency error:");
        //      sw.WriteLine(e.Message);

        //      foreach (ObjectChangeConflict occ in context.ChangeConflicts)
        //      {
        //         Type objType = occ.Object.GetType();
        //         MetaTable metatable = context.Mapping.GetTable(objType);
        //         object entityInConflict = occ.Object;

        //         sw.WriteLine("Table name: {0}", metatable.TableName);

        //         var noConflicts =
        //             from property in objType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
        //             where property.CanRead &&
        //                   property.CanWrite &&
        //                   property.GetIndexParameters().Length == 0 &&
        //                   !occ.MemberConflicts.Any(c => c.Member.Name != property.Name)
        //             orderby property.Name
        //             select property;

        //         foreach (var property in noConflicts)
        //         {
        //            sw.WriteLine("\tMember: {0}", property.Name);
        //            sw.WriteLine("\t\tCurrent value: {0}",
        //                property.GetGetMethod().Invoke(occ.Object, new object[0]));
        //         }

        //         sw.WriteLine("\t-- Conflicts Start Here --", metatable.TableName);

        //         foreach (MemberChangeConflict mcc in occ.MemberConflicts)
        //         {
        //            sw.WriteLine("\tMember: {0}", mcc.Member.Name);
        //            sw.WriteLine("\t\tCurrent value: {0}", mcc.CurrentValue);
        //            sw.WriteLine("\t\tOriginal value: {0}", mcc.OriginalValue);
        //            sw.WriteLine("\t\tDatabase value: {0}", mcc.DatabaseValue);
        //         }
        //      }

        //      sw.WriteLine();
        //      sw.WriteLine("Attempted SQL: ");

        //      TextWriter tw = context.Log;

        //      try
        //      {
        //         context.Log = sw;
        //         context.SubmitChanges();
        //      }
        //      catch (ChangeConflictException)
        //      {
        //         // This is what we wanted.
        //      }
        //      catch
        //      {
        //         sw.WriteLine("Unable to recreate SQL!");
        //      }
        //      finally
        //      {
        //         context.Log = tw;
        //      }

        //      sw.WriteLine();

        //      sw.WriteLine(e.SerializeForLog());
        //   }

        //   return builder.ToString();
        //}
    }
}
