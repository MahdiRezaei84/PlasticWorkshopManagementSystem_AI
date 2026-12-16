namespace Workshop.Application.Contracts.Payment
{
    // IsDirectTransfer: the row is one half of a direct transfer (it has a TransferGroupId).
    public class PaymentViewModel
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long PersonId { get; set; }
        public string PersonName { get; set; }
        public PaymentDirection Direction { get; set; }
        public decimal Amount { get; set; }
        public PaymentMethod Method { get; set; }
        public bool IsDirectTransfer { get; set; }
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
