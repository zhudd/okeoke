using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;

namespace OkeOke.Net.ValidationRules
{
    class PlayerLocationRule : ValidationRule
    {
        public override ValidationResult Validate(object value, System.Globalization.CultureInfo cultureInfo)
        {
            if (!(value is string))
            {
                return new ValidationResult(false, null);
            }

            if (System.IO.File.Exists(value as string))
            {
                if (!(value as string).EndsWith(".exe", true, null))
                {
                    return new ValidationResult(false, Properties.Resources.E_PlayerNotExecutable);
                }

                return new ValidationResult(true, null);
            }
            else
            {
                return new ValidationResult(false, Properties.Resources.E_CantFindPlayerInFolder);
            }
        }
    }
}
