using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common.Data;

namespace OkeOke.Common
{
   public static class KTVExtentions
   {
      public static bool EqualsInChinese(this KTV ktv, KTV objB)
      {
         try
         {
            if (ktv.AidAcc != objB.AidAcc)
               return false;

            if (ktv.AidOrg != objB.AidOrg)
               return false;

            if (ktv.AudioTrackNum != objB.AudioTrackNum)
               return false;

            //ignore codec as it's changed after version 1.6.2, used to be ID_Dumxer
            //if (!string.Equals(ktv.Codec, objB.Codec))
            //   return false;

            if (ktv.Height != objB.Height)
               return false;

            if (ktv.ID != objB.ID)
               return false;

            if (ktv.Language != objB.Language)
               return false;

            if (ktv.Length != objB.Length)
               return false;

            if (ktv.SingerID != objB.SingerID)
               return false;

            if (!string.Equals(ktv.SongAcronym, objB.SongAcronym, StringComparison.InvariantCultureIgnoreCase))
               return false;

            if (!ktv.SongName.EqualsInChinese(objB.SongName))
               return false;

            if (ktv.Type != objB.Type)
               return false;

            if (ktv.Width != objB.Width)
               return false;

            if (ktv.FPS != objB.FPS)
               return false;

            //if (ktv.AudioTracks != objB.AudioTracks)
            //   return false;

            return true;
         }
         catch { }

         return false;
      }

      public static void UpdateBy(this KTV k1, KTV k2)
      {
         k1.SongName = k2.SongName;
         k1.SongAcronym = k2.SongAcronym;
         k1.SingerID = k2.SingerID;
         k1.Type = k2.Type;
         k1.Language = k2.Language;
         k1.Length = k2.Length;
         k1.Width = k2.Width;
         k1.Height = k2.Height;
         k1.AudioTrackNum = k2.AudioTrackNum;
         k1.AidAcc = k2.AidAcc;
         k1.AidOrg = k2.AidOrg;
         k1.AudioDelay = k2.AudioDelay;
         k1.FPS = k2.FPS;
         k1.Version = k2.Version;
         k1.AudioTracks = k2.AudioTracks;
      }

      /// <summary>
      /// used to prevent error ForeignKeyReferenceAlreadyHasValueException in linq to sql
      /// </summary>
      /// <param name="k1"></param>
      /// <param name="k2"></param>
      /// <param name="singer"></param>
      /// <param name="type"></param>
      public static void UpdateBy(this KTV k1, KTV k2, Singer singer, KTVType type)
      {
         k1.SongName = k2.SongName;
         k1.SongAcronym = k2.SongAcronym;
         k1.Singer = singer;
         k1.KTVType = type;
         k1.Language = k2.Language;
         k1.Length = k2.Length;
         k1.Width = k2.Width;
         k1.Height = k2.Height;
         k1.AudioTrackNum = k2.AudioTrackNum;
         k1.AidAcc = k2.AidAcc;
         k1.AidOrg = k2.AidOrg;
         k1.AudioDelay = k2.AudioDelay;
         k1.FPS = k2.FPS;
         k1.Version = k2.Version;
         k1.AudioTracks = k2.AudioTracks;
      }

      public static void ConvertToSimplifiedChinese(this KTV ktv)
      {
         ktv.SongName = ktv.SongName.ToSimplifiedChinese();         
      }

      public static bool CanPlay(this KTV ktv)
      {
         if ((ktv.Width.HasValue &&
                 ktv.Height.HasValue &&
                 ktv.Width.Value > 0 &&
                 ktv.Height.Value > 0) ||
                 (ktv.Length.HasValue &&
                 ktv.Length.Value > 0))
            return true;

         return false;
      }

      public static bool CanPlay(this KTVContract ktv)
      {
         if ((ktv.Width.HasValue &&
                 ktv.Height.HasValue &&
                 ktv.Width.Value > 0 &&
                 ktv.Height.Value > 0) ||
                 (ktv.Length.HasValue &&
                 ktv.Length.Value > 0))
            return true;

         return false;
      }
   }
}
