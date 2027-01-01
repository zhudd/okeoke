using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Windows;
using OkeOke.Common;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.Threading;
using System.Data.SqlServerCe;

namespace OkeOke.Net
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
       Mutex _mutex;
       
       protected override void OnStartup(StartupEventArgs e)
       {
          CheckRunningFolder();

          try
          {
             _mutex = new Mutex(false, "okeoke.net karaoke " + Environment.UserName + AppDomain.CurrentDomain.BaseDirectory.Replace('\\', '_'));
          }
          catch 
          {
             _mutex = new Mutex(false, "okeoke.net karaoke " + Environment.UserName);
          }
          if (!_mutex.WaitOne(0, false))
          {
             //for messagebox to block the UI
             Window temp = new Window();
             temp.Visibility = Visibility.Hidden;
             temp.Show();

             MessageBox.Show("Another instance of this application is already running.\nYou can only run one instance of this application. The program will exit.",
                "OkeOke.net Is Already Running", MessageBoxButton.OK, MessageBoxImage.Exclamation);

             temp.Close();
             this.Shutdown();
          }

          Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
          
          try
          {
             Version sqlVer = System.Reflection.Assembly.GetAssembly(typeof(System.Data.SqlServerCe.SqlCeCommand)).GetName().Version;
             if (sqlVer != new Version(3, 5, 1, 0))
             {
                Window temp = new Window();
                temp.Visibility = Visibility.Hidden;
                temp.Show();
                MessageBox.Show("Your computer has a different version of Microsoft SQL ce installed. The version OkeOke expected is 3.5.1.0, and you are running " + sqlVer.ToString() +
                   ".\n\nThis problem might cause OkeOke program to hang or other unexpected behavior.\n\n To fix this issue, please try to uninstall existing SQL ce installed in your machine." +
                   " Optionally, you can manually install SQL ce 3.5 sp2.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                temp.Close();
             }
          }
          catch { }

          try
          {
             string dll = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WPF.Themes.dll");
             if (File.Exists(dll))
             {
                Assembly assembly = Assembly.LoadFile(dll);

                AppDomain.CurrentDomain.Load(assembly.GetName());
             }
          }
          catch(Exception ex)
          {
             LocalLog.WriteMessage(ex);
          }

          //test privilege
          string testFile = string.Empty;
          try
          {
             StreamWriter testWriter;
             testFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test.txt");
             if (File.Exists(testFile))
             {
                File.Delete(testFile);
             }
             using (testWriter = new StreamWriter(testFile))
             {
                testWriter.WriteLine("test");
             }
             File.Delete(testFile);

             testFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine("data", "settings.xml"));
             if (File.Exists(testFile))
             {
                //attempt to open it
                using (StreamWriter writer = new StreamWriter(testFile, true))
                { }
             }
          }
          catch (UnauthorizedAccessException ex)
          {
             Debug.WriteLine(ex.Message);
             try
             {
                ProcessStartInfo info = new ProcessStartInfo(Assembly.GetExecutingAssembly().GetName().CodeBase);
                info.Verb = "runas";
                Process.Start(info);

                this.Shutdown();
                return;
             }
             catch { }
          }
          catch (System.IO.IOException)
          { }
          catch (Exception ex)
          {
             ExceptionHandler.HandleException(ex);
          }

          #region test with db file -- not used for now
          //try
          //{
          //   string myokedb = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"data\myokedb.sdf");
          //   myokedb = @"C:\Program Files\atest\myokedb.sdf";
          //   if (File.Exists(myokedb))
          //   {
          //      string connstring = string.Format("Data Source='{0}'; LCID=1033; Encrypt = false;", System.IO.Path.GetFullPath(myokedb).Replace("'", "''"));
          //      OkeOke.Common.Data.OkeDB okeDB = new Common.Data.OkeDB(connstring);
          //      okeDB.Oker.First();
          //   }
          //}
          //catch (System.Data.SqlServerCe.SqlCeException ex)
          //{
          //   //if (ex.HResult == -2147467259)
          //   //Debug.WriteLine(ex.Message);
          //   //try
          //   //{
          //   //   ProcessStartInfo info = new ProcessStartInfo(Assembly.GetExecutingAssembly().GetName().CodeBase);
          //   //   info.Verb = "runas";
          //   //   Process.Start(info);

          //   //   this.Shutdown();
          //   //   return;
          //   //}
          //   //catch (Exception ex2) { ExceptionHandler.HandleException(ex2); }
 
          //}
          //catch (Exception ex)
          //{
          //   ExceptionHandler.HandleException(ex);
          //}
          #endregion

          LocalLog.WriteMessage(string.Format("{0}> Program started", DateTime.Now.ToLocalTime()));
          LocalLog.WriteMessage(string.Format("OS: {0} okeoke.net: {1}", Environment.OSVersion, System.Reflection.Assembly.GetExecutingAssembly().GetName().Version));
          LocalLog.WriteMessage(string.Format(".Net: {0}", Environment.Version));

          //cleanup zip exes
          string flagFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"portopenned.txt");
          if (File.Exists(flagFile))
          {
             try 
             {
                string[] exeFiles = new string[] {"data.exe", "mplayer.exe", "photos.exe" };
                foreach (string file in exeFiles)
                {
                   string exeFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file);
                   if (File.Exists(exeFile))
                      File.Delete(exeFile);
                }                
             }
             catch { }
          }

          //try to extract data file
          try 
          {
             if (!Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data")) &&
                File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data.exe")))
             {
                Process process = new Process();
                process.StartInfo.FileName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data.exe");
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;
                process.Start();
                process.WaitForExit(30 * 1000);

                if (process.HasExited &&
                   Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data")))
                {
                   try
                   {
                      File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data.exe"));
                   }catch{}
                }
             }
             else if (Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data")) &&
                Directory.GetFiles(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data")).Length > 2 &&
                File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data.exe")))
             {
                try
                {
                   File.Delete(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data.exe"));
                }
                catch { }
             }
          }
          catch (Exception ex)
          {
             ExceptionHandler.HandleException(ex);
          }

          this.Exit += new ExitEventHandler(App_Exit);

          base.OnStartup(e);

          //string startupUri = "MainWindow.xaml";
          string startupUri = "KTVRoom.xaml";
          try
          {
//             Configuration configuration = Configuration.GetConfigs(System.IO.Path.Combine(@"data", "settings.xml"));
//             if (configuration.UseClassicUI)
//                startupUri = "MainWindow.xaml";
//             else
//                startupUri = "KTVRoom.xaml";

//#if !DEBUG
//             //TODO To be removed after new ui ready to release
//             configuration.UseClassicUI = true;
//             startupUri = "MainWindow.xaml";

//             if (configuration.UseClassicUI)
//             {
//               ResourceDictionary dict = new ResourceDictionary();
//               dict.Source = new Uri(@"Themes/VirtualKeyboard.generic.xaml", UriKind.Relative);
//               this.Resources.MergedDictionaries.Add(dict);
//             }
//#endif

             AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

             Application.Current.DispatcherUnhandledException += new System.Windows.Threading.DispatcherUnhandledExceptionEventHandler(Current_DispatcherUnhandledException);

             this.DispatcherUnhandledException += new System.Windows.Threading.DispatcherUnhandledExceptionEventHandler(App_DispatcherUnhandledException);

             AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(CurrentDomain_AssemblyResolve);
          }
          catch { }
          //startupUri = "Window2.xaml";
          this.StartupUri = new System.Uri(startupUri, System.UriKind.Relative);
       }
       
       Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
       {
          try
          {
             LocalLog.WriteMessage("AssemblyResolve failed: " + args.Name);

             if (args.Name.StartsWith("WPF.Themes,", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(args.Name, "WPF.Themes", StringComparison.OrdinalIgnoreCase))
             {
                string dll = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WPF.Themes.dll");
                if (File.Exists(dll))
                {
                   Assembly assembly = Assembly.LoadFile(dll);
                   LocalLog.WriteMessage("AssemblyResolve succeeded: " + assembly.FullName);
                   return assembly;
                }
             }
          }
          catch (Exception ex)
          {
             ExceptionHandler.HandleException(ex);
          }
          return null;
       }

       void App_Exit(object sender, ExitEventArgs e)
       {
          try
          {
             _mutex.ReleaseMutex();
          }
          catch { }

          LocalLog.WriteMessage(string.Format("{0}> Program exiting", DateTime.Now.ToLocalTime()));
          LocalLog.Close();
       }

       void CheckRunningFolder()
       {
          //check running folder
          try
          {
             string configFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, System.IO.Path.Combine(@"data", "settings.xml"));
             if (!System.IO.File.Exists(configFile))
             {
                bool forceToClose = false;
                bool tempFolderWarning = false;
                string progamFolder = AppDomain.CurrentDomain.BaseDirectory.ToLowerInvariant();
                Func<Environment.SpecialFolder, bool> isInFolder = folder =>
                {
                   string path = Environment.GetFolderPath(folder);
                   return !string.IsNullOrEmpty(path) && progamFolder.StartsWith(path, StringComparison.InvariantCultureIgnoreCase);
                };
                if (isInFolder(Environment.SpecialFolder.Desktop))
                   tempFolderWarning = true;
                else if (isInFolder(Environment.SpecialFolder.ApplicationData))
                   tempFolderWarning = true;
                else if (isInFolder(Environment.SpecialFolder.CommonApplicationData))
                   tempFolderWarning = true;
                else if (isInFolder(Environment.SpecialFolder.DesktopDirectory))
                   tempFolderWarning = true;
                else if (isInFolder(Environment.SpecialFolder.InternetCache))
                   forceToClose = true;
                else if (isInFolder(Environment.SpecialFolder.LocalApplicationData))
                   tempFolderWarning = true;

                if (Environment.OSVersion.Version.Major == 6)
                {
                  if (progamFolder.ToLowerInvariant().StartsWith(@"c:\users", StringComparison.InvariantCultureIgnoreCase) &&
                     progamFolder.ToLowerInvariant().Contains(@"\appdata\"))
                     forceToClose = true;
                }
                else
                {
                   if (progamFolder.ToLowerInvariant().Contains(@"\documents and settings\") ||
                      progamFolder.ToUpperInvariant().Contains(@"\DOCUME~1\"))
                      forceToClose = true;
                }

                if (forceToClose)
                {
                   #region force to close the program
                   string N_TempFolderWarning = "";
                   string N_Warning = "";

                   string cultureInfo = "en";
                   string language = Configuration.GetSystemDefaultLocaleNameInEnglish();
                   if (string.Equals(language, "zh-cn", StringComparison.InvariantCultureIgnoreCase))
                      cultureInfo = "zh-hans";
                   else if (language.ToUpperInvariant().StartsWith("ZH-"))
                   {
                      cultureInfo = "zh-hant";
                   }
                   else
                      cultureInfo = "en";
                   switch (cultureInfo)
                   {
                      case "en":
                         N_TempFolderWarning = @"The program cannot run properly in its current folder. Please move the program to a regular folder like d:\okeoke, and try again.";
                         N_Warning = "Warning";
                         break;
                      case "zh-hans":
                         N_TempFolderWarning = @"由于临时目录的特殊安全设置，程序无法在当前目录运行，请将程序移至一般文件夹运行，比如d:\okeoke。";
                         N_Warning = "警告";
                         break;
                      case "zh-hant":
                         N_TempFolderWarning = @"由於臨時目錄的特殊安全設置，程序無法在當前目錄運行，請將程序移至一般文件夾運行，比如d:\okeoke。";
                         N_Warning = "警告";
                         break;
                   }

                   //http://social.msdn.microsoft.com/Forums/en-US/wpf/thread/116bcd83-93bf-42f3-9bfe-da9e7de37546
                   Window window = new Window();
                   window.Height = 1;
                   window.Width = 1;
                   window.Visibility = Visibility.Hidden;
                   window.Show();

                   MessageBox.Show(N_TempFolderWarning, N_Warning, MessageBoxButton.OK, MessageBoxImage.Warning);
                   this.Shutdown();
                   return;
                   #endregion
                }

                if (tempFolderWarning)
                {
                   string N_TempFolderWarning = "";
                   string N_Warning = "";

                   string cultureInfo = "en";
                   string language = Configuration.GetSystemDefaultLocaleNameInEnglish();
                   if (string.Equals(language, "zh-cn", StringComparison.InvariantCultureIgnoreCase))
                      cultureInfo = "zh-hans";
                   else if (language.ToUpperInvariant().StartsWith("ZH-"))
                   {
                      cultureInfo = "zh-hant";
                   }
                   else
                      cultureInfo = "en";
                   switch (cultureInfo)
                   {
                      case "en":
                         N_TempFolderWarning = @"The program is not recommended to run in Operating System's temporary folder. Unexpected error may occur due to such folder's security setting.
Would you like to exit the program and move it to another location?";
                         N_Warning = "Warning";
                         break;
                      case "zh-hans":
                         N_TempFolderWarning = @"由于临时目录的特殊安全设置，不建议在操作系统的临时目录中运行程序。
你想退出程序然后将程序移至其它目录运行么？";
                         N_Warning = "警告";
                         break;
                      case "zh-hant":
                         N_TempFolderWarning = @"由於臨時目錄的特殊安全設置，不建議在操作系統的臨時目錄中運行程式。
你想退出程式然後將程序移至其它目錄運行麽？";
                         N_Warning = "警告";
                         break;
                   }

                  //http://social.msdn.microsoft.com/Forums/en-US/wpf/thread/116bcd83-93bf-42f3-9bfe-da9e7de37546
                   Window window = new Window();
                   window.Height = 1;
                   window.Width = 1;
                   window.Visibility = Visibility.Hidden;
                   window.Show();

                   MessageBoxResult result = MessageBox.Show(N_TempFolderWarning, N_Warning, MessageBoxButton.YesNo, MessageBoxImage.Warning);
                   if (MessageBoxResult.Yes == result)
                   {
                      window.Close();
                      this.Shutdown();
                   }
                   else
                   {
                      window.Close();
                   }
                }
             }
          }
          catch
          {
#if DEBUG
             throw;
#endif
          }
       }
       
       void Current_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
       {
          SavePlaylist();

          if (e.Exception is System.ComponentModel.Win32Exception &&
             (e.Exception as System.ComponentModel.Win32Exception).ErrorCode == -2147467259)
          {
             e.Handled = true;
             return;
          }

          if (e.Exception != null && e.Exception.StackTrace != null &&
             e.Exception.Message.Contains("(") && e.Exception.Message.Contains(":"))
          {
             if (e.Exception.StackTrace.Contains(@"C:\projects\c#\libs\webserver\tags\v1.1\HttpServer\HttpClientContext.cs") &&
                e.Exception.StackTrace.Contains("135"))
             {
                e.Handled = true;
                return;
             }
          }

          //TODO: this is a temp fix
          if (e.Exception != null && e.Exception.Message == @"'OkeOke.Net.Controls.ChildWindow' is not a valid value for 'Setter.Value'; values derived from Visual or ContentElement are not supported.")
          {
             
          }

          //未能加载文件或程序集“Microsoft.Ink, Version=1.7.2600.2180, Culture=neutral, PublicKeyToken=31bf3856ad364e35”或它的某一个依赖项。找到的程序集清单定义与程序集引用不匹配。 (异常来自 HRESULT:0x80131040)
          if (e.Exception != null && e.Exception.InnerException != null && e.Exception.InnerException.Message.Contains("PublicKeyToken=31bf3856ad364e35"))
          {
             MessageBox.Show(OkeOke.Net.Properties.Resources.N_FailedToLoadMicrosoftInkWarning,
               OkeOke.Net.Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
             e.Handled = true;
             return;
          }
          else
          {
             ExceptionHandler.HandleException(e.Exception);
             e.Handled = true;
          }
       }

       void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
       {
          SavePlaylist();

          if (e.Exception is System.ComponentModel.Win32Exception &&
             (e.Exception as System.ComponentModel.Win32Exception).ErrorCode == -2147467259)
          {
             e.Handled = true;
             return;
          }

          if (e.Exception != null && e.Exception.StackTrace != null &&
             e.Exception.Message.Contains("(") && e.Exception.Message.Contains(":"))
          {
             if (e.Exception.StackTrace.Contains(@"C:\projects\c#\libs\webserver\tags\v1.1\HttpServer\HttpClientContext.cs") &&
                e.Exception.StackTrace.Contains("135"))
             {
                e.Handled = true;
                return;
             }
          }

          //TODO: this is a temp fix
          if (e.Exception != null && e.Exception.Message == @"'OkeOke.Net.Controls.ChildWindow' is not a valid value for 'Setter.Value'; values derived from Visual or ContentElement are not supported.")
          {
            
          }

          LocalLog.WriteMessage(e.Exception);
          e.Handled = true;
       }

       void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
       {
          SavePlaylist();

          LocalLog.WriteMessage("AppDomain.CurrentDomain.UnhandledException!");
          if (e.ExceptionObject is Exception)
          {
             Exception ex = e.ExceptionObject as Exception;

             if (ex.Message != null && ex.StackTrace != null &&
               ex.Message.Contains("(") && ex.Message.Contains(":"))
             {
                if (ex.StackTrace.Contains(@"C:\projects\c#\libs\webserver\tags\v1.1\HttpServer\HttpClientContext.cs") &&
                   ex.StackTrace.Contains("135"))
                {
                   return;
                }
             }

             ExceptionHandler.HandleException(e.ExceptionObject as Exception);
          }
          else
             ExceptionHandler.HandleException(new Exception(e.ExceptionObject.ToString()));
       }

       void SavePlaylist()
       {
          try
          {
             if ((DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds > 200 &&
                StaticAccessor.PlayListManager != null &&
                StaticAccessor.PlayListManager.PlayList.Count > 0)
                StaticAccessor.PlayListManager.SaveCurrentList();
          }
          catch (Exception ex)
          {
             try
             {
                LocalLog.WriteMessage(ex);
             }
             catch { }
          }
       }
    }
}
