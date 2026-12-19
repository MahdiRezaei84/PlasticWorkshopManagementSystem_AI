using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Workshop.Domain.ExpenseAgg;

namespace Workshop.Infrastructure.Mapping
{
    public class ExpenseMapping : IEntityTypeConfiguration<Expense>
    {
        public void Configure(EntityTypeBuilder<Expense> builder)
        {
            builder.ToTable("Expenses");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.Amount).HasColumnType("decimal(18,0)");
            builder.Property(x => x.Description).HasMaxLength(Expense.DescriptionMaxLength);
            builder.Property(x => x.CreatedBy).HasMaxLength(256);
            builder.Property(x => x.UpdatedBy).HasMaxLength(256);
            builder.Property(x => x.DeletedBy).HasMaxLength(256);

            // The list and the month total read expenses by date.
            builder.HasIndex(x => x.Date);

            // Deleted expenses are hidden from every query (and so from every total).
            builder.HasQueryFilter(x => !x.IsDeleted);

            #region relation
            // Restrict: a type that has expenses can never be deleted together with them.
            builder.HasOne(x => x.ExpenseType)
                .WithMany()
                .HasForeignKey(x => x.ExpenseTypeId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion
        }
    }
}
