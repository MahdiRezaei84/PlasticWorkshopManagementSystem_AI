namespace Workshop.Application.Common;

/// <summary>
/// Shared list filter: paging, sorting and text search. Feature search models inherit from it.
/// Filtering, sorting and paging always run on the server.
/// </summary>
public abstract class SearchModelBase
{
    private int _page = PagingDefaults.FirstPage;
    private int _pageSize = PagingDefaults.PageSize;

    public int Page
    {
        get => _page;
        set => _page = Math.Max(PagingDefaults.FirstPage, value);
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? PagingDefaults.PageSize : Math.Min(value, PagingDefaults.MaxPageSize);
    }

    /// <summary>Name of the column to sort by; null means the list's default order.</summary>
    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }

    public string? SearchText { get; set; }

    public int Skip => (Page - 1) * PageSize;
}
