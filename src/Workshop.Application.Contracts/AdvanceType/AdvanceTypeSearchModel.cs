using _0_Framework.Application;

namespace Workshop.Application.Contracts.AdvanceType
{
    // Filters, sort and page of the advance types list. IsActive empty = all, true = active only, false = inactive only.
    public class AdvanceTypeSearchModel
    {
        public const string SortByName = "Name";

        public string Name { get; set; }
        public bool? IsActive { get; set; }
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
