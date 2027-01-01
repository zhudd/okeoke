//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Windows.Data;
//using OkeOke.Common;
//using OkeOke.Common.Data;
//using WPF.Themes;

//namespace OkeOke.Net.Converters
//{
//   public class ThemeConverter : IValueConverter
//    {
//      static string[] Themes = ThemeManager.GetThemes();
//      static public ThemeConverter Instance
//       {
//          get 
//          {
             
//             if (_instance == null)
//                _instance = new ThemeConverter();
//             return _instance;
//          }
//       }
//      static private ThemeConverter _instance;

//        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
//        {
//            string localizedName = null;
//            if (value != null && value is Tag)
//            {
                 
//                }
//                catch
//                {
//                    //Tag ID not existing
//                }
//            }

//            return localizedName;
//        }

//        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
//        {
            
//        }
//    }
//}
