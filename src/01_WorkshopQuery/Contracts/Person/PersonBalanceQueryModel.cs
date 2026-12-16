namespace _01_WorkshopQuery.Contracts.Person
{
    // A person balance as the UI shows it: always a positive amount plus who owes whom (never a minus sign).
    // IsOwedToUs = false: the workshop owes the person (or the balance is zero).
    // IsFinal = false: some loads are not finalized yet, so the UI shows a "balance not final" warning.
    public class PersonBalanceQueryModel
    {
        public decimal Amount { get; set; }
        public bool IsOwedToUs { get; set; }
        public bool IsFinal { get; set; }
    }
}
