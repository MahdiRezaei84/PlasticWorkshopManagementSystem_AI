namespace _0_Framework.Infrastructure
{
    // Access to each section is checked by a Policy, not by role names on pages (PRD §2).
    // Which roles a Policy allows is defined once, in Program.cs.
    public static class Policies
    {
        public const string CanViewReports = "CanViewReports";
        public const string CanManageSettings = "CanManageSettings";
    }
}
