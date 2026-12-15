using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Worker
{
    // The wage ledger of one worker. FromDate empty = from the first row; both dates include their own day.
    // IsDeleted = true lists only the worker's deleted activities and advances (newest first, without a running balance),
    // so they can be restored; false (default) is the normal ledger.
    public class WorkerLedgerSearchModel
    {
        public long WorkerId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public bool IsDeleted { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
