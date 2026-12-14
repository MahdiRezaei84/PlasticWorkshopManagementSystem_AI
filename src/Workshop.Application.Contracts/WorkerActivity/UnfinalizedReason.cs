namespace Workshop.Application.Contracts.WorkerActivity
{
    // Why a by-weight activity has no amount yet; shown as a badge on unfinalized activities.
    public enum UnfinalizedReason
    {
        WeightMissing = 1,
        RateMissing = 2,
        WeightAndRateMissing = 3
    }
}
