using Microsoft.EntityFrameworkCore;
using Workshop.Domain.Common;

namespace Workshop.Infrastructure.Common;

/// <summary>
/// Creates a Unit of Work with a fresh DbContext. Never inject AppDbContext as Scoped in Blazor Server.
/// </summary>
public sealed class UnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IDbContextFactory<AppDbContext> _contextFactory;

    public UnitOfWorkFactory(IDbContextFactory<AppDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public IUnitOfWork Create() => new UnitOfWork(_contextFactory.CreateDbContext());
}
