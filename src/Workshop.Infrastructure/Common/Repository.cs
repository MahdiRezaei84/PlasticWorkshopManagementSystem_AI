using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Workshop.Domain.Common;

namespace Workshop.Infrastructure.Common;

/// <summary>
/// Generic repository. Never saves: only <see cref="UnitOfWork.SaveChanges"/> does.
/// Removing a soft-deletable entity becomes a soft delete in <see cref="AppDbContext"/>.
/// </summary>
public class Repository<T> : IRepository<T>
    where T : BaseEntity
{
    public Repository(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Set = context.Set<T>();
    }

    protected DbSet<T> Set { get; }

    /// <summary>Returns a tracked entity, ready to be changed and saved.</summary>
    public T? GetById(long id) => Set.FirstOrDefault(entity => entity.Id == id);

    /// <summary>Read-only query for filtering, sorting and paging.</summary>
    public IQueryable<T> Query() => Set.AsNoTracking();

    public bool Exists(Expression<Func<T, bool>> predicate) => Set.Any(predicate);

    public void Add(T entity) => Set.Add(entity);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);
}
