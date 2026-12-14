namespace Workshop.Application.Contracts.Person
{
    // What the "add person" form sends.
    // The opening balance comes as a positive amount plus who owes whom, so the form never shows a minus sign;
    // PersonApplication turns it into the signed OpeningBalance of the person.
    public class CreatePerson
    {
        // The three role check boxes have no single field, so their error is kept under this name.
        public const string RolesFieldName = "Roles";

        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Description { get; set; }
        public bool IsSupplier { get; set; }
        public bool IsBuyer { get; set; }
        public bool IsWorker { get; set; }
        public decimal OpeningBalanceAmount { get; set; }
        public bool IsOpeningBalanceOwedToUs { get; set; }
    }
}
