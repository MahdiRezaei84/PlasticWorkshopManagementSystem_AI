namespace _01_WorkshopQuery.Contracts.Home
{
    // The biggest open accounts, already split: persons the workshop owes, and persons who owe the workshop.
    // Each list is ordered from the biggest amount down.
    public class OpenAccountsQueryModel
    {
        public const int TopCount = 5;

        public List<OpenAccountQueryModel> WeOwe { get; set; }
        public List<OpenAccountQueryModel> OwedToUs { get; set; }
    }
}
