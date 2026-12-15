using _0_Framework.Application;

namespace Workshop.Application.Tests.Common
{
    // The shared load calculation (incoming load waste now, sale loss later): net weight, waste, payable weight and total.
    public class LoadCalculatorTests
    {
        [Fact]
        public void Calculate_GrossAndTare_NetIsTheirDifference()
        {
            var result = LoadCalculator.Calculate(12_500, 5_000, 999, WasteMode.None, null, null);

            Assert.Equal(7_500, result.NetWeight);
        }

        [Theory]
        [InlineData(12_500, null)]
        [InlineData(null, 5_000)]
        [InlineData(null, null)]
        public void Calculate_WithoutBothScaleWeights_UsesTheEnteredNet(int? grossWeight, int? tareWeight)
        {
            var result = LoadCalculator.Calculate(grossWeight, tareWeight, 695, WasteMode.None, null, null);

            Assert.Equal(695, result.NetWeight);
        }

        [Fact]
        public void Calculate_PercentWaste_FivePercentOf695_Is35AndPayableIs660()
        {
            var result = LoadCalculator.Calculate(null, null, 695, WasteMode.Percent, 5m, null);

            Assert.Equal(35, result.WasteWeight);
            Assert.Equal(660, result.PayableWeight);
        }

        [Fact]
        public void Calculate_ManualWaste_KilogramsAreRoundedAwayFromZero()
        {
            var result = LoadCalculator.Calculate(null, null, 1_000, WasteMode.Manual, 12.5m, null);

            Assert.Equal(13, result.WasteWeight);
            Assert.Equal(987, result.PayableWeight);
        }

        [Fact]
        public void Calculate_NoWaste_WasteIsZeroAndPayableIsNet()
        {
            var result = LoadCalculator.Calculate(null, null, 800, WasteMode.None, 10m, null);

            Assert.Equal(0, result.WasteWeight);
            Assert.Equal(800, result.PayableWeight);
        }

        [Fact]
        public void Calculate_WasteNotDetermined_HasNoWastePayableOrTotal()
        {
            var result = LoadCalculator.Calculate(null, null, 800, null, null, 20_000m);

            Assert.Equal(800, result.NetWeight);
            Assert.Null(result.WasteWeight);
            Assert.Null(result.PayableWeight);
            Assert.Null(result.TotalAmount);
        }

        [Fact]
        public void Calculate_PriceAndWasteSet_TotalIsPayableTimesRoundedPrice()
        {
            // 660 kg x 15,000.5 (rounded to 15,001) = 9,900,660
            var result = LoadCalculator.Calculate(null, null, 695, WasteMode.Percent, 5m, 15_000.5m);

            Assert.Equal(9_900_660m, result.TotalAmount);
        }

        [Fact]
        public void Calculate_PriceNotSet_HasNoTotal()
        {
            var result = LoadCalculator.Calculate(null, null, 695, WasteMode.Percent, 5m, null);

            Assert.Equal(660, result.PayableWeight);
            Assert.Null(result.TotalAmount);
        }

        [Fact]
        public void Calculate_NoNetWeight_HasNothingCalculated()
        {
            var result = LoadCalculator.Calculate(null, null, null, WasteMode.None, null, 20_000m);

            Assert.Null(result.NetWeight);
            Assert.Null(result.WasteWeight);
            Assert.Null(result.PayableWeight);
            Assert.Null(result.TotalAmount);
        }
    }
}
