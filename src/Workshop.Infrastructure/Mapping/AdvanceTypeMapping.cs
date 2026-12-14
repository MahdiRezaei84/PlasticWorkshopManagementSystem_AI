using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.AdvanceTypeAgg;

namespace Workshop.Infrastructure.Mapping
{
    // No seed rows: the user adds every advance type from the settings page.
    public class AdvanceTypeMapping : IEntityTypeConfiguration<AdvanceType>
    {
        public void Configure(EntityTypeBuilder<AdvanceType> builder)
        {
            builder.ToTable("AdvanceTypes");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(AdvanceType.NameMaxLength).IsRequired();
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);

            builder.HasIndex(x => x.Name).IsUnique();
        }
    }
}
