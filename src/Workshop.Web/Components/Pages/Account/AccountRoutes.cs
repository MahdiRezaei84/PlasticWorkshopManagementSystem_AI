namespace Workshop.Web.Components.Pages.Account
{
    // Addresses of the login, sign-up and logout, used by the pages, the cookie settings and the redirect to login.
    public static class AccountRoutes
    {
        public const string Prefix = "/account";
        public const string Login = "/account/login";
        public const string SignUp = "/account/signup";
        public const string Logout = "/account/logout";
        public const string ReturnUrlParameter = "returnUrl";
    }
}
