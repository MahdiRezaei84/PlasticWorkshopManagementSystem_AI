namespace _0_Framework.Application
{
    public static class MoneyRounding
    {
        public static decimal Round(decimal value)
        {
            return Math.Round(value, 0, MidpointRounding.AwayFromZero);
        }

        public static int RoundToInt(decimal value)
        {
            return decimal.ToInt32(Round(value));
        }

        public static int PercentOf(int value, decimal percent)
        {
            return RoundToInt(value * percent / 100);
        }
    }
}
