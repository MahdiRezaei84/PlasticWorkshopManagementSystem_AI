using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Workshop.Infrastructure.Mapping
{
    // Seeds the two roles with fixed Ids. ConcurrencyStamp is fixed too, so the migration does not change on every build.
    public class RoleMapping : IEntityTypeConfiguration<IdentityRole<long>>
    {
        private const string ManagerConcurrencyStamp = "6c1f0a52-3b5e-4f0e-9a51-1d6e2f3c7a01";
        private const string AccountantConcurrencyStamp = "8d2e1b63-4c6f-4a1f-8b62-2e7f3a4d8b02";

        public void Configure(EntityTypeBuilder<IdentityRole<long>> builder)
        {
            builder.HasData(
                new IdentityRole<long>
                {
                    Id = Roles.ManagerId,
                    Name = Roles.Manager,
                    NormalizedName = Roles.Manager.ToUpperInvariant(),
                    ConcurrencyStamp = ManagerConcurrencyStamp,
                },
                new IdentityRole<long>
                {
                    Id = Roles.AccountantId,
                    Name = Roles.Accountant,
                    NormalizedName = Roles.Accountant.ToUpperInvariant(),
                    ConcurrencyStamp = AccountantConcurrencyStamp,
                });
        }
    }
}
