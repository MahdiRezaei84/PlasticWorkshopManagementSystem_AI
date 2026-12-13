using _0_Framework.Application;
using _0_Framework.Domain;
using Microsoft.EntityFrameworkCore;

namespace Workshop.Infrastructure
{
    public class WorkshopContext : DbContext
    {
        #region dbsets
        #endregion

        private readonly ICurrentUserService _currentUserService;

        public WorkshopContext(DbContextOptions<WorkshopContext> options, ICurrentUserService currentUserService) : base(options)
        {
            _currentUserService = currentUserService;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var assembly = typeof(WorkshopContext).Assembly;
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
            base.OnModelCreating(modelBuilder);
        }

        public override int SaveChanges()
        {
            FillAuditAndSoftDeleteFields();
            return base.SaveChanges();
        }

        #region fill audit and soft delete fields
        private void FillAuditAndSoftDeleteFields()
        {
            var userName = _currentUserService.UserName;

            foreach (var entry in ChangeTracker.Entries<EntityBase>())
            {
                if (entry.State == EntityState.Added)
                    entry.Entity.SetCreated(userName);

                if (entry.State == EntityState.Modified)
                    entry.Entity.SetUpdated(userName);

                if (entry.State == EntityState.Deleted && entry.Entity is ISoftDeletable softDeletable)
                {
                    entry.State = EntityState.Modified;
                    softDeletable.SetDeleted(userName);
                }
            }
        }
        #endregion
    }
}
