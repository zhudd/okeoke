using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;

namespace OkeOke.Net.Utilities
{
    class SystemValidator
    {
        public static bool CheckDotNet()
        {
            //try
            //{
            //    Assembly assembly = Assembly.LoadWithPartialName("System.Data.Linq");
            //    if (assembly == null)
            //        return false;
            //}
            //catch
            //{
            //    return false;
            //}

            //return true;

           return true;
        }

        public static bool CheckSQLce()
        {
            //try
            //{
            //    Assembly assembly = Assembly.LoadWithPartialName("System.Data.SQLServerCe");
            //    if (assembly == null)
            //        return false;

            //    if (assembly.GetName().Version < new Version(3, 5, 0))
            //        return false;
            //}
            //catch
            //{
            //    return false;
            //}

            return true;
        }
    }
}
