using _0_Framework.Application;

namespace Workshop.Web.Services
{
    // Search of the searchable dropdowns (MudAutocomplete): typing part of a name lists the items whose name contains it.
    // Arabic ي/ك are made Persian first, so both keyboards find the same names. An empty text lists every item.
    // Usage: SearchFunc="(text, token) => DropdownSearch.Search(_suppliers, text, x => x.FullName, x => x.Id)"
    public static class DropdownSearch
    {
        public static Task<IEnumerable<TValue>> Search<TItem, TValue>(List<TItem> items, string text, Func<TItem, string> getName, Func<TItem, TValue> getValue)
        {
            var search = TextNormalizer.Normalize(text);
            var values = items
                .Where(x => string.IsNullOrEmpty(search) || getName(x).Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(getValue)
                .ToList();

            return Task.FromResult<IEnumerable<TValue>>(values);
        }
    }
}
