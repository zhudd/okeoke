using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;
using Facebook;
using OkeOke.Net.Controls;

namespace OkeOke.Net.Utilities
{
   class FacebookHelper
   {
      public const string Hash = "Facebook";
      public const string AppId = "";
      public const string AppSecret = "";

      public static readonly string[] ExtendedPermissions = new[] { "user_about_me" };

      public static Oker CreateUser(string accessToken, out bool existed, out string error)
      {
         try
         {
            error = null;
            existed = false;
            Oker oker = new Oker();
            oker.ID = Guid.NewGuid();
            oker.IsOnline = true;

            // we only have code, but no access token, so in order to get access token use ExchangeCodeForAccessToken
            var oauth = new FacebookOAuthClient { AppId = AppId, AppSecret = AppSecret };

            //object accessTokenResult = oauth.ExchangeCodeForAccessToken(accessToken);
            //string newAccessToken = (accessTokenResult as Facebook.FacebookOAuthResult).AccessToken;

            var fb = new FacebookClient(accessToken);

            object result = fb.Get("/me");
            oker.Name = (result as Facebook.JsonObject)["name"].ToString();
            oker.Email = (result as Facebook.JsonObject)["id"].ToString();
            oker.PasswordHash = FacebookHelper.Hash;

            Oker existOker = StaticAccessor.OkeDBAccessor.Database.Oker.FirstOrDefault(o => o.Email == oker.Email);
            if (existOker != null)
            {
               existed = true;
               return existOker;
            }

            StaticAccessor.OkeDBAccessor.AddOker(oker);

            OkerCookie cookie = new OkerCookie()
            {
               Cookie = accessToken,
               LastLogin = DateTime.Now,
               Oker = oker,
            };
            StaticAccessor.OkeDBAccessor.Database.OkerCookie.InsertOnSubmit(cookie);
            StaticAccessor.SubmitMyDBChanges();

            AccountServiceClient client = new AccountServiceClient();

            try
            {
               ReasonCode code;
               bool success;
               client.CreateAccount(StaticAccessor.SystemID, oker.Email, "Facebook", false, Guid.Empty, oker.Name, out code, out success);
            }
            catch { }

            return oker;
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            error = ex.Message;
            existed = false;
            return null;
         }
      }

      public static bool IsFacebookAccount(Oker oker)
      {
         return oker != null && oker.PasswordHash == Hash;
      }

      public static bool Login(Oker oker, out FacebookOAuthResult result)
      {
         try
         {
            var facebookLoginDialog = new FacebookLoginDialog(FacebookHelper.AppId, FacebookHelper.ExtendedPermissions);
            facebookLoginDialog.TopLevel = true;
            facebookLoginDialog.ShowDialog();
            result = facebookLoginDialog.FacebookOAuthResult;
            if (result != null && result.IsSuccess)
            {
               if (oker != null &&
                  !OkerIdentityAccess.Identities.ContainsKey(oker.ID))
               {
                  OkerIdentityAccess.Identities.Add(oker.ID,
                                      new OkerIdentity()
                                      {
                                         Name = oker.Name,
                                         Email = oker.Email,
                                         SaltedPassword = Guid.Empty,
                                         IsRemainLogin = true

                                      });
               }
               return true;
            }
            else
            {
               return false;
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            result = null;
            return false;
         }
      }

      //TODO
      private static bool VerifyLogin()
      {
        //     try
        //    {
        //       string token = FacebookOAuthResult.AccessToken;     
        //       var fb = new FacebookClient(token);
        //       fb.GetCompleted += new EventHandler<FacebookApiEventArgs>(fb_GetCompleted);
        //       fb.GetAsync("/me");
        //    }
        //    catch { }
        //}

        //void fb_GetCompleted(object sender, FacebookApiEventArgs e)
        //{
        //   if (e.Error is FacebookOAuthException)
        //   {
        //       //(e.Error as FacebookOAuthException).
        //      MessageBox.Show("Session expired. need to login again.");
        //   }

        //   //throw new NotImplementedException();
        //}

         return false;
      }

      public static bool ShareUploadedSong(string accessToken, string url, string songName, out string error)
      {
         try
         {
            bool success = false;
            error = null;

            //string songName = null;
            //try
            //{
            //   KTV ktv = StaticAccessor.OkeDBAccessor.Database.KTV.FirstOrDefault(k => k.ID == myPerformance.KTVID);
            //   songName = ktv == null ? System.IO.Path.GetFileNameWithoutExtension(myPerformance.Path) : ktv.SongName;
            //}
            //catch { }
            //P_FacebookSongMessage   Check out my new song recorded in OkeOke.net: {0} ({1})
            string message = string.Format(Properties.Resources.P_FacebookSongMessage, songName, url);
            success = PostMessage(accessToken, message, out error);

            return success;
         }
         catch (Exception ex)
         {
            error = ex.Message;
            return false;
         }
      }

      private static bool PostMessage(string accessToken, string message, out string error)
      {
         try
         {
            bool success = false;
            error = null;

            //TODO
            FacebookClient fb = new FacebookClient(accessToken);   
            //dynamic parameters = new ExpandoObject();
            //parameters.message = message;
            var parameters = new Dictionary<string, object>
                    {
                        { "message", message },
                    };
            object result = fb.Post("me/feed", parameters);
            try
            {
               string id = (result as Facebook.JsonObject)["id"].ToString();
               success = id != null;
            }
            catch 
            {
               success = false;
            }
            return success;
         }
         catch (Exception ex)
         {
            error = ex.Message;
            return false;
         }
      }
   }
}
