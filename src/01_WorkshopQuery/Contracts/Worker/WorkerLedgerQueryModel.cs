using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Worker
{
    // The wage ledger page.
    // CurrentBalance and HasUnfinalizedActivities cover all of the worker's rows, whatever the date filter.
    // BroughtForward = the balance before FromDate (the opening balance when there is no FromDate); it is never stored.
    // PreviousBalance = the balance before the first row of this page (equal to BroughtForward on the first page).
    public class WorkerLedgerQueryModel
    {
        public long WorkerId { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public bool IsActive { get; set; }
        public WorkerBalanceQueryModel CurrentBalance { get; set; }
        public bool HasUnfinalizedActivities { get; set; }
        public WorkerBalanceQueryModel BroughtForward { get; set; }
        public WorkerBalanceQueryModel PreviousBalance { get; set; }
        public PagedResult<WorkerLedgerRowQueryModel> Rows { get; set; }
    }
}
