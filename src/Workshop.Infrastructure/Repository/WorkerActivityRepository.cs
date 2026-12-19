using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Infrastructure.Repository
{
    public class WorkerActivityRepository : RepositoryBase<long, WorkerActivity>, IWorkerActivityRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public WorkerActivityRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        // A fixed-amount activity is recognized by having no weight, no rate and an amount.
        public EditWorkerActivity GetDetails(long id)
        {
            return _context.WorkerActivities.Select(x => new EditWorkerActivity
            {
                Id = x.Id,
                Date = x.Date,
                WorkerId = x.WorkerId,
                ActivityTypeId = x.ActivityTypeId,
                ProductTypeId = x.ProductTypeId,
                IsFixedAmount = !x.Weight.HasValue && !x.RatePerKg.HasValue && x.Amount.HasValue,
                Weight = x.Weight,
                RatePerKg = x.RatePerKg,
                Amount = x.Amount,
                Description = x.Description,
                IncomingLoadId = x.IncomingLoadId,
                OutgoingLoadId = x.OutgoingLoadId,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row.
        public WorkerActivity GetDeleted(long id)
        {
            return _context.WorkerActivities.IgnoreQueryFilters().FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region get by ids
        // The activities chosen on the finalization page; deleted ones are hidden by the query filter, so they are not found.
        public List<WorkerActivity> GetByIds(List<long> ids)
        {
            return _context.WorkerActivities.Where(x => ids.Contains(x.Id)).ToList();
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted activities are hidden by the query filter; the "deleted" list turns it off and shows only those.
        public PagedResult<WorkerActivityViewModel> Search(WorkerActivitySearchModel searchModel)
        {
            var activities = _context.WorkerActivities.AsQueryable();
            if (searchModel.IsDeleted)
                activities = _context.WorkerActivities.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(activities, searchModel);
            if (searchModel.IsDeleted)
                query = OnlyDeletedWithTheirLoad(query, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new WorkerActivityViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    WorkerId = x.WorkerId,
                    WorkerName = x.Worker.FullName,
                    ActivityTypeId = x.ActivityTypeId,
                    ActivityTypeName = x.ActivityType.Name,
                    ProductTypeId = x.ProductTypeId,
                    ProductTypeName = x.ProductType.Name,
                    Weight = x.Weight,
                    RatePerKg = x.RatePerKg,
                    Amount = x.Amount,
                    IsFixedAmount = !x.Weight.HasValue && !x.RatePerKg.HasValue && x.Amount.HasValue,
                    IsFinalized = x.Amount.HasValue,
                    UnfinalizedReason = x.Amount.HasValue ? null
                        : !x.Weight.HasValue && !x.RatePerKg.HasValue ? UnfinalizedReason.WeightAndRateMissing
                        : !x.Weight.HasValue ? UnfinalizedReason.WeightMissing
                        : UnfinalizedReason.RateMissing,
                    Description = x.Description,
                    IncomingLoadId = x.IncomingLoadId,
                    OutgoingLoadId = x.OutgoingLoadId,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                    IsDeleted = x.IsDeleted,
                    DeletedAt = x.DeletedAt.HasValue ? PersianDate.ToPersianString(x.DeletedAt.Value) : null,
                    DeletedBy = x.DeletedBy,
                })
                .ToList();

            return new PagedResult<WorkerActivityViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region deleted with their load
        // The deleted activities of one deleted load or sale (its details panel in the "deleted" list): only the one deleted
        // together with it (same DeletedAt, as in IncomingLoad.Restore), not an activity that was unticked earlier.
        private IQueryable<WorkerActivity> OnlyDeletedWithTheirLoad(IQueryable<WorkerActivity> query, WorkerActivitySearchModel searchModel)
        {
            if (searchModel.IncomingLoadId.HasValue)
            {
                var loads = _context.IncomingLoads.IgnoreQueryFilters();
                query = query.Where(x => loads.Any(l => l.Id == x.IncomingLoadId && l.DeletedAt == x.DeletedAt));
            }

            if (searchModel.OutgoingLoadId.HasValue)
            {
                var sales = _context.OutgoingLoads.IgnoreQueryFilters();
                query = query.Where(x => sales.Any(s => s.Id == x.OutgoingLoadId && s.DeletedAt == x.DeletedAt));
            }

            return query;
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the worker, activity type and product type names.
        // Both dates include their own day.
        private static IQueryable<WorkerActivity> Filter(IQueryable<WorkerActivity> query, WorkerActivitySearchModel searchModel)
        {
            if (searchModel.WorkerId.HasValue)
                query = query.Where(x => x.WorkerId == searchModel.WorkerId.Value);

            if (searchModel.ActivityTypeId.HasValue)
                query = query.Where(x => x.ActivityTypeId == searchModel.ActivityTypeId.Value);

            if (searchModel.IncomingLoadId.HasValue)
                query = query.Where(x => x.IncomingLoadId == searchModel.IncomingLoadId.Value);

            if (searchModel.OutgoingLoadId.HasValue)
                query = query.Where(x => x.OutgoingLoadId == searchModel.OutgoingLoadId.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.Worker.FullName.Contains(searchModel.Text)
                    || x.ActivityType.Name.Contains(searchModel.Text) || x.ProductType.Name.Contains(searchModel.Text));

            if (searchModel.IsFinalized.HasValue)
                query = query.Where(x => x.Amount.HasValue == searchModel.IsFinalized.Value);

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<WorkerActivity> Sort(IQueryable<WorkerActivity> query, WorkerActivitySearchModel searchModel)
        {
            if (searchModel.SortBy == WorkerActivitySearchModel.SortByWeight)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Weight).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Weight).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == WorkerActivitySearchModel.SortByAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Amount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Amount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == WorkerActivitySearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
