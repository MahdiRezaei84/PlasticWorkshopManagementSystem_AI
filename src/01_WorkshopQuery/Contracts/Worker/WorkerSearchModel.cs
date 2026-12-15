using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Worker
{
    // Filters, sort and page of the workers list.
    // Text is searched in the name, the notes and the phone. IsActive empty = all, true = active only, false = inactive only.
    public class WorkerSearchModel
    {
        public const string SortByFullName = "FullName";
        public const string SortByBalance = "Balance";

        public string Text { get; set; }
        public bool? IsActive { get; set; }
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
