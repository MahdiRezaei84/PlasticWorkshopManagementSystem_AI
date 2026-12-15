namespace Workshop.Application.Contracts.IncomingLoad
{
    // Why a load has no total amount yet; shown as a badge on unfinalized loads.
    public enum IncomingLoadUnfinalizedReason
    {
        WasteMissing = 1,
        PriceMissing = 2,
        WasteAndPriceMissing = 3
    }
}
