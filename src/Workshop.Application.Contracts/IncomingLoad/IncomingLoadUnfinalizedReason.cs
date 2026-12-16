namespace Workshop.Application.Contracts.IncomingLoad
{
    // Why a load has no total amount yet; shown as a badge on unfinalized loads.
    // Several may be missing at once, so the values are combined (e.g. WeightMissing | PriceMissing).
    [Flags]
    public enum IncomingLoadUnfinalizedReason
    {
        WasteMissing = 1,
        PriceMissing = 2,
        WeightMissing = 4
    }
}
