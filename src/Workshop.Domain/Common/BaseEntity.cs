namespace Workshop.Domain.Common;

public abstract class BaseEntity
{
    protected BaseEntity()
    {
    }

    public long Id { get; private set; }
}
