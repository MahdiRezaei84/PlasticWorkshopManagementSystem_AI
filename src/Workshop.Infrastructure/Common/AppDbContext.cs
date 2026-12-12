using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Workshop.Application.Common;
using Workshop.Domain.Common;

namespace Workshop.Infrastructure.Common;

/// <summary>
/// The single DbContext. Fills audit and soft-delete fields and normalizes text on save;
/// hides soft-deleted rows with a global query filter; never cascades deletes.
/// Always created per operation through <see cref="UnitOfWorkFactory"/>.
/// </summary>
public class AppDbContext : DbContext
{
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser, TimeProvider timeProvider)
        : base(options)
    {
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplySaveRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ApplyGlobalModelRules(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private static void ApplyGlobalModelRules(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType) && entityType.BaseType is null)
            {
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(BuildNotDeletedFilter(entityType.ClrType));
            }
        }
    }

    private static LambdaExpression BuildNotDeletedFilter(Type entityClrType)
    {
        var entity = Expression.Parameter(entityClrType, "entity");
        var isDeleted = Expression.Property(entity, nameof(ISoftDeletable.IsDeleted));
        return Expression.Lambda(Expression.Not(isDeleted), entity);
    }

    private void ApplySaveRules()
    {
        ChangeTracker.DetectChanges();
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var userName = _currentUser.UserName;

        foreach (var entry in ChangeTracker.Entries().ToList())
        {
            if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable)
            {
                MarkSoftDeleted(entry, now, userName);
                continue;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                NormalizeText(entry);
            }

            if (entry.Entity is AuditableEntity)
            {
                FillAuditFields(entry, now, userName);
            }
        }
    }

    private static void MarkSoftDeleted(EntityEntry entry, DateTime now, string userName)
    {
        entry.State = EntityState.Unchanged;
        SetValue(entry, nameof(ISoftDeletable.IsDeleted), true);
        SetValue(entry, nameof(ISoftDeletable.DeletedAt), now);
        SetValue(entry, nameof(ISoftDeletable.DeletedBy), userName);
    }

    private static void FillAuditFields(EntityEntry entry, DateTime now, string userName)
    {
        if (entry.State == EntityState.Added)
        {
            SetValue(entry, nameof(AuditableEntity.CreatedAt), now);
            SetValue(entry, nameof(AuditableEntity.CreatedBy), userName);
        }
        else if (entry.State == EntityState.Modified)
        {
            entry.Property(nameof(AuditableEntity.CreatedAt)).IsModified = false;
            entry.Property(nameof(AuditableEntity.CreatedBy)).IsModified = false;
            SetValue(entry, nameof(AuditableEntity.UpdatedAt), now);
            SetValue(entry, nameof(AuditableEntity.UpdatedBy), userName);
        }
    }

    private static void NormalizeText(EntityEntry entry)
    {
        foreach (var property in entry.Properties)
        {
            if (property.Metadata.ClrType == typeof(string) && property.CurrentValue is string text)
            {
                var normalized = TextNormalizer.Normalize(text);
                if (!string.Equals(text, normalized, StringComparison.Ordinal))
                {
                    property.CurrentValue = normalized;
                }
            }
        }
    }

    private static void SetValue(EntityEntry entry, string propertyName, object? value)
    {
        entry.Property(propertyName).CurrentValue = value;
    }
}
