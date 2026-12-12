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

    public static NavigationItem IncomingLoads { get; } = new("بارهای ورودی", "ورودی", "incoming-loads", Icons.Material.Rounded.MoveToInbox);

    public static NavigationItem Sales { get; } = new("فروش", "فروش", "outgoing-loads", Icons.Material.Rounded.LocalShipping);

    public static NavigationItem Payments { get; } = new("پرداخت و دریافت", "پرداخت", "payments", Icons.Material.Rounded.Payments);

    public static NavigationItem Persons { get; } = new("اشخاص", "اشخاص", "persons", Icons.Material.Rounded.People);

    public static NavigationItem Expenses { get; } = new("هزینه‌ها", "هزینه‌ها", "expenses", Icons.Material.Rounded.ReceiptLong);

    public static IReadOnlyList<NavigationGroup> Groups { get; } =
    [
        new("روزانه", [Home, IncomingLoads, Sales, Payments]),
        new("حساب‌ها",
        [
            Persons,
            new("کارگران", "کارگران", "workers", Icons.Material.Rounded.Engineering),
            Expenses,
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
