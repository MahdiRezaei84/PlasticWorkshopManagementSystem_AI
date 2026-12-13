using _0_Framework.Application;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Workshop.Application;
using Workshop.Application.Contracts.Account;
using Workshop.Infrastructure;
using Workshop.Infrastructure.Identity;

namespace Workshop.Infrastructure.Configuration
{
    public class WorkshopBootstrapper
    {
        private const int MinimumPasswordLength = 8;

        public static void Configure(IServiceCollection services, string connectionString)
        {
            #region currentUser
            services.AddHttpContextAccessor();
            services.AddTransient<ICurrentUserService, CurrentUserService>();
            #endregion

            services.AddDbContext<WorkshopContext>(x => x.UseSqlServer(connectionString), ServiceLifetime.Transient);

            #region identity
            // Passwords: at least 8 characters, nothing else forced (PRD §12); Identity stores only the hash.
            services.AddIdentity<ApplicationUser, IdentityRole<long>>(options =>
                {
                    options.Password.RequiredLength = MinimumPasswordLength;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.User.RequireUniqueEmail = false;
                })
                .AddEntityFrameworkStores<WorkshopContext>();

            services.AddTransient<IdentitySeeder>();
            #endregion

            #region account
            services.AddTransient<IAccountApplication, AccountApplication>();
            #endregion
        }
    }
}
