namespace Workshop.Domain.Common;

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}
