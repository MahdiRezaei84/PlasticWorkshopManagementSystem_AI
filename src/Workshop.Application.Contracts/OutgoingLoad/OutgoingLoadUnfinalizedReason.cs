namespace Workshop.Application.Contracts.OutgoingLoad
{
    // Why a sale has no total amount yet; shown as a badge on unfinalized sales.
    // Several may be missing at once, so the values are combined (e.g. WeightMissing | PriceMissing).
    [Flags]
    public enum OutgoingLoadUnfinalizedReason
    {
        LossMissing = 1,
        PriceMissing = 2,
        WeightMissing = 4
    }
}
