namespace Workshop.Web.Theme
{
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
}
