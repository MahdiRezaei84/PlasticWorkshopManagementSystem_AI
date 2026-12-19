using _0_Framework.Application;

namespace Workshop.Application.Contracts.Expense
{
    // Filters, sort and page of the expenses list.
    // Text is searched in the notes and in the expense type's name. Empty filters are not applied.
    // FromDate and ToDate both include their own day.
    // IsDeleted = true lists only deleted expenses (so they can be restored); false (default) lists the normal ones.
    public class ExpenseSearchModel
    {
        public const string SortByDate = "Date";
        public const string SortByAmount = "Amount";

        public long? ExpenseTypeId { get; set; }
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
