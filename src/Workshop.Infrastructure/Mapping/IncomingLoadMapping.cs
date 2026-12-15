using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.IncomingLoadAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class IncomingLoadMapping : IEntityTypeConfiguration<IncomingLoad>
    {
        public void Configure(EntityTypeBuilder<IncomingLoad> builder)
        {
            builder.ToTable("IncomingLoads");
            builder.HasKey(x => x.Id);

            // WasteValue holds kilograms (Manual) or a percent with two decimals (Percent, e.g. 4.5),
            // so it is wider than decimal(5,2) to fit manual waste of a thousand kilograms or more.
            builder.Property(x => x.WasteValue).HasColumnType("decimal(9,2)");
            builder.Property(x => x.PricePerKg).HasColumnType("decimal(18,0)");
            builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(IncomingLoad.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The person statement and the list read one supplier's loads by date.
            builder.HasIndex(x => new { x.PersonId, x.Date });

            // Deleted loads are hidden from every query (and so from every calculation).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a person who has loads can never be deleted together with them.
            builder.HasOne(x => x.Person)
                .WithMany()
                .HasForeignKey(x => x.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            // The worker wage activity of the load (WorkerActivity.IncomingLoadId). Restrict: deleting is always a soft delete
            // done by IncomingLoad.Delete, never a cascade in the database.
            builder.HasMany(x => x.WorkerActivities)
                .WithOne()
                .HasForeignKey(x => x.IncomingLoadId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
