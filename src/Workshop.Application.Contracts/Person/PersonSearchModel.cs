using _0_Framework.Application;

namespace Workshop.Application.Contracts.Person
{
    // Filters, sort and page of the persons list.
    // Text is searched in the name and the phone. Role empty = all roles. IsActive empty = all, true = active only, false = inactive only.
    public class PersonSearchModel
    {
        public const string SortByFullName = "FullName";

        public string Text { get; set; }
        public PersonRole? Role { get; set; }
        public bool? IsActive { get; set; }
        public string SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int Page { get; set; } = PagingDefaults.FirstPage;
        public int PageSize { get; set; } = PagingDefaults.PageSize;
    }
}
