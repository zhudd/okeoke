using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using OkeOke.ZMPlayer;
using System.IO;

namespace OkeOke.ZMPlayer
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
 
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.Automatic );
            Application.ThreadException += new System.Threading.ThreadExceptionEventHandler(Application_ThreadException);

            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

            Application.Run(new WinFormMPlayer(true, args));
        }

        static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
           ExceptionHandler.HandleException(e.Exception);
        }

        static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
           if (e.ExceptionObject is Exception)
              ExceptionHandler.HandleException(e.ExceptionObject as Exception);
           else
              ExceptionHandler.HandleException(new Exception(e.ExceptionObject.ToString()));
        }
    }
}
