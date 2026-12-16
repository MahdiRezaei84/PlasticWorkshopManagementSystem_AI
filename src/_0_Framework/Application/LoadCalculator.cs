namespace _0_Framework.Application
{
    // The weight and amount calculation of a load, shared by incoming loads (waste) and sales (loss):
    // net weight -> waste weight -> payable weight -> total amount. Every rounding goes through MoneyRounding.
    // It only calculates; checking the values (tare < gross, percent between 0 and 100, ...) is the validator's job.
    public static class LoadCalculator
    {
        // The highest waste or loss percent; the validators and the percent inputs of the forms use it.
        public const decimal MaxPercent = 100;

        #region calculate
        public static LoadCalculation Calculate(int? grossWeight, int? tareWeight, int? enteredNetWeight, WasteMode? wasteMode,
            decimal? wasteValue, decimal? pricePerKg)
        {
            var netWeight = NetWeight(grossWeight, tareWeight, enteredNetWeight);
            var wasteWeight = WasteWeight(netWeight, wasteMode, wasteValue);
            var payableWeight = PayableWeight(netWeight, wasteWeight);

            return new LoadCalculation
            {
                NetWeight = netWeight,
                WasteWeight = wasteWeight,
                PayableWeight = payableWeight,
                TotalAmount = TotalAmount(payableWeight, pricePerKg),
            };
        }
        #endregion

        #region net weight
        // From the truck scale when both gross and tare are entered; otherwise the net weight typed in the form.
        public static int? NetWeight(int? grossWeight, int? tareWeight, int? enteredNetWeight)
        {
            if (grossWeight.HasValue && tareWeight.HasValue)
                return grossWeight.Value - tareWeight.Value;

            return enteredNetWeight;
        }
        #endregion

        #region waste weight
        // Empty while the net weight or the waste is not determined.
        // None = 0. Manual = the kilograms, rounded. Percent = net x percent / 100, rounded (5% of 695 = 35).
        private static int? WasteWeight(int? netWeight, WasteMode? wasteMode, decimal? wasteValue)
        {
            if (!netWeight.HasValue || !wasteMode.HasValue)
                return null;

            if (wasteMode.Value == WasteMode.None)
                return 0;

            if (!wasteValue.HasValue)
                return null;

            if (wasteMode.Value == WasteMode.Manual)
                return MoneyRounding.RoundToInt(wasteValue.Value);

            return MoneyRounding.PercentOf(netWeight.Value, wasteValue.Value);
        }
        #endregion

        #region payable weight
        private static int? PayableWeight(int? netWeight, int? wasteWeight)
        {
            if (!netWeight.HasValue || !wasteWeight.HasValue)
                return null;

            return netWeight.Value - wasteWeight.Value;
        }
        #endregion

        #region total amount
        // Payable weight x price.
        private static decimal? TotalAmount(int? payableWeight, decimal? pricePerKg)
        {
            if (!payableWeight.HasValue || !pricePerKg.HasValue)
                return null;

            return MoneyRounding.AmountOf(payableWeight.Value, pricePerKg.Value);
        }
        #endregion
    }
}
