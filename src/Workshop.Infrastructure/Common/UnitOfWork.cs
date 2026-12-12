using Workshop.Domain.Common;

namespace Workshop.Infrastructure.Common;

/// <summary>
/// One operation = one Unit of Work = one DbContext. All changes are saved together by <see cref="SaveChanges"/>.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly Dictionary<Type, object> _repositories = new();

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IRepository<T> Repository<T>()
        where T : BaseEntity
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
        {
            repository = new Repository<T>(_context);
            _repositories[typeof(T)] = repository;
        }

        return (IRepository<T>)repository;
    }

    public int SaveChanges() => _context.SaveChanges();

    public void Dispose() => _context.Dispose();
}
