using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    public class DateRangePresetsTests
    {
        private static readonly DateTime Today = new DateTime(2025, 9, 23, 15, 30, 0);

        [Fact]
        public void OneAndThreeMonths_CountBackFromToday()
        {
            Assert.Equal(new DateTime(2025, 8, 23), DateRangePresets.GetFromDate(DateRangePreset.OneMonth, Today));
            Assert.Equal(new DateTime(2025, 6, 23), DateRangePresets.GetFromDate(DateRangePreset.ThreeMonths, Today));
        }

        [Fact]
        public void ThisYear_StartsOnFirstOfFarvardin()
        {
            // 2025-09-23 is in 1404; 1404/01/01 = 2025-03-21.
            Assert.Equal(new DateTime(2025, 3, 21), DateRangePresets.GetFromDate(DateRangePreset.ThisYear, Today));
        }

        [Fact]
        public void All_HasNoStartDate()
        {
            Assert.Null(DateRangePresets.GetFromDate(DateRangePreset.All, Today));
        }

        [Fact]
        public void Default_IsThreeMonths()
        {
            Assert.Equal(DateRangePreset.ThreeMonths, DateRangePresets.Default);
        }
    }
}
