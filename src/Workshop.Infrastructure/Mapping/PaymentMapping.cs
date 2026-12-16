using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.PaymentAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class PaymentMapping : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("Payments");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Amount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(Payment.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The person balance and statement read one person's payments by date.
            builder.HasIndex(x => new { x.PersonId, x.Date });

            // Deleted payments are hidden from every query (and so from every calculation).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a person who has payments can never be deleted together with them.
            builder.HasOne(x => x.Person)
                .WithMany()
                .HasForeignKey(x => x.PersonId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
