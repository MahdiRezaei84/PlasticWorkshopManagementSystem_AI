using Workshop.Application.Contracts.Payment;

namespace _01_WorkshopQuery.Contracts.Person
{
    // One incoming load, sale or payment in a person statement.
    // CreditAmount = the workshop owes the person more: an incoming load, or money received from the person.
    // DebitAmount = the workshop owes the person less: a sale, or money paid to the person.
    // An unfinalized load has neither (it counts as zero) and IsFinalized = false.
    // Balance = the running balance after this row (counted from the oldest row to the newest); its IsFinal = false while an unfinalized load is in it.
    // Id is the load's, the sale's or the payment's own Id (the three tables count separately).
    // ProductTypeName, NetWeight and PricePerKg are only used by load rows (an incoming load has no product type);
    // Direction, Method and IsDirectTransfer only by payment rows (a discount is a payment with Method = Discount).
    // CreatedAt/CreatedBy = when and by whom it was recorded.
    // ChangedAt = when the row was last saved (edited, or else recorded); the page highlights the rows just saved.
    public class PersonStatementRowQueryModel
    {
        public PersonStatementRowType RowType { get; set; }
        public long Id { get; set; }
        public string Date { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string ProductTypeName { get; set; }
        public int? NetWeight { get; set; }
        public decimal? PricePerKg { get; set; }
        public bool IsFinalized { get; set; }
        public PaymentDirection? Direction { get; set; }
        public PaymentMethod? Method { get; set; }
        public bool IsDirectTransfer { get; set; }
        public string Description { get; set; }
        public decimal? CreditAmount { get; set; }
        public decimal? DebitAmount { get; set; }
        public PersonBalanceQueryModel Balance { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}
