namespace _0_Framework.Infrastructure
{
    // The two roles of the system (PRD §2). The Ids are fixed because the roles are seeded with HasData.
    public static class Roles
    {
        public const string Manager = "Manager";
        public const string Accountant = "Accountant";

        public const long ManagerId = 1;
        public const long AccountantId = 2;
    }
}
