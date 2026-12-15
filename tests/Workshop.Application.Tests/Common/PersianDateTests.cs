using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    public class PersianDateTests
    {
        [Fact]
        public void ToPersianString_Nowruz1403_UsesPersianDigits()
        {
            // 2024-03-20 = 1403/01/01
            Assert.Equal("\u06F1\u06F4\u06F0\u06F3/\u06F0\u06F1/\u06F0\u06F1", PersianDate.ToPersianString(new DateTime(2024, 3, 20)));
        }

        [Fact]
        public void ToPersianString_IgnoresTimeOfDay()
        {
            // 2025-03-20 23:59 = 1403/12/30 (1403 is a leap year)
            Assert.Equal("\u06F1\u06F4\u06F0\u06F3/\u06F1\u06F2/\u06F3\u06F0", PersianDate.ToPersianString(new DateTime(2025, 3, 20, 23, 59, 0)));
        }

        [Theory]
        [InlineData(1403, 1, 1, 2024, 3, 20)]
        [InlineData(1403, 12, 30, 2025, 3, 20)]
        [InlineData(1404, 1, 1, 2025, 3, 21)]
        [InlineData(1404, 7, 1, 2025, 9, 23)]
        public void ToGregorian_ReturnsGregorianMidnight(int year, int month, int day, int gYear, int gMonth, int gDay)
        {
            Assert.Equal(new DateTime(gYear, gMonth, gDay), PersianDate.ToGregorian(year, month, day));
        }

        [Fact]
        public void StartOfMonth_IsTheFirstDayOfThePersianMonth()
        {
            // 24 Azar 1405 -> 1 Azar 1405 (22 November 2026), at midnight
            Assert.Equal(new DateTime(2026, 11, 22), PersianDate.StartOfMonth(new DateTime(2026, 12, 15, 15, 30, 0)));
        }

        [Fact]
        public void ToGregorian_InvalidDay_Throws()
        {
            // 1404 is not a leap year, so Esfand has 29 days
            Assert.Throws<ArgumentOutOfRangeException>(() => PersianDate.ToGregorian(1404, 12, 30));
        }

        [Theory]
        [InlineData(2024, 3, 20, "چهارشنبه ۱ فروردین ۱۴۰۳")]
        [InlineData(2025, 9, 23, "سه‌شنبه ۱ مهر ۱۴۰۴")]
        [InlineData(2026, 12, 12, "شنبه ۲۱ آذر ۱۴۰۵")]
        public void ToLongPersianString_IncludesWeekdayDayMonthNameAndYear(int year, int month, int day, string expected)
        {
            Assert.Equal(expected, PersianDate.ToLongPersianString(new DateTime(year, month, day, 15, 30, 0)));
        }
    }
}
