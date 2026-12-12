namespace Workshop.Domain.Common;

/// <summary>
/// Audit fields are filled only by AppDbContext.SaveChanges, never by services or forms.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAt { get; private set; }

    public string CreatedBy { get; private set; } = string.Empty;

    public DateTime? UpdatedAt { get; private set; }

    public string? UpdatedBy { get; private set; }
}
