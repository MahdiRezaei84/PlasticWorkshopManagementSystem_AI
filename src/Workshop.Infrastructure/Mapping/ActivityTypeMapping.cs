using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.ActivityTypeAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class ActivityTypeMapping : IEntityTypeConfiguration<ActivityType>
    {
        private const string SortingName = "تفکیک";
        private const decimal SortingRatePerKg = 4300;
        private const string SeedUserName = "system";

        public void Configure(EntityTypeBuilder<ActivityType> builder)
        {
            builder.ToTable("ActivityTypes");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Name).HasMaxLength(ActivityType.NameMaxLength).IsRequired();
            builder.Property(x => x.DefaultRatePerKg).HasColumnType("decimal(18,0)");
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);

            builder.HasIndex(x => x.Name).IsUnique();

            #region seed
            // Only the system row "Sorting" is created by the migration, with a fixed Id, because the incoming load form
            // finds it through ActivityTypeIds.Sorting. Every other activity type is added by the user from the settings page.
            // The properties have private setters, so the seed row is given as an anonymous object; CreatedAt is fixed
            // so the migration does not change on every build.
            builder.HasData(new
            {
                Id = ActivityTypeIds.Sorting,
                Name = SortingName,
                DefaultRatePerKg = (decimal?)SortingRatePerKg,
                NeedsProductType = false,
                IsActive = true,
                CreatedAt = new DateTime(2026, 12, 13),
                CreatedBy = SeedUserName,
            });
            #endregion
        }
    }
}
