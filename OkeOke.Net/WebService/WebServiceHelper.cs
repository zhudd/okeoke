using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;

namespace OkeOke.Net
{
   public class WebServiceHelper
   {
      public static void HandleReasonCode(ReasonCode code, string errorMessage)
      {
         string returnMsg = string.Empty;
         switch (code)
         {
            case ReasonCode.ServerNotRead:
               returnMsg = Properties.Resources.N_ServerNotRead;
               break;
            case ReasonCode.AccountNotFound:
               returnMsg = Properties.Resources.N_AccountNotFound;
               break;
            case ReasonCode.ComputerBlocked:
               returnMsg = Properties.Resources.N_ComputerBlocked;
               break;
            case ReasonCode.TokenNotMatch:
               returnMsg = Properties.Resources.N_TokenNotMatch;
               break;
            case ReasonCode.EmailExisted:
               returnMsg = Properties.Resources.N_EmailAlreadyExist;
               break;
            case ReasonCode.UserNameExisted:
               returnMsg = Properties.Resources.N_UserNameAlreadyEixisted;
               break;
            case ReasonCode.CreateAccountFailed:
               returnMsg = Properties.Resources.N_CreateAccountFailed;
               break;
            default:
               returnMsg = code.ToString();
               break;
         }
         MessageBox.Show(string.Format("{0}\n{1}", returnMsg, errorMessage), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);

      }
   }
}
