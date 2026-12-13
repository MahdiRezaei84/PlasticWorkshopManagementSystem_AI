namespace Workshop.Infrastructure.Identity
{
    // One account to create at startup, read from configuration (section "SeedUsers:Manager" or "SeedUsers:Accountant").
    // The password comes from User Secrets or an environment variable, never from code or appsettings.json.
    public class SeedUser
    {
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
    }
}
