using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.WorkerAdvanceAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class WorkerAdvanceMapping : IEntityTypeConfiguration<WorkerAdvance>
    {
        public void Configure(EntityTypeBuilder<WorkerAdvance> builder)
        {
            builder.ToTable("WorkerAdvances");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Amount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(WorkerAdvance.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The wage ledger reads one worker's advances by date.
            builder.HasIndex(x => new { x.WorkerId, x.Date });

            // Deleted advances are hidden from every query (and so from every calculation).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a person or a type that has advances can never be deleted together with them.
            builder.HasOne(x => x.Worker)
                .WithMany()
                .HasForeignKey(x => x.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.AdvanceType)
                .WithMany()
                .HasForeignKey(x => x.AdvanceTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
