using System.Globalization;

namespace Workshop.Web.Services
{
    // The culture given to MudBlazor's date picker so it shows the Solar Hijri calendar (PRD §11.8):
    // Persian month names, the week starting on Saturday and one-letter weekday headers.
    // It is built once and made read-only, because every picker shares the same instance.
    public static class PersianCulture
    {
        private const string CultureName = "fa-IR";
        private const string DateFormat = "yyyy/MM/dd";

        // Indexed by DayOfWeek (Sunday = 0): یکشنبه، دوشنبه، ...، شنبه.
        private static readonly string[] _shortDayNames = { "ی", "د", "س", "چ", "پ", "ج", "ش" };

        public static readonly CultureInfo Culture = Create();

        private static CultureInfo Create()
        {
            var culture = new CultureInfo(CultureName);
            var format = culture.DateTimeFormat;

            format.Calendar = new PersianCalendar();
            format.FirstDayOfWeek = DayOfWeek.Saturday;
            format.ShortDatePattern = DateFormat;
            format.AbbreviatedDayNames = _shortDayNames;
            format.ShortestDayNames = _shortDayNames;

            return CultureInfo.ReadOnly(culture);
        }
    }
}
