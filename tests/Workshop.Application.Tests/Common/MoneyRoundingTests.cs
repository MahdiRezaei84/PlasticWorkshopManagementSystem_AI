using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    public class MoneyRoundingTests
    {
        [Fact]
        public void PercentOf_FivePercentOf695_Is35AndPayableIs660()
        {
            const int netWeight = 695;

            var waste = MoneyRounding.PercentOf(netWeight, 5m);

            Assert.Equal(35, waste);
            Assert.Equal(660, netWeight - waste);
        }

        [Theory]
        [InlineData("2.5", "3")]
        [InlineData("3.5", "4")]
        [InlineData("-2.5", "-3")]
        [InlineData("2.4", "2")]
        [InlineData("2.6", "3")]
        public void Round_MidpointsGoAwayFromZero(string value, string expected)
        {
            var result = MoneyRounding.Round(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture));

            Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result);
        }

        [Fact]
        public void RoundToInt_ReturnsRoundedInteger()
        {
            Assert.Equal(1_235, MoneyRounding.RoundToInt(1_234.5m));
        }

        [Fact]
        public void AmountOf_IsWeightTimesTheRoundedRate()
        {
            // 660 kg x 15,000.5 (rounded to 15,001) = 9,900,660; 2 kg x 499.5 (rounded to 500) = 1,000
            Assert.Equal(9_900_660m, MoneyRounding.AmountOf(660, 15_000.5m));
            Assert.Equal(1_000m, MoneyRounding.AmountOf(2, 499.5m));
        }

        [Fact]
        public void RoundAndAmountOf_EmptyRate_StayEmpty()
        {
            decimal? noRate = null;

            Assert.Null(MoneyRounding.Round(noRate));
            Assert.Null(MoneyRounding.AmountOf(100, noRate));
            Assert.Equal(1_000m, MoneyRounding.AmountOf(2, (decimal?)499.5m));
        }

        [Fact]
        public void PercentOf_DecimalPercent_IsRounded()
        {
            // 2.5% of 1,000 = 25; 12.25% of 300 = 36.75 → 37
            Assert.Equal(25, MoneyRounding.PercentOf(1_000, 2.5m));
            Assert.Equal(37, MoneyRounding.PercentOf(300, 12.25m));
        }
    }
}
