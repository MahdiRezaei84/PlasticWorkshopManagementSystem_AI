using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Workshop.Infrastructure.Identity
{
    // Creates the two accounts (Manager and Accountant) when the app starts, if they do not exist yet.
    // It is synchronous: the password is hashed with PasswordHasher and the user is saved through WorkshopContext,
    // instead of UserManager, which only has async methods. Accounts that already exist are never changed.
    public class IdentitySeeder
    {

        #region constructor
        private readonly WorkshopContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly ILookupNormalizer _normalizer;
        private readonly IdentityOptions _identityOptions;

        public IdentitySeeder(WorkshopContext context, IPasswordHasher<ApplicationUser> passwordHasher,
            ILookupNormalizer normalizer, IOptions<IdentityOptions> identityOptions)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _normalizer = normalizer;
            _identityOptions = identityOptions.Value;
        }
        #endregion

        #region seed
        public void Seed(SeedUser manager, SeedUser accountant)
        {
            AddUserIfMissing(manager, Roles.Manager, Roles.ManagerId);
            AddUserIfMissing(accountant, Roles.Accountant, Roles.AccountantId);
            _context.SaveChanges();
        }
        #endregion

        #region add user if missing
        private void AddUserIfMissing(SeedUser seedUser, string roleName, long roleId)
        {
            CheckSeedUser(seedUser, roleName);

            var normalizedUserName = _normalizer.NormalizeName(seedUser.UserName);
            if (_context.Users.Any(x => x.NormalizedUserName == normalizedUserName))
                return;

            var user = new ApplicationUser(seedUser.UserName, seedUser.FullName);
            user.NormalizedUserName = normalizedUserName;
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.ConcurrencyStamp = Guid.NewGuid().ToString();
            user.PasswordHash = _passwordHasher.HashPassword(user, seedUser.Password);
            user.LockoutEnabled = true;
            user.AddRole(roleId);

            _context.Users.Add(user);
        }
        #endregion

        #region check seed user
        private void CheckSeedUser(SeedUser seedUser, string roleName)
        {
            if (seedUser == null || string.IsNullOrWhiteSpace(seedUser.UserName) || string.IsNullOrWhiteSpace(seedUser.FullName)
                || string.IsNullOrWhiteSpace(seedUser.Password))
                throw new InvalidOperationException("SeedUsers configuration is missing the user name, full name or password of the "
                    + roleName + ". Set it with User Secrets or environment variables.");

            var minimumLength = _identityOptions.Password.RequiredLength;
            if (seedUser.Password.Length < minimumLength)
                throw new InvalidOperationException("The password of the " + roleName + " in SeedUsers must be at least "
                    + minimumLength + " characters.");
        }
        #endregion
    }
}
