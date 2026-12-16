namespace Workshop.Application.Contracts.OutgoingLoad
{
    // Why a sale has no total amount yet; shown as a badge on unfinalized sales.
    public enum OutgoingLoadUnfinalizedReason
    {
        LossMissing = 1,
        PriceMissing = 2,
        LossAndPriceMissing = 3
    }
}
