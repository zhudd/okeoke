using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Net.Controls;
using OkeOke.SDK;
using OkeOke.Common;
using System.Windows;

namespace OkeOke.Net.Utilities
{
   class AdminAuthHelper
   {
      static public bool Authenticate()
      {
         if(!StaticAccessor.Configuration.EnableAdminPassword ||
            StaticAccessor.RememberAdminPassword)
            return true;

         try 
         {
            VerifyPasswordWindow window = new VerifyPasswordWindow();
            if (StaticAccessor.KTVRoom != null && StaticAccessor.KTVRoom.IsVisible)
               window.Owner = StaticAccessor.KTVRoom;
            window.ShowDialog();
            if (window.Result == System.Windows.MessageBoxResult.OK)
            {
               //verify password
               if (VerifyPassword(window.Password))
               {
                  if (window.DontAskMeAgain)
                     StaticAccessor.RememberAdminPassword = true;
                  return true;
               }
               else
               {
                  MessageBox.Show(Properties.Resources.N_PasswordNotCorrect, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
                  return false;
               }
            }
         }
         catch (Exception ex)
         {
            ExceptionHandler.HandleException(ex);
         }

         return false;
      }

      static public void GetSaltedPassword(string password, out Guid saltedPassword, out string salt)
      {
         salt = Guid.NewGuid().ToString();
         SaltedHash saltedHash = SaltedHash.Create(salt, password, null);
         saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(saltedHash.Hash));
      }

      static public bool VerifyPassword(string password)
      {
         //verify password
         SaltedHash saltedHash = SaltedHash.Create(StaticAccessor.Configuration.AdminPasswordSalt, password, null);
         Guid saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(saltedHash.Hash));
         return (StaticAccessor.Configuration.AdminPasswordSalted == saltedPassword);
      }
   }
}
