namespace Workshop.Application.Contracts.WorkerAdvance
{
    // What the "record advance" form sends.
    public class CreateWorkerAdvance
    {
        public DateTime? Date { get; set; }
        public long WorkerId { get; set; }
        public long AdvanceTypeId { get; set; }
        public decimal? Amount { get; set; }
        public string Description { get; set; }
    }
}
