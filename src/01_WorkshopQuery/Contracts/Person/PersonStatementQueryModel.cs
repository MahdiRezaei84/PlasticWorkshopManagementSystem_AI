using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Person
{
    // The person statement page.
    // CurrentBalance covers all of the person's rows, whatever the date filter; its IsFinal = false shows the
    // "balance not final" warning (some loads are not finalized yet).
    // BroughtForward = the balance before FromDate (the opening balance when there is no FromDate); it is never stored.
    // Rows are newest first. BalanceBeforePage = the balance before the oldest row of this page (BroughtForward plus the
    // older rows on the later pages), shown at the bottom of every page; on the last page it is BroughtForward.
    // HasUnfinalizedIncomingLoads / HasUnfinalizedOutgoingLoads say which finalization list the warning links to.
    public class PersonStatementQueryModel
    {
        public long PersonId { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public bool IsSupplier { get; set; }
        public bool IsBuyer { get; set; }
        public bool IsWorker { get; set; }
        public bool IsActive { get; set; }
        public PersonBalanceQueryModel CurrentBalance { get; set; }
        public bool HasUnfinalizedIncomingLoads { get; set; }
        public bool HasUnfinalizedOutgoingLoads { get; set; }
        public PersonBalanceQueryModel BroughtForward { get; set; }
        public PersonBalanceQueryModel BalanceBeforePage { get; set; }
        public PagedResult<PersonStatementRowQueryModel> Rows { get; set; }
    }
}
