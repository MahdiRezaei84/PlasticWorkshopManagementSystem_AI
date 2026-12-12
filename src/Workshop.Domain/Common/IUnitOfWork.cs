namespace Workshop.Domain.Common;

/// <summary>
/// One operation = one Unit of Work = one DbContext. Feature repositories are added by their own tasks.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IRepository<T> Repository<T>()
        where T : BaseEntity;

    int SaveChanges();
}
