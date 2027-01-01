using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Controls;
using System.Globalization;

namespace OkeOke.Net.ValidationRules
{
   class DoubleValueRangeRule : ValidationRule
   {
      private double _min;
      private double _max;

      public DoubleValueRangeRule()
      {
      }

      public double Min
      {
         get { return _min; }
         set { _min = value; }
      }

      public double Max
      {
         get { return _max; }
         set { _max = value; }
      }

      public override ValidationResult Validate(object value, CultureInfo cultureInfo)
      {
         double number = 0;

         try
         {
            if (((string)value).Length > 0)
               number = double.Parse((String)value);
         }
         catch (Exception e)
         {
            return new ValidationResult(false, Properties.Resources.E_IllegalCharOrError + e.Message);
         }

         if ((number < Min) || (number > Max))
         {
            return new ValidationResult(false, Properties.Resources.E_EnterNumberInRange + Min + " - " + Max + ".");
         }
         else
         {
            return new ValidationResult(true, null);
         }
      }
   }
}
