using _0_Framework.Application;

namespace Workshop.Application.Contracts.Payment
{
    // Filters, sort and page of the payments and receipts list.
    // Text is searched in the notes and in the person's name. Empty filters are not applied.
    // FromDate and ToDate both include their own day.
    // IsDeleted = true lists only deleted payments (so they can be restored); false (default) lists the normal ones.
    public class PaymentSearchModel
    {
        public const string SortByDate = "Date";
        public const string SortByAmount = "Amount";

        public long? PersonId { get; set; }
        public PaymentDirection? Direction { get; set; }
        public PaymentMethod? Method { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string Text { get; set; }
        public bool IsDeleted { get; set; }
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
