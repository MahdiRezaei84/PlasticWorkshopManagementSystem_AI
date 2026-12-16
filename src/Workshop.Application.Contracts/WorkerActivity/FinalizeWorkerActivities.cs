namespace Workshop.Application.Contracts.WorkerActivity
{
    // What the "finalize worker activities" page sends: one rate for the selected unfinalized activities of one activity
    // type (and, when WorkerId is chosen, of that worker only).
    // The page lists these activities with Search (ActivityTypeId, WorkerId and IsFinalized = false) and sends one row
    // for each of them; only the rows with IsSelected are finalized. An activity without a weight gets the row's Weight.
    public class FinalizeWorkerActivities
    {
        public long ActivityTypeId { get; set; }
        public long? WorkerId { get; set; }
        public decimal? RatePerKg { get; set; }
        public List<FinalizeWorkerActivityRow> Activities { get; set; } = new List<FinalizeWorkerActivityRow>();
    }
}
