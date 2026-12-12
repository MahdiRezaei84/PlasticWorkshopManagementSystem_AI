using System.Linq.Expressions;

namespace Workshop.Domain.Common;

/// <summary>
/// Operations shared by all repositories. Repositories never save; only the Unit of Work does.
/// </summary>
public interface IRepository<T>
    where T : BaseEntity
{
    T? GetById(long id);

    IQueryable<T> Query();

    bool Exists(Expression<Func<T, bool>> predicate);

    void Add(T entity);

    void Update(T entity);

    void Remove(T entity);
}
