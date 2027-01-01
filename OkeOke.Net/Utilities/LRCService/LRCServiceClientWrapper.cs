using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;

namespace OkeOke.Net
{
   class LRCServiceClientWrapper
   {
      static LRCServiceAccessor _serviceAccessor;

      static public bool Initialize(out string errorMessage)
      {
         errorMessage = null;

         if (_serviceAccessor != null)
            return true;

         try
         {
            _serviceAccessor = new LRCServiceAccessor();

            if (_serviceAccessor != null &&
            _serviceAccessor.GetService() != null)
            {
               return true;
            }
            else
            {
               errorMessage = "Client not ready...";
               _serviceAccessor = null;
               return false;
            }
         }
         catch (Exception ex)
         {
            _serviceAccessor = null;
            errorMessage = ex.Message;
            return false;
         }
      }

      static public LRCSearchResults GetSongs(out string error, string[] filters, int startIndex)
      {
         error = null;
         try
         {
            ILRCService service = _serviceAccessor.GetService();
            return service.GetSongs(filters, startIndex);
         }
         catch (Exception ex)
         {
            error = ex.Message;
            LocalLog.WriteMessage(ex);
         }
         return null;
      }

      static public string GetLRC(out string error, string songName, string singerName)
      {
         error = null;

         if (string.IsNullOrEmpty(songName) ||
            string.IsNullOrEmpty(singerName))
            return null;
         
         try
         {
            if (!Initialize(out error))
               return null;            

            if (songName.HasChineseChar())
               songName = songName.ToSimplifiedChinese();

            if (singerName.HasChineseChar())
               singerName = singerName.ToSimplifiedChinese();

            ILRCService service = _serviceAccessor.GetService();
            string lrc = service.GetLRC(out error, songName, singerName);
            if (string.IsNullOrEmpty(lrc) && error == null)
               lrc = service.GetLRC(out error, songName, null);

            return lrc;
         }
         catch (Exception ex)
         {
            error = ex.Message;
            LocalLog.WriteMessage(ex);
         }
         return null;
      }

      static public void ShowLRCInPlayer(string songName, string singerName)
      {
         string error;
         
         string lrc = GetLRC(out error, songName, singerName);
         if (!string.IsNullOrEmpty(lrc))
         {
            StaticAccessor.Player.ShowLRC(lrc);
         }
      }
   }
}
