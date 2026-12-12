namespace Workshop.Domain.Common;

/// <summary>
/// Marks a transaction entity that is soft-deleted. The fields are filled only by AppDbContext.SaveChanges.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }

    DateTime? DeletedAt { get; }

    string? DeletedBy { get; }
}
