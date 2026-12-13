using Microsoft.AspNetCore.Identity;
using Workshop.Domain.UserAgg;
using Workshop.Infrastructure.Identity;

namespace Workshop.Infrastructure.Repository
{
    // Saves users synchronously: the password is hashed with PasswordHasher and the user is saved through WorkshopContext,
    // instead of UserManager, which only has async methods. Identity stores only the password hash, never the password.
    public class UserRepository : IUserRepository
    {
        #region constructor
        private readonly WorkshopContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly ILookupNormalizer _normalizer;

        public UserRepository(WorkshopContext context, IPasswordHasher<ApplicationUser> passwordHasher, ILookupNormalizer normalizer)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _normalizer = normalizer;
        }
        #endregion

        #region has any user
        public bool HasAnyUser()
        {
            return _context.Users.Any();
        }
        #endregion

        #region create
        // Fills the fields that UserManager would fill (normalized name, stamps, lockout) and adds the role through the user,
        // so the user and its role are saved with one SaveChanges.
        public void Create(string fullName, string userName, string password, long roleId)
        {
            var user = new ApplicationUser(userName, fullName);
            user.NormalizedUserName = _normalizer.NormalizeName(userName);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.LockoutEnabled = true;
            user.AddRole(roleId);

            _context.Users.Add(user);
        }
        #endregion

        #region save changes
        public void SaveChanges()
        {
            _context.SaveChanges();
        }
        #endregion
    }
}
