using Microsoft.AspNetCore.Components.Routing;

namespace Workshop.Web.Components.Layout;

/// <summary>One main-menu section (PRD §10).</summary>
/// <param name="Title">Full title, shown in the sidebar, breadcrumb and mobile top bar.</param>
/// <param name="ShortTitle">Short label for the mobile bottom navigation.</param>
/// <param name="Href">Relative route of the section's page.</param>
/// <param name="Icon">Material Rounded icon.</param>
/// <param name="Match">How the current URL is matched to mark the item active.</param>
public sealed record NavigationItem(string Title, string ShortTitle, string Href, string Icon, NavLinkMatch Match = NavLinkMatch.Prefix)
{
    /// <summary>Link that opens this section's add modal (PRD §10: <c>?create=1</c>).</summary>
    public string CreateHref => Href + "?create=1";

    /// <summary>True when <paramref name="relativePath"/> (without query or leading slash) belongs to this section.</summary>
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

/// <summary>A titled group of sections in the sidebar.</summary>
public sealed record NavigationGroup(string Title, IReadOnlyList<NavigationItem> Items);
