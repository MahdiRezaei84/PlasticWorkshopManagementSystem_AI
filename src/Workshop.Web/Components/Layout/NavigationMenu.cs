using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;

namespace Workshop.Web.Components.Layout;

/// <summary>
/// The main menu (PRD §10, §11.3): 8 sections grouped as daily, accounts and system.
/// The first <see cref="BottomNavigationCount"/> sections appear in the mobile bottom navigation, the rest under "More".
/// </summary>
public static class NavigationMenu
{
    public const int BottomNavigationCount = 4;

    public static NavigationItem Home { get; } = new("خانه", "خانه", "", Icons.Material.Rounded.Home, NavLinkMatch.All);

    public static IReadOnlyList<NavigationGroup> Groups { get; } =
    [
        new("روزانه",
        [
            Home,
            new("بارهای ورودی", "ورودی", "incoming-loads", Icons.Material.Rounded.MoveToInbox),
            new("فروش", "فروش", "outgoing-loads", Icons.Material.Rounded.LocalShipping),
            new("پرداخت و دریافت", "پرداخت", "payments", Icons.Material.Rounded.Payments),
        ]),
        new("حساب‌ها",
        [
            new("اشخاص", "اشخاص", "persons", Icons.Material.Rounded.People),
            new("کارگران", "کارگران", "workers", Icons.Material.Rounded.Engineering),
            new("هزینه‌ها", "هزینه‌ها", "expenses", Icons.Material.Rounded.ReceiptLong),
        ]),
        new("سیستم",
        [
            new("تنظیمات", "تنظیمات", "settings", Icons.Material.Rounded.Settings),
        ]),
    ];

    public static IReadOnlyList<NavigationItem> AllItems { get; } = Groups.SelectMany(group => group.Items).ToList();

    public static IReadOnlyList<NavigationItem> BottomItems { get; } = AllItems.Take(BottomNavigationCount).ToList();

    public static IReadOnlyList<NavigationItem> MoreItems { get; } = AllItems.Skip(BottomNavigationCount).ToList();

    /// <summary>The section the relative path belongs to, or null for pages outside the menu.</summary>
    public static NavigationItem? FindActive(string relativePath)
    {
        var path = relativePath.Split('?', '#')[0].Trim('/');
        return AllItems.FirstOrDefault(item => item.IsActive(path));
    }
}
