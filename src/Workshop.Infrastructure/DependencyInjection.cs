using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Workshop.Application.Common;
using Workshop.Domain.Common;
using Workshop.Infrastructure.Common;

namespace Workshop.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Workshop";

    /// <summary>
    /// Registers the DbContext factory, Unit of Work and current user. The connection string comes only from
    /// User Secrets or environment variables (ConnectionStrings__Workshop).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set it with User Secrets or the ConnectionStrings__{ConnectionStringName} environment variable.");
        }

        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlServer(connectionString), ServiceLifetime.Scoped);
        services.AddScoped<IUnitOfWorkFactory, UnitOfWorkFactory>();
        return services;
    }
}
