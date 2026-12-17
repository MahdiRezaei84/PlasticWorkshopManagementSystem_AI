using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Person
{
    // The statement of one person. FromDate empty = from the first row; both dates include their own day.
    public class PersonStatementSearchModel
    {
        public long PersonId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
