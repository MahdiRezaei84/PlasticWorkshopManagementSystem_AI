namespace Workshop.Application.Contracts.Payment
{
    // What the "record payment / receipt" form sends.
    // RecordRemainderAsDiscount: "Record the remainder as a discount" is ticked. Only the flag is sent; the service
    // works out the remainder itself from the person's balance. It is used only when recording, never when editing.
    public class CreatePayment
    {
        public DateTime? Date { get; set; }
        public long PersonId { get; set; }
        public PaymentDirection? Direction { get; set; }
        public decimal? Amount { get; set; }
        public PaymentMethod? Method { get; set; }
        public string Description { get; set; }
        public bool RecordRemainderAsDiscount { get; set; }
    }
}
