namespace Workshop.Application.Common;

/// <summary>
/// The only place where weights and amounts are rounded. Weights and amounts are integers;
/// midpoints are rounded away from zero (5% of 695 = 34.75 → 35).
/// </summary>
public static class MoneyRounding
{
    private const MidpointRounding Mode = MidpointRounding.AwayFromZero;
    private const decimal Hundred = 100m;

    public static decimal Round(decimal value) => Math.Round(value, 0, Mode);

    public static int RoundToInt(decimal value) => decimal.ToInt32(Round(value));

    /// <summary>Returns <paramref name="percent"/> percent of <paramref name="value"/>, rounded to an integer.</summary>
    public static int PercentOf(int value, decimal percent) => RoundToInt(value * percent / Hundred);
}
