using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Identity;
using Workshop.Infrastructure.Repository;

namespace Workshop.Application.Tests.Identity
{
    public sealed class UserRepositoryTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly WorkshopContext _context;
        private readonly PasswordHasher<ApplicationUser> _passwordHasher = new PasswordHasher<ApplicationUser>();
        private readonly UserRepository _repository;

        public UserRepositoryTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<WorkshopContext>().UseSqlite(_connection).Options;
            _context = new WorkshopContext(options, new FakeCurrentUserService());
            _context.Database.EnsureCreated();

            _repository = new UserRepository(_context, _passwordHasher, new UpperInvariantLookupNormalizer());
        }

        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }

        [Fact]
        public void HasAnyUser_EmptyDatabase_IsFalse()
        {
            Assert.False(_repository.HasAnyUser());
        }

        [Fact]
        public void Create_SavesUserWithHashedPasswordAndRole()
        {
            _repository.Create("علی کاظمی", "manager", "manager-pass", Roles.ManagerId);
            _repository.SaveChanges();

            Assert.True(_repository.HasAnyUser());
            var user = _context.Users.Single();
            Assert.Equal("علی کاظمی", user.FullName);
            Assert.Equal("MANAGER", user.NormalizedUserName);
            Assert.NotEqual("manager-pass", user.PasswordHash);
            Assert.Equal(PasswordVerificationResult.Success, _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, "manager-pass"));
            Assert.False(string.IsNullOrEmpty(user.SecurityStamp));
            Assert.True(user.LockoutEnabled);
            Assert.True(_context.UserRoles.Any(x => x.UserId == user.Id && x.RoleId == Roles.ManagerId));
        }

        private sealed class FakeCurrentUserService : ICurrentUserService
        {
            public string UserName => "test";
        }
    }
}
