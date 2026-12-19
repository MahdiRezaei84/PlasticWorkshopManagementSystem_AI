using _0_Framework.Application;

namespace Workshop.Application.Contracts.WorkerActivity
{
    // Filters, sort and page of the worker activities list (e.g. the wage ledger of one worker).
    // Text is searched in the notes and in the worker, activity type and product type names.
    // Empty filters are not applied. IsFinalized empty = all, true = finalized only, false = unfinalized only.
    // FromDate and ToDate both include their own day.
    // IsDeleted = true lists only deleted activities (so they can be restored); false (default) lists the normal ones.
    // IncomingLoadId = only the wage activity of that incoming load (its details panel); OutgoingLoadId the same for a sale.
    // With IsDeleted they give the activity deleted together with that (deleted) load or sale.
    public class WorkerActivitySearchModel
    {
        public const string SortByDate = "Date";
        public const string SortByWeight = "Weight";
        public const string SortByAmount = "Amount";

        public long? WorkerId { get; set; }
        public long? ActivityTypeId { get; set; }
        public long? IncomingLoadId { get; set; }
        public long? OutgoingLoadId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string Text { get; set; }
        public bool? IsFinalized { get; set; }
        public bool IsDeleted { get; set; }
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
