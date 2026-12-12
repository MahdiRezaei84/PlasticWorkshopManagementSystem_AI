using System.Globalization;
using System.Text;

namespace Workshop.Application.Common;

/// <summary>
/// Dates are stored in the Gregorian calendar and displayed in the Solar Hijri (Persian) calendar.
/// </summary>
public static class PersianDate
{
    private const char LatinZero = '0';
    private const char PersianZero = '\u06F0';
    private const char Separator = '/';

    private static readonly PersianCalendar Calendar = new();

    private static readonly string[] MonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    // Indexed by DayOfWeek (Sunday = 0).
    private static readonly string[] WeekdayNames =
    [
        "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه",
    ];

    /// <summary>Formats a Gregorian date as a Solar Hijri date with Persian digits, e.g. ۱۴۰۳/۰۱/۰۱.</summary>
    public static string ToPersianString(DateTime date)
    {
        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"{Calendar.GetYear(date):0000}{Separator}{Calendar.GetMonth(date):00}{Separator}{Calendar.GetDayOfMonth(date):00}");

        return ToPersianDigits(text);
    }

    /// <summary>Formats a Gregorian date as a long Solar Hijri date, e.g. شنبه ۲۱ آذر ۱۴۰۵.</summary>
    public static string ToLongPersianString(DateTime date)
    {
        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"{WeekdayNames[(int)Calendar.GetDayOfWeek(date)]} {Calendar.GetDayOfMonth(date)} {MonthNames[Calendar.GetMonth(date) - 1]} {Calendar.GetYear(date)}");

        return ToPersianDigits(text);
    }

    /// <summary>Converts a Solar Hijri date to the Gregorian date at midnight.</summary>
    public static DateTime ToGregorian(int year, int month, int day) =>
        Calendar.ToDateTime(year, month, day, 0, 0, 0, 0);

    private static string ToPersianDigits(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            builder.Append(char.IsAsciiDigit(character) ? (char)(PersianZero + (character - LatinZero)) : character);
        }

        return builder.ToString();
    }
}
