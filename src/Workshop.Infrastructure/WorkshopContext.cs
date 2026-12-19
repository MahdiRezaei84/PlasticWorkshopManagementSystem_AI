using _0_Framework.Application;
using _0_Framework.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.AdvanceTypeAgg;
using Workshop.Domain.ExpenseAgg;
using Workshop.Domain.ExpenseTypeAgg;
using Workshop.Domain.IncomingLoadAgg;
using Workshop.Domain.OutgoingLoadAgg;
using Workshop.Domain.PaymentAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.WorkerActivityAgg;
using Workshop.Domain.WorkerAdvanceAgg;
using Workshop.Infrastructure.Identity;

namespace Workshop.Infrastructure
{
    // IdentityDbContext adds the Identity tables (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) to the same database,
    // with long keys like every other table.
    public class WorkshopContext : IdentityDbContext<ApplicationUser, IdentityRole<long>, long>
    {
        #region dbsets
        public DbSet<ActivityType> ActivityTypes { get; set; }
        public DbSet<ProductType> ProductTypes { get; set; }
        public DbSet<AdvanceType> AdvanceTypes { get; set; }
        public DbSet<ExpenseType> ExpenseTypes { get; set; }
        public DbSet<Person> Persons { get; set; }
        public DbSet<WorkerActivity> WorkerActivities { get; set; }
        public DbSet<WorkerAdvance> WorkerAdvances { get; set; }
        public DbSet<IncomingLoad> IncomingLoads { get; set; }
        public DbSet<OutgoingLoad> OutgoingLoads { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        #endregion

        private readonly ICurrentUserService _currentUserService;

        public WorkshopContext(DbContextOptions<WorkshopContext> options, ICurrentUserService currentUserService) : base(options)
        {
            _currentUserService = currentUserService;
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity configures its tables first; our mappings come after, so they can add to them (e.g. role seed).
            base.OnModelCreating(builder);

            var assembly = typeof(WorkshopContext).Assembly;
            builder.ApplyConfigurationsFromAssembly(assembly);
        }

        public override int SaveChanges()
        {
            FillAuditAndSoftDeleteFields();
            return base.SaveChanges();
        }

        #region fill audit and soft delete fields
        // Added row: CreatedAt/By. Changed row: UpdatedAt/By.
        // A transaction whose Delete() was just called (IsDeleted is true but DeletedAt is still empty) gets
        // DeletedAt/By instead of UpdatedAt/By. A removed transaction is never really deleted: it becomes a soft delete.
        // Every row deleted in this save gets the same DeletedAt, so e.g. a load knows which worker activity was deleted with it.
        private void FillAuditAndSoftDeleteFields()
        {
            var userName = _currentUserService.UserName;
            var now = DateTime.Now;

            foreach (var entry in ChangeTracker.Entries<EntityBase>())
            {
                if (entry.State == EntityState.Added)
                    entry.Entity.SetCreated(userName);

                if (entry.State == EntityState.Modified)
                {
                    if (entry.Entity is ISoftDeletable deletedNow && deletedNow.IsDeleted && !deletedNow.DeletedAt.HasValue)
                        deletedNow.SetDeleted(userName, now);
                    else
                        entry.Entity.SetUpdated(userName);
                }

                if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable softDeletable)
                {
                    entry.State = EntityState.Modified;
                    softDeletable.SetDeleted(userName, now);
                }
            }
        }
        #endregion
    }
}
