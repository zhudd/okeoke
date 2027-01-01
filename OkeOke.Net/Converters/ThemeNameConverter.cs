using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Data;
using OkeOke.Common;
using OkeOke.Common.Data;

namespace OkeOke.Net.Converters
{
   [ValueConversion(typeof(string), typeof(string))]
   public class ThemeNameConverter : IValueConverter
   {
      static public ThemeNameConverter Instance
      {
         get
         {
            if (_instance == null)
               _instance = new ThemeNameConverter();
            return _instance;
         }
      }
      static private ThemeNameConverter _instance;

      public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return null;

         //"BlueDefault",
         //     "ExpressionDark", 
         //     //"ExpressionLight", 
         //     "RainierOrange", "RainierPurple", "RainierRadialBlue", 
         //     "ShinyBlue", "ShinyRed", 
         //     "ShinyDarkTeal", "ShinyDarkGreen", "ShinyDarkPurple",
         //     //"DavesGlossyControls", 
         //     "WhistlerBlue", 
         //     "BureauBlack", "BureauBlue", 
         //     "BubbleCreme", 
         //     "TwilightBlue",
         //     //"UXMusingsRed", "UXMusingsGreen", 
         //     "UXMusingsRoughRed", "UXMusingsRoughGreen", 
         //     "UXMusingsBubblyBlue"

         string localizedName = "ExpressBlack";
         switch (value.ToString())
         {
            case "BlueDefault":
               localizedName = Properties.Resources.N_ThemeBlueDefault;
               break;
            case "ExpressionDark":
               localizedName = Properties.Resources.N_ThemeExpressionDark;
               break;
            case "RainierOrange":
               localizedName = Properties.Resources.N_ThemeRainierOrange;
               break;
            case "RainierPurple":
               localizedName = Properties.Resources.N_ThemeRainierPurple;
               break;
            case "RainierRadialBlue":
               localizedName = Properties.Resources.N_ThemeRainierRadialBlue;
               break;
            case "ShinyBlue":
               localizedName = Properties.Resources.N_ThemeShinyBlue;
               break;
            case "ShinyRed":
               localizedName = Properties.Resources.N_ThemeShinyRed;
               break;
            case "ShinyDarkTeal":
               localizedName = Properties.Resources.N_ThemeShinyDarkTeal;
               break;
            case "ShinyDarkGreen":
               localizedName = Properties.Resources.N_ThemeShinyDarkGreen;
               break;
            case "ShinyDarkPurple":
               localizedName = Properties.Resources.N_ThemeShinyDarkPurple;
               break;
            case "WhistlerBlue":
               localizedName = Properties.Resources.N_ThemeWhistlerBlue;
               break;
            case "BureauBlack":
               localizedName = Properties.Resources.N_ThemeBureauBlack;
               break;
            case "BureauBlue":
               localizedName = Properties.Resources.N_ThemeBureauBlue;
               break;
            case "BubbleCreme":
               localizedName = Properties.Resources.N_ThemeBubbleCreme;
               break;
            case "TwilightBlue":
               localizedName = Properties.Resources.N_ThemeTwilightBlue;
               break;
            case "UXMusingsRoughRed":
               localizedName = Properties.Resources.N_ThemeUXMusingsRoughRed;
               break;
            case "UXMusingsRoughGreen":
               localizedName = Properties.Resources.N_ThemeUXMusingsRoughGreen;
               break;
            case "UXMusingsBubblyBlue":
               localizedName = Properties.Resources.N_ThemeUXMusingsBubblyBlue;
               break;
            default:
               localizedName = Properties.Resources.N_ThemeExpressionDark;
               break;
         }

         return localizedName;
      }

      public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      {
         if (value == null)
            return "ExpressBlack";

         //"BlueDefault",
         //     "ExpressionDark", 
         //     //"ExpressionLight", 
         //     "RainierOrange", "RainierPurple", "RainierRadialBlue", 
         //     "ShinyBlue", "ShinyRed", 
         //     "ShinyDarkTeal", "ShinyDarkGreen", "ShinyDarkPurple",
         //     //"DavesGlossyControls", 
         //     "WhistlerBlue", 
         //     "BureauBlack", "BureauBlue", 
         //     "BubbleCreme", 
         //     "TwilightBlue",
         //     //"UXMusingsRed", "UXMusingsGreen", 
         //     "UXMusingsRoughRed", "UXMusingsRoughGreen", 
         //     "UXMusingsBubblyBlue"

         string themeName;
         string localizedName = value.ToString();
         if (localizedName == Properties.Resources.N_ThemeBlueDefault)
         { themeName = "BlueDefault"; }
         else if (localizedName == Properties.Resources.N_ThemeExpressionDark)
         { themeName = "ExpressionDark"; }
         else if (localizedName == Properties.Resources.N_ThemeRainierOrange)
         { themeName = "RainierOrange"; }
         else if (localizedName == Properties.Resources.N_ThemeRainierPurple)
         { themeName = "RainierPurple"; }
         else if (localizedName == Properties.Resources.N_ThemeRainierRadialBlue)
         { themeName = "RainierRadialBlue"; }
         else if (localizedName == Properties.Resources.N_ThemeShinyBlue)
         { themeName = "ShinyBlue"; }
         else if (localizedName == Properties.Resources.N_ThemeShinyRed)
         { themeName = "ShinyRed"; }
         else if (localizedName == Properties.Resources.N_ThemeShinyDarkTeal)
         { themeName = "ShinyDarkTeal"; }
         else if (localizedName == Properties.Resources.N_ThemeShinyDarkGreen)
         { themeName = "ShinyDarkGreen"; }
         else if (localizedName == Properties.Resources.N_ThemeShinyDarkPurple)
         { themeName = "ShinyDarkPurple"; }
         else if (localizedName == Properties.Resources.N_ThemeWhistlerBlue)
         { themeName = "WhistlerBlue"; }
         else if (localizedName == Properties.Resources.N_ThemeBureauBlack)
         { themeName = "BureauBlack"; }
         else if (localizedName == Properties.Resources.N_ThemeBureauBlue)
         { themeName = "BureauBlue"; }
         else if (localizedName == Properties.Resources.N_ThemeBubbleCreme)
         { themeName = "BubbleCreme"; }
         else if (localizedName == Properties.Resources.N_ThemeTwilightBlue)
         { themeName = "TwilightBlue"; }
         else if (localizedName == Properties.Resources.N_ThemeUXMusingsRoughRed)
         { themeName = "UXMusingsRoughRed"; }
         else if (localizedName == Properties.Resources.N_ThemeUXMusingsRoughGreen)
         { themeName = "UXMusingsRoughGreen"; }
         else if (localizedName == Properties.Resources.N_ThemeUXMusingsBubblyBlue)
         { themeName = "UXMusingsBubblyBlue"; } 
         else
         { themeName = "ExpressBlack"; }

         return themeName;
      }
   }
}
