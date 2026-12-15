namespace Workshop.Application.Contracts.WorkerAdvance
{
    public class WorkerAdvanceViewModel
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long WorkerId { get; set; }
        public string WorkerName { get; set; }
        public long AdvanceTypeId { get; set; }
        public string AdvanceTypeName { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
        public bool IsDeleted { get; set; }
        public string DeletedAt { get; set; }
        public string DeletedBy { get; set; }
    }
}
