using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.OutgoingLoadAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class OutgoingLoadMapping : IEntityTypeConfiguration<OutgoingLoad>
    {
        public void Configure(EntityTypeBuilder<OutgoingLoad> builder)
        {
            builder.ToTable("OutgoingLoads");
            builder.HasKey(x => x.Id);

            // LossValue holds kilograms (Manual) or a percent with two decimals (Percent, e.g. 4.5), like an incoming
            // load's WasteValue, so it is wider than decimal(5,2) to fit a manual loss of a thousand kilograms or more.
            builder.Property(x => x.LossValue).HasColumnType("decimal(9,2)");
            builder.Property(x => x.PricePerKg).HasColumnType("decimal(18,0)");
            builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(OutgoingLoad.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The person statement and the list read one buyer's sales by date.
            builder.HasIndex(x => new { x.PersonId, x.Date });

            // Deleted sales are hidden from every query (and so from every calculation).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a person or a product type that has sales can never be deleted together with them.
            builder.HasOne(x => x.Person)
                .WithMany()
                .HasForeignKey(x => x.PersonId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.ProductType)
                .WithMany()
                .HasForeignKey(x => x.ProductTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            // The worker wage activity of the sale (WorkerActivity.OutgoingLoadId). Restrict: deleting is always a soft delete
            // done by OutgoingLoad.Delete, never a cascade in the database.
            builder.HasMany(x => x.WorkerActivities)
                .WithOne()
                .HasForeignKey(x => x.OutgoingLoadId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
