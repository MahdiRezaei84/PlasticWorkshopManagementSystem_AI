using System.Globalization;
using System.Text;

namespace _0_Framework.Application
{
    public static class PersianDate
    {
        private static readonly PersianCalendar _calendar = new PersianCalendar();

        private static readonly string[] _monthNames =
        {
            "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
            "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
        };

        // Indexed by DayOfWeek (Sunday = 0).
        private static readonly string[] _weekdayNames =
        {
            "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه"
        };

        #region to persian string
        public static string ToPersianString(DateTime date)
        {
            var year = _calendar.GetYear(date).ToString("0000", CultureInfo.InvariantCulture);
            var month = _calendar.GetMonth(date).ToString("00", CultureInfo.InvariantCulture);
            var day = _calendar.GetDayOfMonth(date).ToString("00", CultureInfo.InvariantCulture);

            return ToPersianDigits(year + "/" + month + "/" + day);
        }
        #endregion

        #region to long persian string
        public static string ToLongPersianString(DateTime date)
        {
            var weekday = _weekdayNames[(int)_calendar.GetDayOfWeek(date)];
            var day = _calendar.GetDayOfMonth(date).ToString(CultureInfo.InvariantCulture);
            var month = _monthNames[_calendar.GetMonth(date) - 1];
            var year = _calendar.GetYear(date).ToString(CultureInfo.InvariantCulture);

            return ToPersianDigits(weekday + " " + day + " " + month + " " + year);
        }
        #endregion

        #region start of year
        // 1 Farvardin of the Persian year the date is in, e.g. for "this year" filters.
        public static DateTime StartOfYear(DateTime date)
        {
            return ToGregorian(_calendar.GetYear(date), 1, 1);
        }
        #endregion

        #region start of month
        // The 1st of the Persian month the date is in, e.g. for "this month" totals.
        public static DateTime StartOfMonth(DateTime date)
        {
            return ToGregorian(_calendar.GetYear(date), _calendar.GetMonth(date), 1);
        }
        #endregion

        #region to gregorian
        public static DateTime ToGregorian(int year, int month, int day)
        {
            return _calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
        }
        #endregion

        #region to persian digits
        private static string ToPersianDigits(string text)
        {
            var builder = new StringBuilder(text.Length);

            foreach (var character in text)
            {
                if (char.IsAsciiDigit(character))
                    builder.Append((char)('۰' + (character - '0')));
                else
                    builder.Append(character);
            }

            return builder.ToString();
        }
        #endregion
    }
}
