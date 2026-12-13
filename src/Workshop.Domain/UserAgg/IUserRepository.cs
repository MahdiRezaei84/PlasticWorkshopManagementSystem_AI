namespace Workshop.Domain.UserAgg
{
    // Saving the users who log in. The user class (ApplicationUser) belongs to ASP.NET Core Identity and lives in
    // Infrastructure, so this interface does not inherit IRepository<long, T>; it only has what sign-up needs.
    public interface IUserRepository
    {
        bool HasAnyUser();
        void Create(string fullName, string userName, string password, long roleId);
        void SaveChanges();
    }
}
