using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class WorkerActivityMapping : IEntityTypeConfiguration<WorkerActivity>
    {
        public void Configure(EntityTypeBuilder<WorkerActivity> builder)
        {
            builder.ToTable("WorkerActivities");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.RatePerKg).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Amount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(WorkerActivity.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The wage ledger reads one worker's activities by date.
            builder.HasIndex(x => new { x.WorkerId, x.Date });

            // Deleted activities are hidden from every query (and so from every calculation).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a person or a type that has activities can never be deleted together with them.
            builder.HasOne(x => x.Worker)
                .WithMany()
                .HasForeignKey(x => x.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ActivityType)
                .WithMany()
                .HasForeignKey(x => x.ActivityTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ProductType)
                .WithMany()
                .HasForeignKey(x => x.ProductTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
