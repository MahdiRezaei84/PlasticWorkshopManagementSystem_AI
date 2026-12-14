using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Infrastructure.Mapping
{
    // No seed rows: the user adds every product type from the settings page.
    public class ProductTypeMapping : IEntityTypeConfiguration<ProductType>
    {
        public void Configure(EntityTypeBuilder<ProductType> builder)
        {
            builder.ToTable("ProductTypes");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(ProductType.NameMaxLength).IsRequired();
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);

            builder.HasIndex(x => x.Name).IsUnique();
        }
    }
}
