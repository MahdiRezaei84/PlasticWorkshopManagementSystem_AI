namespace Workshop.Application.Contracts.WorkerActivity
{
    // What the "finalize worker activities" page sends: one rate for the selected unfinalized activities.
    // The page lists these activities with Search (IsFinalized = false, and ActivityTypeId / WorkerId when chosen) and
    // sends one row for each of them; only the rows with IsSelected are finalized. An activity without a weight gets the
    // row's Weight.
    // ActivityTypeId and WorkerId are the filters of the page: empty = every type / every worker; when set, every row must
    // be of that type / worker.
    public class FinalizeWorkerActivities
    {
        public long? ActivityTypeId { get; set; }
        public long? WorkerId { get; set; }
        public decimal? RatePerKg { get; set; }
        public List<FinalizeWorkerActivityRow> Activities { get; set; } = new List<FinalizeWorkerActivityRow>();
    }
}
