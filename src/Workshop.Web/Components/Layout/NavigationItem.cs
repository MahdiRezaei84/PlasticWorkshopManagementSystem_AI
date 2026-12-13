using Microsoft.AspNetCore.Components.Routing;

namespace Workshop.Web.Components.Layout
{
    public sealed record NavigationItem(string Title, string ShortTitle, string Href, string Icon, NavLinkMatch Match = NavLinkMatch.Prefix)
    {
        public string CreateHref => Href + "?create=1";

        public bool IsActive(string relativePath)
        {
            if (Match == NavLinkMatch.All)
            {
                return string.Equals(relativePath, Href, StringComparison.OrdinalIgnoreCase);
            }

            return relativePath.Equals(Href, StringComparison.OrdinalIgnoreCase)
                || relativePath.StartsWith(Href + "/", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed record NavigationGroup(string Title, IReadOnlyList<NavigationItem> Items);
}
