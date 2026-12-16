namespace Workshop.Application.Contracts.WorkerActivity
{
    // The "this load has worker wages" part of a load form (incoming load and sale): when HasWorkerWage is ticked,
    // a worker activity is recorded with the load's date and net weight. The other fields are used only when it is ticked.
    // ProductTypeId is used only by the incoming load, when the activity type needs a product type;
    // a sale's activity always gets the sale's own product type.
    // RatePerKg may stay empty (the activity is then unfinalized); the amount is always calculated by the service.
    public class WorkerWage
    {
        public bool HasWorkerWage { get; set; }
        public long WorkerId { get; set; }
        public long ActivityTypeId { get; set; }
        public long? ProductTypeId { get; set; }
        public decimal? RatePerKg { get; set; }
    }
}
