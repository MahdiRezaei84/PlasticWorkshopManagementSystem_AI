using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.PersonAgg;

namespace Workshop.Infrastructure.Mapping
{
    // No seed rows. Names are not unique: two persons may have the same name.
    public class PersonMapping : IEntityTypeConfiguration<Person>
    {
        public void Configure(EntityTypeBuilder<Person> builder)
        {
            builder.ToTable("Persons");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.FullName).HasMaxLength(Person.FullNameMaxLength).IsRequired();
            builder.Property(x => x.Phone).HasMaxLength(Person.PhoneMaxLength);
            builder.Property(x => x.Description).HasMaxLength(Person.DescriptionMaxLength);
            builder.Property(x => x.OpeningBalance).HasColumnType("decimal(18,0)");
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);

            builder.HasIndex(x => x.FullName);
        }
    }
}
