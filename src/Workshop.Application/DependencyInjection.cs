using Microsoft.Extensions.DependencyInjection;

namespace Workshop.Application;

public static class DependencyInjection
{
    /// <summary>Registers Application services. Each feature task adds its own services here.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
