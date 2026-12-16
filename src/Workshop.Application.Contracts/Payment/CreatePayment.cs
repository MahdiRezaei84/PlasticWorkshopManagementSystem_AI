namespace Workshop.Application.Contracts.Payment
{
    // What the "record payment / receipt" form sends.
    public class CreatePayment
    {
        public DateTime? Date { get; set; }
        public long PersonId { get; set; }
        public PaymentDirection? Direction { get; set; }
        public decimal? Amount { get; set; }
        public PaymentMethod? Method { get; set; }
        public string Description { get; set; }
    }
}
