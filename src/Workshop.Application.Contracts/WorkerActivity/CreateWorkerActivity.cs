namespace Workshop.Application.Contracts.WorkerActivity
{
    // What the "record worker activity" form sends.
    // IsFixedAmount = the form's mode switch. By weight: Weight and RatePerKg (each may stay empty while not known);
    // the amount is calculated by the service and Amount is ignored. Fixed amount: only Amount, weight and rate are ignored.
    // ProductTypeId is used only when the activity type needs a product type.
    public class CreateWorkerActivity
    {
        public DateTime? Date { get; set; }
        public long WorkerId { get; set; }
        public long ActivityTypeId { get; set; }
        public long? ProductTypeId { get; set; }
        public bool IsFixedAmount { get; set; }
        public int? Weight { get; set; }
        public decimal? RatePerKg { get; set; }
        public decimal? Amount { get; set; }
        public string Description { get; set; }
    }
}
