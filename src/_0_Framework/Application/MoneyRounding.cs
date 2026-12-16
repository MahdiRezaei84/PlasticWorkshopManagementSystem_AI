namespace _0_Framework.Application
{
    public static class MoneyRounding
    {
        public static decimal Round(decimal value)
        {
            return Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }

        // For a value that may still be empty (e.g. a rate not known yet): empty stays empty.
        public static decimal? Round(decimal? value)
        {
            if (!value.HasValue)
                return null;

            return Round(value.Value);
        }

        public static int RoundToInt(decimal value)
        {
            return decimal.ToInt32(Round(value));
        }

        // Weight x price (or wage rate) per kilogram. The rate is a whole Toman amount, so a typed fraction is rounded first.
        public static decimal AmountOf(int weight, decimal ratePerKg)
        {
            return Round(weight * Round(ratePerKg));
        }

        // Empty while the rate is not known yet (an unfinalized worker activity).
        public static decimal? AmountOf(int weight, decimal? ratePerKg)
        {
            if (!ratePerKg.HasValue)
                return null;

            return AmountOf(weight, ratePerKg.Value);
        }

        // Empty while the weight or the rate is not known yet (e.g. the wage of a load whose net weight is not known).
        public static decimal? AmountOf(int? weight, decimal? ratePerKg)
        {
            if (!weight.HasValue)
                return null;

            return AmountOf(weight.Value, ratePerKg);
        }

        public static int PercentOf(int value, decimal percent)
        {
            return RoundToInt(value * percent / 100);
        }
    }
}
