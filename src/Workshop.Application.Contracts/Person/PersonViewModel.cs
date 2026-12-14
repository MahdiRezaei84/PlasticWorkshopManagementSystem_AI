namespace Workshop.Application.Contracts.Person
{
    // The opening balance is shown as a positive amount plus who owes whom (the UI never shows a minus sign).
    public class PersonViewModel
    {
        public long Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Description { get; set; }
        public bool IsSupplier { get; set; }
        public bool IsBuyer { get; set; }
        public bool IsWorker { get; set; }
        public decimal OpeningBalanceAmount { get; set; }
        public bool IsOpeningBalanceOwedToUs { get; set; }
        public bool IsActive { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
    }
}
