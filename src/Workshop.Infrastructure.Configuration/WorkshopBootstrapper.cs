using _0_Framework.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Workshop.Infrastructure;

namespace Workshop.Infrastructure.Configuration
{
    public class WorkshopBootstrapper
    {
        public static void Configure(IServiceCollection services, string connectionString)
        {
            #region currentUser
            services.AddHttpContextAccessor();
            services.AddTransient<ICurrentUserService, CurrentUserService>();
            #endregion

            services.AddDbContext<WorkshopContext>(x => x.UseSqlServer(connectionString), ServiceLifetime.Transient);
        }
    }
}
