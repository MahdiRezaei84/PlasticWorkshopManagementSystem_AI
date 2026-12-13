using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Infrastructure.Identity;

namespace Workshop.Infrastructure.Mapping
{
    public class ApplicationUserMapping : IEntityTypeConfiguration<ApplicationUser>
    {
        private const int FullNameMaxLength = 100;

        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(x => x.FullName).HasMaxLength(FullNameMaxLength).IsRequired();

            // Identity already has this relation (AspNetUserRoles.UserId); here it only gets the UserRoles navigation.
            // Identity tables keep Identity's own delete rules; users are deactivated, never deleted.
            builder.HasMany(x => x.UserRoles)
                .WithOne()
                .HasForeignKey(x => x.UserId)
                .IsRequired();
        }
    }
}
