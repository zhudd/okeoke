using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;

namespace OkeOke.Net.Converters
{
    public static class ConvertersHolder
    {
        public static readonly SingerNameConverter SingerNameConverter = new SingerNameConverter();
        public static readonly SingerTypeConverter SingerTypeConverter = new SingerTypeConverter();
        public static readonly KTVTypeConverter KTVTypeConverter = new KTVTypeConverter();
        public static readonly OkerNameConverter OkerNameConverter = new OkerNameConverter();
        public static readonly OkerNameStringConverter OkerNameStringConverter = new OkerNameStringConverter();
        public static readonly PlayItemIndexConverter PlayItemIndexConverter = new PlayItemIndexConverter();
        public static readonly PlayItemSingerConverter PlayItemSingerConverter = new PlayItemSingerConverter();
        public static readonly KTVID2KTVConverter KTVID2KTVConverter = new KTVID2KTVConverter();
        public static readonly TagNameConverter TagNameConverter = new TagNameConverter();
        public static readonly MyPerformNameConverter MyPerformNameConverter = new MyPerformNameConverter();
        public static readonly MediaClipNameConverter MediaClipNameConverter = new MediaClipNameConverter();
        public static readonly AudioIDConverter AudioIDConverter = new AudioIDConverter();
        public static readonly CultureNameConverter CultureNameConverter = new CultureNameConverter();
        public static readonly LanguageNameConverter LanguageNameConverter = new LanguageNameConverter();
        public static readonly TagTypeConverter TagTypeConverter = new TagTypeConverter();
        public static readonly LocalizedTagNameConverter LocalizedTagNameConverter = new LocalizedTagNameConverter();
        public static readonly AutoMaxPlayerConverter AutoMaxPlayerConverter = new AutoMaxPlayerConverter();
        public static readonly PlayItemKTVNameConverter PlayItemKTVNameConverter = new PlayItemKTVNameConverter();
        public static readonly PlayItemLengthConverter PlayItemLengthConverter = new PlayItemLengthConverter();
        public static readonly PlayItemOkerConverter PlayItemOkerConverter = new PlayItemOkerConverter();
        public static readonly MyPerformOriginalSingerConverter MyPerformOriginalSingerConverter = new MyPerformOriginalSingerConverter();
        public static readonly MyPerformSongNameConverter MyPerformSongNameConverter = new MyPerformSongNameConverter();
        public static readonly KTVID2SongNameConverter KTVID2SongNameConverter = new KTVID2SongNameConverter();
        public static readonly OkerID2OkerConverter OkerID2OkerConverter = new OkerID2OkerConverter();
        public static readonly UploadStatusConverter UploadStatusConverter = new UploadStatusConverter();
        public static readonly ModulationConverter ModulationConverter = new ModulationConverter();
        public static readonly QuickSearchOptionConverter QuickSearchOptionConverter = new QuickSearchOptionConverter();
        public static readonly DateTimeToDateConverter DateTimeToDateConverter = new DateTimeToDateConverter();
        public static readonly ChineseNameConverter ChineseNameConverter = new ChineseNameConverter();
        public static readonly UpdatedItemConverter UpdatedItemConverter = new UpdatedItemConverter();
        public static readonly ListViewRowBackgroundConverter ListViewRowBackgroundConverter = new ListViewRowBackgroundConverter();
        public static readonly KTVTypeInMasterDBConverter KTVTypeInMasterDBConverter = new KTVTypeInMasterDBConverter();
        public static readonly SingerNameInMasterDBConverter SingerNameInMasterDBConverter = new SingerNameInMasterDBConverter();
        public static readonly PopupVisibilityConverter PopupVisibilityConverter = new PopupVisibilityConverter();
        public static readonly NumericTruncateConverter NumericTruncateConverter = new NumericTruncateConverter();
        public static readonly DurationConverter DurationConverter = new DurationConverter();

        public static PlayListManager PlayListManager
        {
            set
            {
                PlayItemIndexConverter.PlayListManager = value;
            }
        }
    }
}
