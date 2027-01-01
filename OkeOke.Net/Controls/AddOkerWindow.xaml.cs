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
using OkeOke.SDK;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Data.Linq.SqlClient;
using OkeOke.Net.Utilities;
using Facebook;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for AddOkerWindow.xaml
   /// </summary>
   public partial class AddOkerWindow : Window
   {
      public Oker Oker { get { return _oker; } }

      private Oker _oker;

      private Oker _originalOker;
      private bool _saved = false;

      private bool _isEditMode = false;
      private Guid _saltedPassword;

      private enum Step { 
         SelectAccountType, 
         CreateNewLocalAccount,
         CreateNewOnlineAccount, CreateNewOnlineAccountValidation, CreateNewOnlineAccountWelcome,
         LoginOnlineAccount, LoginOnlineAccountValidation, LoginOnlineAccountValidationWelcome
      };

      private Step _currentStep = Step.SelectAccountType;

      private string _oldUserName;
      private string _oldEmail;

      public AddOkerWindow(Oker oker, int login)
         : this(oker)
      {
         if (login == 0)
            return;

         pnlContent.Children.Clear();
         txtStepDescription.Text = Properties.Resources.N_EnterOnlineAccInfo;
         _loginOnlineAcc = new LoginOnlineAccountControl();
         _loginOnlineAcc.UserName = _oker.Name;
         _loginOnlineAcc.Email = _oker.Email;
         pnlContent.Children.Add(_loginOnlineAcc);
         _currentStep = Step.LoginOnlineAccount;
      }

      void AddOkerWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
      {
         if (_isEditMode && !_saved)
         {
            _oker.Name = _originalOker.Name;
            _oker.Email = _originalOker.Email;
            _oker.Token = _originalOker.Token;
         }
      }

      public AddOkerWindow(Oker oker)
      {
         InitializeComponent();

         _oker = oker;

         this.Closing += new System.ComponentModel.CancelEventHandler(AddOkerWindow_Closing);
      }

      /// <summary>
      /// ctor only for online account
      /// </summary>
      /// <param name="oker"></param>
      /// <param name="isEdit"></param>
      /// <param name="isChangeToOnline"></param>
      public AddOkerWindow(Oker oker, bool isEdit)
         : this(oker)
      {
         _isEditMode = isEdit;

         if (isEdit)
         {
            this.Title = Properties.Resources.N_EditUserInfo;

            _oldEmail = oker.Email;
            _oldUserName = oker.Name;

            _originalOker = OkeDBHelper.CloneEntity(oker) as Oker;
                        
            #region try to auto log in
            OkerIdentity identity = null;
            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code = ReasonCode.ServiceException;
            bool success = false;

            if (!OkerIdentityAccess.Identities.TryGetValue(oker.ID, out identity))
            {
               if (StaticAccessor.OkeDBAccessor.CurrentOker.Token ==
                   new Guid(OkeOke.Common.MediaFileIdentifier.GetMd5Sum(StaticAccessor.SystemID.ToString())))
               {
                  //check if computer is registered for the user
                  string errorMsg = client.IsComputerOkerPairExist(StaticAccessor.SystemID, oker.Email, true, Guid.Empty, out code, out success);

                  if (success)
                  {
                     OkerIdentityAccess.Identities.Add(oker.ID,
                        new OkerIdentity()
                        {
                           Email = oker.Email,
                           IsRemainLogin = true,
                           Name = oker.Name,
                        });
                  }
               }
            }

            success = OkerIdentityAccess.Identities.ContainsKey(oker.ID);
            #endregion

            //show login window if login failed
            if (success)
            {
               _currentStep = Step.CreateNewOnlineAccount;
               txtStepDescription.Text = Properties.Resources.N_EditUserInfo;
               pnlContent.Children.Clear();
               _newOnlineAcc = new NewOnlineAccountControl();
               _newOnlineAcc.UserName = oker.Name;
               _newOnlineAcc.Email = oker.Email;
               _newOnlineAcc.IsRememberComputer = (oker.Token == StaticAccessor.SystemToken);
               pnlContent.Children.Add(_newOnlineAcc);
            }
            else
            {
               _currentStep = Step.LoginOnlineAccount;

               txtStepDescription.Text = Properties.Resources.N_LoginFist;

               pnlContent.Children.Clear();
               _loginOnlineAcc = new LoginOnlineAccountControl();
               _loginOnlineAcc.UserName = oker.Name;
               _loginOnlineAcc.Email = oker.Email;

               pnlContent.Children.Add(_loginOnlineAcc);
            }
         }
         else
         {
            _currentStep = Step.CreateNewOnlineAccount;
            txtStepDescription.Text = Properties.Resources.N_EnterOnlineAccInfo;
            pnlContent.Children.Clear();
            _newOnlineAcc = new NewOnlineAccountControl();
            _newOnlineAcc.UserName = oker.Name;
            _newOnlineAcc.Email = oker.Email;
            _newOnlineAcc.IsRememberComputer = (oker.Token == StaticAccessor.SystemToken);
            pnlContent.Children.Add(_newOnlineAcc);
         }
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         this.DialogResult = false;
      }

      UserDetails _localUserDetail = null;
      LoginOnlineAccountControl _loginOnlineAcc = null;
      NewOnlineAccountControl _newOnlineAcc = null;
      VerificationCodeInputContro1 _verificationControl = null;

      private void btnNext_Click(object sender, RoutedEventArgs e)
      {
         switch (_currentStep)
         {
            case Step.SelectAccountType:
               pnlContent.Children.Clear();
               switch (userTypeSelector.SelectedType)
               {
                  case CreateAccountType.NewLocal:
                     txtStepDescription.Text = Properties.Resources.N_EnterNewLocalAccInfo;
                     _localUserDetail = new UserDetails();
                     _localUserDetail.Oker = _oker;
                     _localUserDetail.cbxIsActive.Visibility = Visibility.Hidden;
                     _localUserDetail.cbxIsDisabled.Visibility = Visibility.Hidden;
                     _localUserDetail.cbxIsOnline.Visibility = Visibility.Hidden;
                     pnlContent.Children.Add(_localUserDetail);
                     _currentStep = Step.CreateNewLocalAccount;
                     btnNext.Content = Properties.Resources.N_Save;
                     break;
                  case CreateAccountType.ExistingOnline:
                     txtStepDescription.Text = Properties.Resources.N_EnterOnlineAccInfo;
                     _loginOnlineAcc = new LoginOnlineAccountControl();
                     pnlContent.Children.Add(_loginOnlineAcc);
                     //btnNext.IsEnabled = false;
                     _currentStep = Step.LoginOnlineAccount;
                     break;
                  case CreateAccountType.NewOnline:
                     txtStepDescription.Text = Properties.Resources.N_EnterNewOnlineAccInfo;
                     _newOnlineAcc = new NewOnlineAccountControl();
                     pnlContent.Children.Add(_newOnlineAcc);
                     //btnNext.IsEnabled = false;
                     _currentStep = Step.CreateNewOnlineAccount;
                     break;
                  case CreateAccountType.FacebookAcc:
                     FacebookOAuthResult result;
                     if (FacebookHelper.Login(null, out result))
                     {
                        bool alreadyExisted;
                        string error;
                        Oker oker = FacebookHelper.CreateUser(result.AccessToken, out alreadyExisted, out error);

                        if (oker != null)
                        {
                           StaticAccessor.OkeDBAccessor.CurrentOker = oker;
                           StaticAccessor.Configuration.DefaultOkerID = oker.ID;
                           StaticAccessor.Configuration.Save();
                           this._oker = oker;

                           MessageBox.Show(string.Format(Properties.Resources.P_AutoPostFacebookAfterSongUploadedWarning, oker.Name),
                              Properties.Resources.N_Welcome, MessageBoxButton.OK, MessageBoxImage.Information);

                           if (!OkerIdentityAccess.Identities.ContainsKey(_oker.ID))
                           {
                              OkerIdentityAccess.Identities.Add(_oker.ID,
                                      new OkerIdentity()
                                      {
                                         Name = _oker.Name,
                                         Email = _oker.Email,
                                         SaltedPassword = _saltedPassword,
                                         IsRemainLogin = true
                                      });
                           }

                           pnlContent.Children.Clear();

                           txtStepDescription.Text = string.Format(Properties.Resources.P_NewFacebookAccountWelcome, StaticAccessor.OkeDBAccessor.CurrentOker.Name);
                           btnNext.Content = Properties.Resources.N_Close;
                           btnCancel.Visibility = System.Windows.Visibility.Hidden;
                           _currentStep = Step.LoginOnlineAccountValidationWelcome;
                        }
                        else
                        {
                           MessageBox.Show(string.Format(Properties.Resources.P_FailedToLoginFacebook, error),
                                              Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                     }
                     break;
               }
               break;
            case Step.CreateNewLocalAccount:
               if (UserAccountHelper.ValidateNewLocalAccount(_localUserDetail))
               {
                  this.DialogResult = true;
                  this.Close();
               }
               break;
            case Step.CreateNewOnlineAccount:
               if (UserAccountHelper.ValidateNewOnlineAccount(_oker, 
                  _newOnlineAcc,
                  _isEditMode,
                  _oldUserName,
                  _oldEmail,
                  out _saltedPassword))
               {
                  pnlContent.Children.Clear();

                  //old verification step
                  //_verificationControl = new VerificationCodeInputContro1();
                  //pnlContent.Children.Add(_verificationControl);
                  //txtStepDescription.Text = Properties.Resources.N_EnterVerificationCode;
                  //_currentStep = Step.CreateNewOnlineAccountValidation; 

                  txtStepDescription.Text = Properties.Resources.N_NewOnlineAccountWelcome;
                  _currentStep = Step.CreateNewOnlineAccountWelcome;
                  btnNext.Content = Properties.Resources.N_Close;
                  _oker.Name = _newOnlineAcc.UserName;
                  _oker.Email = _newOnlineAcc.Email;
                  if (_newOnlineAcc.IsRememberComputer)
                     _oker.Token = StaticAccessor.SystemToken;
                  else
                     _oker.Token = Guid.Empty;
                  _oker.IsOnline = true;

                  if (_isEditMode)
                  {
                     StaticAccessor.SubmitMyDBChanges();
                     _saved = true;
                  }
                  else
                  {
                     OkerIdentityAccess.Identities.Add(_oker.ID,
                                new OkerIdentity()
                                {
                                   Name = _oker.Name,
                                   Email = _oker.Email,
                                   SaltedPassword = _saltedPassword,
                                   IsRemainLogin = false

                                });
                  }
               }
               break;
            case Step.CreateNewOnlineAccountWelcome:
               this.DialogResult = true;
               this.Close();
               break;
            case Step.CreateNewOnlineAccountValidation:
               if (ValidateToken())
               {
                  _oker.Name = _newOnlineAcc.UserName;
                  _oker.Email = _newOnlineAcc.Email;
                  if (_newOnlineAcc.IsRememberComputer)
                     _oker.Token = StaticAccessor.SystemToken;
                  else
                     _oker.Token = Guid.Empty;
                  _oker.IsOnline = true;

                  if (_isEditMode)
                  {
                     StaticAccessor.SubmitMyDBChanges();
                     _saved = true;
                  }
                  else
                  {
                     OkerIdentityAccess.Identities.Add(_oker.ID,
                                new OkerIdentity()
                                {
                                   Name = _oker.Name,
                                   Email = _oker.Email,
                                   SaltedPassword = _saltedPassword,
                                   IsRemainLogin = false

                                });
                     this.DialogResult = true;
                  }
                  this.Close();
               }
               break;
            case Step.LoginOnlineAccount:
               if (UserAccountHelper.LoginOnlineAccount(_oker, _loginOnlineAcc))
               {
                  if (_loginOnlineAcc.IsRememberComputer &&
                     _oker.Token != StaticAccessor.SystemToken)
                  {
                     pnlContent.Children.Clear();

                     //old way
                     //_verificationControl = new VerificationCodeInputContro1();
                     //pnlContent.Children.Add(_verificationControl);
                     //txtStepDescription.Text = Properties.Resources.N_EnterVerificationCode;
                     //_currentStep = Step.LoginOnlineAccountValidation;
                     txtStepDescription.Text = Properties.Resources.N_NewOnlineAccountWelcome;
                     btnNext.Content = Properties.Resources.N_Close;
                     btnCancel.Visibility = System.Windows.Visibility.Hidden;
                     _currentStep = Step.LoginOnlineAccountValidationWelcome;
                  }
                  else
                  {
                     if (_isEditMode)
                     {
                        _currentStep = Step.CreateNewOnlineAccount;
                        txtStepDescription.Text = Properties.Resources.N_EditUserInfo;
                        pnlContent.Children.Clear();
                        _newOnlineAcc = new NewOnlineAccountControl();
                        _newOnlineAcc.UserName = _oker.Name;
                        _newOnlineAcc.Email = _oker.Email;
                        _newOnlineAcc.IsRememberComputer = (_oker.Token == StaticAccessor.SystemToken);
                        pnlContent.Children.Add(_newOnlineAcc);
                     }
                     else
                     {
                        this.DialogResult = true;
                        this.Close();
                     }
                  }
               }
               break;
            case Step.LoginOnlineAccountValidation:
               if (ValidateToken())
               {
                  _oker.Name = _loginOnlineAcc.UserName;
                  _oker.Email = _loginOnlineAcc.Email;
                  _oker.IsOnline = true;
                  if (_loginOnlineAcc.IsRememberComputer)
                     _oker.Token = StaticAccessor.SystemToken;
                  else
                     _oker.Token = Guid.Empty;
                  StaticAccessor.SubmitMyDBChanges();
                  OkerIdentityAccess.Identities[_oker.ID].IsRemainLogin = true;

                  if (_isEditMode)
                  {
                     _currentStep = Step.CreateNewOnlineAccount;
                     txtStepDescription.Text = Properties.Resources.N_EditUserInfo;
                     pnlContent.Children.Clear();
                     _newOnlineAcc = new NewOnlineAccountControl();
                     _newOnlineAcc.UserName = _oker.Name;
                     _newOnlineAcc.Email = _oker.Email;
                     _newOnlineAcc.IsRememberComputer = (_oker.Token == StaticAccessor.SystemToken);
                     pnlContent.Children.Add(_newOnlineAcc);
                  }
                  else
                  {
                     this.DialogResult = true;
                     this.Close();
                  }
               }
               break;
            case Step.LoginOnlineAccountValidationWelcome:
               if (FacebookHelper.IsFacebookAccount(StaticAccessor.OkeDBAccessor.CurrentOker))
               {
                  this.DialogResult = true;
                  this.Close();
               }
               else
               {
                  _oker.Name = _loginOnlineAcc.UserName;
                  _oker.Email = _loginOnlineAcc.Email;
                  _oker.IsOnline = true;
                  if (_loginOnlineAcc.IsRememberComputer)
                     _oker.Token = StaticAccessor.SystemToken;
                  else
                     _oker.Token = Guid.Empty;
                  StaticAccessor.SubmitMyDBChanges();
                  OkerIdentityAccess.Identities[_oker.ID].IsRemainLogin = true;

                  if (_isEditMode)
                  {
                     _currentStep = Step.CreateNewOnlineAccount;
                     txtStepDescription.Text = Properties.Resources.N_EditUserInfo;
                     pnlContent.Children.Clear();
                     _newOnlineAcc = new NewOnlineAccountControl();
                     _newOnlineAcc.UserName = _oker.Name;
                     _newOnlineAcc.Email = _oker.Email;
                     _newOnlineAcc.IsRememberComputer = (_oker.Token == StaticAccessor.SystemToken);
                     pnlContent.Children.Add(_newOnlineAcc);
                  }
                  else
                  {
                     this.DialogResult = true;
                     this.Close();
                  }
               }
               break;
         }
      }

      //private bool ValidateNewOnlineAccount(out Guid saltedPassword)
      //{
      //   if (!_isEditMode)
      //   {
      //      if (!ValidateNewOnlineAccount())
      //      {
      //         saltedPassword = Guid.Empty;
      //         return false;
      //      }
      //   }

      //   saltedPassword = Guid.Empty;

      //   AccountServiceClient client = new AccountServiceClient();
      //   ReasonCode code = ReasonCode.ServiceException;
      //   bool success = false;

      //   if (string.IsNullOrEmpty(_newOnlineAcc.Email) || 
      //      !System.Text.RegularExpressions.Regex.Match(_newOnlineAcc.Email.ToUpperInvariant(),
      //         @"^[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,4}$").Success)
      //   {
      //      MessageBox.Show(Properties.Resources.N_InvalidEmail, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //      return false;
      //   }

      //   if (string.IsNullOrEmpty(_newOnlineAcc.UserName))
      //   {
      //      MessageBox.Show(Properties.Resources.N_InvalidUserName, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //      return false;
      //   }

      //   if (!(_newOnlineAcc.cbxAckUserAgreement.IsChecked ?? false))
      //   {
      //      MessageBox.Show(Properties.Resources.N_MustAgreeEULA, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //      return false;
      //   }

      //   if (!string.Equals(_newOnlineAcc.Password, _newOnlineAcc.Password2))
      //   {
      //      MessageBox.Show(Properties.Resources.E_PasswordNotMatch, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //      return false;
      //   }

      //   SaltedHash hash = SaltedHash.Create(_newOnlineAcc.Password);
         
      //   string errorMsg = string.Empty;
      //   if (_isEditMode)
      //   {
      //      if (!string.Equals(_oker.Name, _oldUserName) && !string.Equals(_oker.Email, _oldEmail))
      //      {
      //         MessageBox.Show(Properties.Resources.E_EmailUserChangeBoth, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //         return false;
      //      }

      //      bool isUserNameChanged = !string.Equals(_oker.Name, _oldUserName);

      //      Cursor = Cursors.Wait;
      //      errorMsg = client.EditAccount(StaticAccessor.SystemID, _newOnlineAcc.Email, isUserNameChanged,
      //         hash.Salt,_newOnlineAcc.IsRememberComputer,
      //         new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash)),_newOnlineAcc.UserName, out code, out success);

      //      if (success && !_newOnlineAcc.IsRememberComputer)
      //      {
      //         _oker.Token = Guid.Empty;
      //      }

      //      Cursor = Cursors.Arrow;
      //   }
      //   else
      //   {
      //      try
      //      {
      //         Cursor = Cursors.Wait;
      //         errorMsg = client.CreateAccount(StaticAccessor.SystemID, _newOnlineAcc.Email,
      //            hash.Salt, _newOnlineAcc.IsRememberComputer,
      //            new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash)), _newOnlineAcc.UserName, out code, out success);
      //         Cursor = Cursors.Arrow;
      //      }
      //      catch (Exception ex)
      //      {
      //         Cursor = Cursors.Arrow;
      //         MessageBox.Show(string.Format(Properties.Resources.P_CreateAccountFailedWithError, ex.Message), 
      //            Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
      //         return false;
      //      }
      //   }

      //   if (success)
      //   {
      //      saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(hash.Hash));
      //      return true;
      //   }
      //   else
      //   {
      //      WebServiceHelper.HandleReasonCode(code, errorMsg);
      //      return false;
      //   }
      //}

      private bool LoginOnlineAccount()
      {
         if (!UserAccountHelper.ValidateLoginOnlineAccount(_loginOnlineAcc))
            return false;

         AccountServiceClient client = new AccountServiceClient();
         ReasonCode code;
         bool success;
         string errorMsg;
         Cursor = Cursors.Wait;
         errorMsg = client.GetPasswordSalt(StaticAccessor.SystemID, _loginOnlineAcc.Email, _loginOnlineAcc.IsRememberComputer, Guid.Empty,
            !string.IsNullOrEmpty(_loginOnlineAcc.Email), _loginOnlineAcc.UserName, out code, out success);
         Cursor = Cursors.Arrow;

         if (!success)
         {
            WebServiceHelper.HandleReasonCode(code, errorMsg);
            return false;
         }

         SaltedHash saltedHash = SaltedHash.Create(errorMsg, _loginOnlineAcc.Password, null);
         Guid saltedPassword = new Guid(MediaFileIdentifier.GetMd5Sum(saltedHash.Hash));

         Cursor = Cursors.Wait;
         errorMsg = client.Login(StaticAccessor.SystemID, _loginOnlineAcc.Email, _loginOnlineAcc.IsRememberComputer, saltedPassword,
            !string.IsNullOrEmpty(_loginOnlineAcc.Email), _loginOnlineAcc.UserName, out code, out success);
         Cursor = Cursors.Arrow;

         if (!success)
         {
            WebServiceHelper.HandleReasonCode(code, errorMsg);
            return false;
         }

         if (!string.IsNullOrEmpty(_loginOnlineAcc.Email))
         {
            _loginOnlineAcc.UserName = errorMsg;
         }
         else
         {
            _loginOnlineAcc.Email = errorMsg;
         }


         _oker.Name = _loginOnlineAcc.UserName;
         _oker.Email = _loginOnlineAcc.Email;
         _oker.IsOnline = true;

         OkerIdentityAccess.Identities.Add(_oker.ID,
            new OkerIdentity()
            {
               Name = _oker.Name,
               Email = _oker.Email,
               SaltedPassword = saltedPassword,
               IsRemainLogin = false

            });
         return true;
      }     

      private bool ValidateToken()
      {
         Guid token;
         try
         {
            token = new Guid(_verificationControl.txtVerificationCode.Text.Trim());
         }
         catch
         {
            MessageBox.Show(Properties.Resources.E_TokenNotValid, Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
         }

         if (_currentStep == Step.LoginOnlineAccountValidation)
         {
            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code;
            bool success;
            string errorMsg;
            Cursor = Cursors.Wait;
            errorMsg = client.RegisterComputer(StaticAccessor.SystemID, _loginOnlineAcc.Email, token, string.IsNullOrEmpty(_loginOnlineAcc.UserName), _loginOnlineAcc.UserName, out code, out success);
            Cursor = Cursors.Arrow;

            if (success)
               return true;
            else
            {
               WebServiceHelper.HandleReasonCode(code, errorMsg);
               return false;
            }
         }
         else if (_currentStep == Step.CreateNewOnlineAccountValidation)
         {
            AccountServiceClient client = new AccountServiceClient();
            ReasonCode code;
            bool success;
            string errorMsg;

             string email;
             string userName;
             bool isRememberComputer;

             if (_newOnlineAcc == null)
             {
                 email = _loginOnlineAcc.Email;
                 userName = _loginOnlineAcc.UserName;
                 isRememberComputer = _loginOnlineAcc.IsRememberComputer;
             }
             else
             {
                 email = _newOnlineAcc.Email;
                 userName = _newOnlineAcc.UserName;
                 isRememberComputer = _newOnlineAcc.IsRememberComputer;
             }

             Cursor = Cursors.Wait;
            if (_isEditMode)
            {
                errorMsg = client.VerifyAccountEdit(StaticAccessor.SystemID, email, isRememberComputer, userName, token, out code, out success);
            }
            else
            {
               errorMsg = client.VerifyAccount(StaticAccessor.SystemID, email, isRememberComputer, token, out code, out success);
            }
            Cursor = Cursors.Arrow;

            if (success)
               return true;
            else
            {
               WebServiceHelper.HandleReasonCode(code, errorMsg);
               return false;
            }
         }

         return true;
      }
            
   }
}
