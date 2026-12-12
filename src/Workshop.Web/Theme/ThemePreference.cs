namespace Workshop.Web.Theme;

/// <summary>
/// Resolves light/dark mode from cookies so the server renders the right theme on the first paint.
/// <c>wwwroot/js/theme.js</c> writes the cookies: the system setting on every visit and
/// the user's explicit choice when the theme switch is clicked. The choice wins over the system setting.
/// </summary>
public static class ThemePreference
{
    public const string ChoiceCookie = "ws-theme";
    public const string SystemCookie = "ws-system-theme";
    public const string Light = "light";
    public const string Dark = "dark";

    public static bool IsDarkMode(IRequestCookieCollection cookies)
    {
        var mode = cookies[ChoiceCookie] ?? cookies[SystemCookie];
        return mode == Dark;
    }

    public static string NextMode(bool isDarkMode) => isDarkMode ? Light : Dark;
}
