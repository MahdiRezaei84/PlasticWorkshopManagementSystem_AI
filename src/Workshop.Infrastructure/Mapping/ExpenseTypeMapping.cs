using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Infrastructure.Mapping
{
    // No seed rows: the user adds every expense type from the settings page.
    public class ExpenseTypeMapping : IEntityTypeConfiguration<ExpenseType>
    {
        public void Configure(EntityTypeBuilder<ExpenseType> builder)
        {
            builder.ToTable("ExpenseTypes");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(ExpenseType.NameMaxLength).IsRequired();
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);

            builder.HasIndex(x => x.Name).IsUnique();
        }
    }
}
