using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Person
{
    // The statement of one person. FromDate empty = from the first row; both dates include their own day.
    // SortBy: SortByCreatedAt (the time of recording) or SortByDate; empty = newest recorded first.
    // The running balance follows the chosen order.
    public class PersonStatementSearchModel
    {
        public const string SortByCreatedAt = "CreatedAt";
        public const string SortByDate = "Date";

        public long PersonId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
    }
}
