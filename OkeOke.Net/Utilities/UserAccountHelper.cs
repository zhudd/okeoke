using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using System.Windows;
using OkeOke.SDK;
using System.Windows.Input;
using OkeOke.Common;
using OkeOke.Net.Controls;
using System.Data.Linq.SqlClient;

namespace OkeOke.Net.Utilities
{
   class UserAccountHelper
   {
      public static bool ValidateNewOnlineAccount(Oker oker, 
         NewOnlineAccountControl newOnlineAcc,
         bool isEditMode,
         string oldUserName,
         string oldEmail,
         out Guid saltedPassword)
      {
         if (!isEditMode)
         {
            if (!ValidateNewOnlineAccount(newOnlineAcc))
            {
               saltedPassword = Guid.Empty;
               return false;
            }
         }

         saltedPassword = Guid.Empty;

         AccountServiceClient client = new AccountServiceClient();
         ReasonCode code = ReasonCode.ServiceException;
         bool success = false;

         if (string.IsNullOrEmpty(newOnlineAcc.Email) ||
            !System.Text.RegularExpressions.Regex.Match(newOnlineAcc.Email.ToUpperInvariant(),
               @"^[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,4}$").Success)
         {
            MessageBox.Show(Properties.Resources.N_InvalidEmail, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         if (string.IsNullOrEmpty(newOnlineAcc.UserName))
         {
            MessageBox.Show(Properties.Resources.N_InvalidUserName, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         if (!(newOnlineAcc.cbxAckUserAgreement.IsChecked ?? false))
         {
            MessageBox.Show(Properties.Resources.N_MustAgreeEULA, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         if (!string.Equals(newOnlineAcc.Password, newOnlineAcc.Password2))
         {
            MessageBox.Show(Properties.Resources.E_PasswordNotMatch, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         SaltedHash hash = SaltedHash.Create(newOnlineAcc.Password);

         string errorMsg = string.Empty;
         if (isEditMode)
         {
            if (!string.Equals(oker.Name, oldUserName) && !string.Equals(oker.Email, oldEmail))
            {
               MessageBox.Show(Properties.Resources.E_EmailUserChangeBoth, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return false;
            }

            bool isUserNameChanged = !string.Equals(oker.Name, oldUserName);

            errorMsg = client.EditAccount(StaticAccessor.SystemID, newOnlineAcc.Email, isUserNameChanged,
               hash.Salt, newOnlineAcc.IsRememberComputer,
               new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash)), newOnlineAcc.UserName, out code, out success);

            if (success && !newOnlineAcc.IsRememberComputer)
            {
               oker.Token = Guid.Empty;
            }

         }
         else
         {
            try
            {
               errorMsg = client.CreateAccount(StaticAccessor.SystemID, newOnlineAcc.Email,
                  hash.Salt, newOnlineAcc.IsRememberComputer,
                  new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash)), newOnlineAcc.UserName, out code, out success);
            }
            catch (Exception ex)
            {
               MessageBox.Show(string.Format(Properties.Resources.P_CreateAccountFailedWithError, ex.Message),
                  Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
               return false;
            }
         }

         if (success)
         {
            saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash));
            oker.Name = newOnlineAcc.UserName;
            oker.Email = newOnlineAcc.Email;
            if (newOnlineAcc.IsRememberComputer)
               oker.Token = StaticAccessor.SystemToken;
            else
               oker.Token = Guid.Empty;
            oker.IsOnline = true;

            return true;
         }
         else
         {
            WebServiceHelper.HandleReasonCode(code, errorMsg);
            return false;
         }
      }

      public static bool ValidateNewLocalAccount(UserDetails localUserDetail)
      {
         if (string.IsNullOrEmpty(localUserDetail.Oker.Name))
         {
            MessageBox.Show(Properties.Resources.N_UserNameCantBeEmpty, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         if (StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => SqlMethods.Equals(o.Name, localUserDetail.Oker.Name)) != null)
         {
            MessageBox.Show(Properties.Resources.N_UserNameAlreadyEixisted, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }
         return true;
      }

      public static bool ValidateNewOnlineAccount(NewOnlineAccountControl newOnlineAcc)
      {
         if (StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => SqlMethods.Equals(o.Name, newOnlineAcc.UserName)) != null)
         {
            MessageBox.Show(Properties.Resources.N_UserNameAlreadyEixisted, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }
         return true;
      }

      public static bool ValidateLoginOnlineAccount(LoginOnlineAccountControl loginOnlineAcc)
      {
         if (StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => SqlMethods.Equals(o.Name, loginOnlineAcc.UserName)) != null)
         {
            MessageBox.Show(Properties.Resources.N_UserNameAlreadyEixisted, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }
         return true;
      }

      public static bool LoginOnlineAccount(Oker oker, LoginOnlineAccountControl loginOnlineAcc)
      {
         try
         {
            if (!UserAccountHelper.ValidateLoginOnlineAccount(loginOnlineAcc))
               return false;

            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code;
            bool success;
            string errorMsg;
            errorMsg = client.GetPasswordSalt(StaticAccessor.SystemID, loginOnlineAcc.Email, loginOnlineAcc.IsRememberComputer, Guid.Empty,
               !string.IsNullOrEmpty(loginOnlineAcc.Email), loginOnlineAcc.UserName, out code, out success);

            if (!success)
            {
               WebServiceHelper.HandleReasonCode(code, errorMsg);
               return false;
            }

            SaltedHash saltedHash = SaltedHash.Create(errorMsg, loginOnlineAcc.Password, null);
            Guid saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(saltedHash.Hash));

            errorMsg = client.Login(StaticAccessor.SystemID, loginOnlineAcc.Email, loginOnlineAcc.IsRememberComputer, saltedPassword,
               !string.IsNullOrEmpty(loginOnlineAcc.Email), loginOnlineAcc.UserName, out code, out success);

            if (!success)
            {
               WebServiceHelper.HandleReasonCode(code, errorMsg);
               return false;
            }

            if (!string.IsNullOrEmpty(loginOnlineAcc.Email))
            {
               loginOnlineAcc.UserName = errorMsg;
            }
            else
            {
               loginOnlineAcc.Email = errorMsg;
            }


            oker.Name = loginOnlineAcc.UserName;
            oker.Email = loginOnlineAcc.Email;
            oker.IsOnline = true;

            OkerIdentityAccess.Identities.Add(oker.ID,
               new OkerIdentity()
               {
                  Name = oker.Name,
                  Email = oker.Email,
                  SaltedPassword = saltedPassword,
                  IsRemainLogin = false

               });
            return true;
         }
         catch (Exception ex)
         {
            MessageBox.Show(string.Format("{0}", ex.Message), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }
      }

   }
}


