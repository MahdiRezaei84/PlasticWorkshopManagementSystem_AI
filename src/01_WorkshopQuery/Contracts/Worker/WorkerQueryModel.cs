namespace _01_WorkshopQuery.Contracts.Worker
{
    // One row of the workers list. HasUnfinalizedActivities = the balance is not final yet.
    public class WorkerQueryModel
    {
        public long Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public WorkerBalanceQueryModel Balance { get; set; }
        public bool HasUnfinalizedActivities { get; set; }
    }
}
