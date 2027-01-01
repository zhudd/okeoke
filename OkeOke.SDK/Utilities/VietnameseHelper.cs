using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.International.Converters.PinYinConverter;

namespace OkeOke.SDK
{
    public class VietnameseHelper
    {
       readonly static HashSet<string> _toneMarks = new HashSet<string>(new List<string> { "5", "6", "7", "8", "9" });
       readonly static new Dictionary<string, List<string>> _toneMap;

       static VietnameseHelper()
       {
          //https://en.wikipedia.org/wiki/Vietnamese_alphabet
          //http://www.ntnu.edu.tw/tcsl/Teaching-Resources/pin-yin-contrast-3.htm
          _toneMap = new Dictionary<string, List<string>>();
          _toneMap.Add("A", new List<string> { "À", "Ả", "Ã", "Á", "Ạ"});
          _toneMap.Add("Ă", new List<string> { "Ằ", "Ẳ", "Ẵ", "Ắ", "Ặ" });
          _toneMap.Add("Â", new List<string> { "Ầ", "Ẩ", "Ẫ", "Ấ", "Ậ" });
          _toneMap.Add("E", new List<string> { "È", "Ẻ", "Ẽ", "É", "Ẹ" });
          _toneMap.Add("Ê", new List<string> { "Ề", "Ể", "Ễ", "Ế", "Ệ" });
          _toneMap.Add("I", new List<string> { "Ì", "Ỉ", "Ĩ", "Í", "Ị" });
          _toneMap.Add("O", new List<string> { "Ò", "Ỏ", "Õ", "Ó", "Ọ" });
          _toneMap.Add("Ô", new List<string> { "Ồ", "Ổ", "Ỗ", "Ố", "Ộ" });
          _toneMap.Add("Ơ", new List<string> { "Ờ", "Ở", "Ỡ", "Ớ", "Ợ" });
          _toneMap.Add("U", new List<string> { "Ù", "Ủ", "Ũ", "Ú", "Ụ" });
          _toneMap.Add("Ư", new List<string> { "Ừ", "Ử", "Ữ", "Ứ", "Ự" });
          _toneMap.Add("Y", new List<string> { "Ỳ", "Ỷ", "Ỹ", "Ý", "Ỵ" });
       }

       public static string GetToneMarkedChar(string letter, string tone)
       {
          // letter is the char to be tone marked
          // tone is the char stands for tone, 5 - 9
          if (!_toneMarks.Contains(tone))
             return null;
          int toneIndex = int.Parse(tone) - 5;
          List<string> charWithToneMark;
          if (_toneMap.TryGetValue(letter, out charWithToneMark))
          {
             return charWithToneMark[toneIndex];
          }
          else
             return null; 
       }
    }

}
