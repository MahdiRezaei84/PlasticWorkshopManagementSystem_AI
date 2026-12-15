using _0_Framework.Application;

namespace Workshop.Application.Contracts.IncomingLoad
{
    // Filters, sort and page of the incoming loads list.
    // Text is searched in the notes and in the supplier's name.
    // Empty filters are not applied. IsFinalized empty = all, true = finalized only, false = unfinalized only.
    // FromDate and ToDate both include their own day.
    // IsDeleted = true lists only deleted loads (so they can be restored); false (default) lists the normal ones.
    public class IncomingLoadSearchModel
    {
        public const string SortByDate = "Date";
        public const string SortByNetWeight = "NetWeight";
        public const string SortByPricePerKg = "PricePerKg";
        public const string SortByTotalAmount = "TotalAmount";

        public long? PersonId { get; set; }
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
