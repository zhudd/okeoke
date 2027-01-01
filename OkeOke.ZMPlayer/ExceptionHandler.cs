using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace OkeOke.ZMPlayer
{
    public class ExceptionHandler
    {
        public static void HandleException(Exception ex)
        {
            string st1 = ex.StackTrace;
            bool hasInner = false;
            while (ex.InnerException != null)
            {
                hasInner = true;
                ex = ex.InnerException;
            }
            MessageBox.Show(ex.Message + "\n" + (hasInner ? ex.StackTrace + "\n" : "") + st1);
            LocalLog.WriteMessage(ex);
        }
    }
}
