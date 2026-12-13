namespace _0_Framework.Application
{
    public class PagedResult<T>
    {
        public List<T> Items { get; private set; }
        public int TotalCount { get; private set; }
        public int Page { get; private set; }
        public int PageSize { get; private set; }

        public PagedResult(List<T> items, int totalCount, int page, int pageSize)
        {
            Items = items;
            TotalCount = totalCount;
            Page = page;
            PageSize = pageSize;
        }

        public int TotalPages
        {
            get
            {
                if (PageSize <= 0)
                    return 0;

                return (int)Math.Ceiling(TotalCount / (double)PageSize);
            }
        }

        public bool HasNextPage
        {
            get { return Page < TotalPages; }
        }
    }
}
