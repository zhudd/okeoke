using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Reflection;
using OkeOke.Net.Controls;
using OkeOke.Common;
using System.Data.SqlServerCe;

namespace OkeOke.Net
{
    public class ExceptionHandler
    {
       private static string _lastException = null;
       private static DateTime _lastExceptionTime = DateTime.MinValue;

       private static Queue<DateTime> _exceptionTimes = new Queue<DateTime>();

       public static void HandleException(Exception ex)
       {
          HandleException(ex, true);
       }

       public static void HandleException(Exception ex, bool showMessage)
       {
          try
          {
             if (ex == null)
                return;

             LocalLog.WriteMessage(ex);

             _exceptionTimes.Enqueue(DateTime.Now);
             if (_exceptionTimes.Count > 5)
             {
                //force to shutdown for repeating errors
                DateTime oldest = _exceptionTimes.Dequeue();
                if (DateTime.Now - oldest < TimeSpan.FromSeconds(2))
                   App.Current.Shutdown();
             }

             if (_lastException == ex.Message &&
               DateTime.Now - _lastExceptionTime < TimeSpan.FromSeconds(5))
             {
                return;
             }

             if (DateTime.Now - _lastExceptionTime < TimeSpan.FromSeconds(2))
             {
                return;
             }

             _lastException = ex.Message;
             _lastExceptionTime = DateTime.Now;

             if (ex is System.Data.SqlServerCe.SqlCeException &&
                (ex as System.Data.SqlServerCe.SqlCeException).HResult == -2147217900)
             {
                StaticAccessor.Configuration.DBUpgradeTried = 0;
                StaticAccessor.Configuration.Save();

                MessageBox.Show("Database error. Please restart the program.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
             }

             string firstMessage = ex.Message;
             string firstStackTrace = ex.StackTrace;

             bool hasInner = false;
             while (ex.InnerException != null)
             {
                hasInner = true;
                ex = ex.InnerException;
             }
             string message = (hasInner ? firstMessage + "\n" : "") +
                ex.Message + "\n" +
                (hasInner ? firstStackTrace + "\n" : "") +
                ex.StackTrace;

             LocalLog.WriteMessage(message);

             if (showMessage)
             {
                if (ex.Message.ToUpperInvariant().Contains("Cannot open the shared memory region".ToUpperInvariant()))
                {
                   if (Environment.OSVersion.Version.Major >= 6 &&
                      AppDomain.CurrentDomain.BaseDirectory.StartsWith("c", StringComparison.InvariantCultureIgnoreCase))
                   {
                      MessageBox.Show(Properties.Resources.N_RunProgramInSystemDiskWarning,
                         Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Exclamation);
                   }
                   else
                   {
                      MessageBoxResult result = MessageBox.Show(Properties.Resources.N_SQLceNeedToBeInstalled,
                         Properties.Resources.N_Error, MessageBoxButton.YesNo, MessageBoxImage.Error);
                      if (result == MessageBoxResult.Yes)
                      {
                         string link;
                         if (StaticAccessor.Configuration.CultureInfo.Contains("zh-Hans"))
                         {
                            link = "http://www.microsoft.com/downloads/details.aspx?FamilyID=e497988a-c93a-404c-b161-3a0b323dce24&displayLang=zh-cn";
                         }
                         else if (StaticAccessor.Configuration.CultureInfo.Contains("zh-Hant"))
                         {
                            link = "http://www.microsoft.com/downloads/details.aspx?displaylang=zh-tw&FamilyID=5544c638-c532-48e3-871c-58b49c5d855c";
                         }
                         else
                         {
                            link = "http://www.microsoft.com/downloads/en/details.aspx?FamilyID=e497988a-c93a-404c-b161-3a0b323dce24";
                         }
                         OkeOke.Net.Utilities.AppStartHelper.OpenWebpage(link);
                      }
                   }
                }
                else
                {
                   string otherInfo = string.Format("OS version: {0}\nokeoke version: {1}\nProgram Folder: {2}\nOS Locale: {3}\nSystem ID: {4}\n.net version: {5}\nProgram Start Time: {6}s\n",
                     Environment.OSVersion.Version, Assembly.GetExecutingAssembly().GetName().Version, AppDomain.CurrentDomain.BaseDirectory,
                     Configuration.GetSystemDefaultLocaleNameInEnglish(), StaticAccessor.SystemID, Environment.Version,
                     (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds);

                   if (ex.StackTrace != null && ex.StackTrace.Contains("GridViewRowPresenter.OnLayoutUpdated"))
                   {
                      try
                      {
                         otherInfo += string.Format("\nPlayList.IsLoaded = {0}\n", StaticAccessor.KTVRoom.playListPanel.lvPlayList.IsLoaded);
                      }
                      catch 
                      {
                         otherInfo += "\nKTVRoom.playListPanel.lvPlayList object could be null.\n";
                      }

                      try
                      {
                         otherInfo += string.Format("\nPlayList.Count = {0}\n", StaticAccessor.PlayListManager.PlayList.Count);
                      }
                      catch
                      {
                         otherInfo += "\nStaticAccessor.PlayListManager.PlayList object could be null.\n";
                      }

                      try
                      {
                         if ((DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds < 60)
                         {
                            try
                            {
                               otherInfo += "\nTurning off AutoSaveCurrentPlayList.\n";
                               StaticAccessor.Configuration.AutoSaveCurrentPlayList = false;
                               StaticAccessor.Configuration.Save();
                               otherInfo += "\nAutoSaveCurrentPlayList is turned off.\n";
                            }
                            catch (Exception ex2)
                            {
                               otherInfo += ex2.Message + ex2.StackTrace;
                            }
                                                        
                            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"Data", "PlayList"));
                            string file = System.IO.Path.Combine(path, "LastPlayList.tpl");
                            if (System.IO.File.Exists(file))
                               System.IO.File.Delete(file);
                         }
                      }
                      catch (Exception ex2)
                      {
                         otherInfo += ex2.Message + ex2.StackTrace;
                      }
                   }

                   if (StaticAccessor.Configuration != null &&
                      !string.IsNullOrEmpty(StaticAccessor.Configuration.FeedbackEmail))
                   {
                      otherInfo += string.Format("Email: {0}\n", StaticAccessor.Configuration.FeedbackEmail);
                   }

                   if (ex is SqlCeException)
                   {
                      otherInfo += string.Format("HResult: {0}\nNativeError: {1}\n",
                         (ex as SqlCeException).HResult, (ex as SqlCeException).NativeError);
                   }

                   if (ex.Message.Contains("WPF.Themes.dll"))
                   {
                      try
                      {
                         string dllPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WPF.Themes.dll");
                         otherInfo += string.Format("{0} exists? {1}\n", dllPath, System.IO.File.Exists(dllPath));
                         otherInfo += string.Format("BaseDirectory {0} \n", AppDomain.CurrentDomain.BaseDirectory);
                      }
                      catch { }
                   }

                   if (ex.Message.Contains("OkeOke.ZMPlayer"))
                   {
                      string exePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OkeOke.ZMPlayer.exe");
                      otherInfo += string.Format("{0} exists? {1}\n", exePath, System.IO.File.Exists(exePath));
                      if (System.IO.File.Exists(exePath))
                      {
                         System.Diagnostics.FileVersionInfo myFileVersionInfo = System.Diagnostics.FileVersionInfo.GetVersionInfo(exePath);
                         otherInfo += string.Format("File version {0} \n", myFileVersionInfo.FileVersion);
                      }
                      otherInfo += string.Format("BaseDirectory {0} \n", AppDomain.CurrentDomain.BaseDirectory);

                      MessageBox.Show("The program failed to start due to a failed upgrade attempt.\nPlease try to run OkeOke.AutoUpdate.exe to upgrade the program again.",
                         "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                   }

                   if (Application.Current.Dispatcher.Thread.ManagedThreadId ==
                      System.Threading.Thread.CurrentThread.ManagedThreadId)
                   {
                      ErrorReportWindow window = new ErrorReportWindow(ex.Message, otherInfo + message);
                      if (AdminSetting.Instance.IsCommercialMode)
                         window.ReportError();
                      else
                         window.ShowDialog();
                   }
                   else
                   {
                      Execute.OnUIThread(() =>
                     {
                        ErrorReportWindow window = new ErrorReportWindow(ex.Message, otherInfo + message);
                        if (AdminSetting.Instance.IsCommercialMode)
                           window.ReportError();
                        else
                           window.ShowDialog();
                     });
                   }
                }
             }
          }
          catch (Exception ex2)
          {
             try
             {
                LocalLog.WriteMessage(ex2);

                //try
                //{
                //   AccountServiceClient client = new AccountServiceClient();
                //   ReasonCode code;
                //   bool success;

                //   string _errorReport = string.Format("Email: {0}\n", StaticAccessor.Configuration.FeedbackEmail) +
                //      ex2.Message +
                //      ex2.StackTrace +
                //      ex.Message +
                //      ex.StackTrace;

                //   string error = client.SendFeedback("support@okeoke.net", _errorReport, "App.Current.Shutdown!!!" + ex.Message, out code, out success);
                //}
                //catch { }

                AirRemoteServiceHost.Stop();
                try
                {
                   SmartRemoteServiceHost.Stop();
                }
                catch
                {
                   //ExceptionHandler.HandleException(ex1);
                }
                App.Current.Shutdown();
             }
             catch { }
          }
       }
    }
}
