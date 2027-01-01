using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;

namespace OkeOke.Net.ValidationRules
{
    class DiskFolderRule : ValidationRule
    {
        public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
        {
            if (!(value is string))
            {
                return new ValidationResult(false, null);
            }

            if (System.IO.Directory.Exists(value as string))
            {
                return new ValidationResult(true, null);
            }
            else
            {
                return new ValidationResult(false, Properties.Resources.E_CantFindFolder);
            }
        }
    }
}
