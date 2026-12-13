using _0_Framework.Application;
using MudBlazor;

namespace Workshop.Web.Services
{
    // Small conversions between MudDataGrid's ServerData and our search models, so ServerData stays logic-free.
    // MudDataGrid counts pages from 0; PagedResult counts them from 1.
    public static class GridDataHelper
    {
        public static int GetPage<T>(GridState<T> state) => state.Page + PagingDefaults.FirstPage;

        public static string GetSortBy<T>(GridState<T> state)
        {
            var sort = state.SortDefinitions.FirstOrDefault();
            return sort is null ? null : sort.SortBy;
        }

        public static bool IsSortDescending<T>(GridState<T> state)
        {
            var sort = state.SortDefinitions.FirstOrDefault();
            return sort is not null && sort.Descending;
        }

        public static GridData<T> ToGridData<T>(PagedResult<T> result)
        {
            return new GridData<T>
            {
                Items = result.Items,
                TotalItems = result.TotalCount,
            };
        }
    }
}
