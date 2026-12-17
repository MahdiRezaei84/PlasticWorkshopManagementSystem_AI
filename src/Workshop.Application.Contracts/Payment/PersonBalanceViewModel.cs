namespace Workshop.Application.Contracts.Payment
{
    // A person's balance with its sign: positive = the workshop owes the person, negative = the person owes the workshop.
    // IsFinal = false: at least one of the person's loads is not finalized yet and counts as zero, so the balance is not final.
    public class PersonBalanceViewModel
    {
        public long PersonId { get; set; }
        public decimal Balance { get; set; }
        public bool IsFinal { get; set; }
    }
}
