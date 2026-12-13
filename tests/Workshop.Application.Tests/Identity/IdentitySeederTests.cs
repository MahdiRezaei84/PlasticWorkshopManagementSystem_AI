using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Identity;

namespace Workshop.Application.Tests.Identity
{
    public sealed class IdentitySeederTests : IDisposable
    {
        private const int MinimumPasswordLength = 8;

        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly PasswordHasher<ApplicationUser> _passwordHasher = new PasswordHasher<ApplicationUser>();

        public IdentitySeederTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void Seed_CreatesBothUsersWithHashedPasswordAndRole()
        {
            CreateSeeder().Seed(Manager(), Accountant());

            var manager = _context.Users.Single(x => x.UserName == "manager");
            Assert.NotEqual("manager-pass", manager.PasswordHash);
            Assert.Equal(PasswordVerificationResult.Success, _passwordHasher.VerifyHashedPassword(manager, manager.PasswordHash, "manager-pass"));
            Assert.Equal("MANAGER", manager.NormalizedUserName);
            Assert.True(manager.LockoutEnabled);
            Assert.True(_context.UserRoles.Any(x => x.UserId == manager.Id && x.RoleId == Roles.ManagerId));

            var accountant = _context.Users.Single(x => x.UserName == "accountant");
            Assert.True(_context.UserRoles.Any(x => x.UserId == accountant.Id && x.RoleId == Roles.AccountantId));
        }

        [Fact]
        public void Seed_RunTwice_DoesNotDuplicateOrChangeUsers()
        {
            CreateSeeder().Seed(Manager(), Accountant());
            var firstHash = _context.Users.Single(x => x.UserName == "manager").PasswordHash;

            var changedManager = Manager();
            changedManager.Password = "another-password";
            CreateSeeder().Seed(changedManager, Accountant());

            Assert.Equal(2, _context.Users.Count());
            Assert.Equal(2, _context.UserRoles.Count());
            Assert.Equal(firstHash, _context.Users.Single(x => x.UserName == "manager").PasswordHash);
        }

        [Fact]
        public void Seed_MissingPassword_Throws()
        {
            var manager = Manager();
            manager.Password = null;

            Assert.Throws<InvalidOperationException>(() => CreateSeeder().Seed(manager, Accountant()));
            Assert.Empty(_context.Users);
        }

        [Fact]
        public void Seed_MissingSection_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => CreateSeeder().Seed(null, Accountant()));
        }

        [Fact]
        public void Seed_ShortPassword_Throws()
        {
            var accountant = Accountant();
            accountant.Password = "short";

            Assert.Throws<InvalidOperationException>(() => CreateSeeder().Seed(Manager(), accountant));
            Assert.Empty(_context.Users);
        }

        private IdentitySeeder CreateSeeder()
        {
            var identityOptions = new IdentityOptions();
            identityOptions.Password.RequiredLength = MinimumPasswordLength;

            return new IdentitySeeder(_context, _passwordHasher, new UpperInvariantLookupNormalizer(), Options.Create(identityOptions));
        }

        private static SeedUser Manager()
        {
            return new SeedUser { UserName = "manager", FullName = "مدیر کارگاه", Password = "manager-pass" };
        }

        private static SeedUser Accountant()
        {
            return new SeedUser { UserName = "accountant", FullName = "حسابدار", Password = "accountant-pass" };
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
