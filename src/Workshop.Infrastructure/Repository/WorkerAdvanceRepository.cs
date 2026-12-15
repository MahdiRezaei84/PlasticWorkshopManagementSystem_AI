using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.WorkerAdvance;
using Workshop.Domain.WorkerAdvanceAgg;

namespace Workshop.Infrastructure.Repository
{
    public class WorkerAdvanceRepository : RepositoryBase<long, WorkerAdvance>, IWorkerAdvanceRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public WorkerAdvanceRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditWorkerAdvance GetDetails(long id)
        {
            return _context.WorkerAdvances.Select(x => new EditWorkerAdvance
            {
                Id = x.Id,
                Date = x.Date,
                WorkerId = x.WorkerId,
                AdvanceTypeId = x.AdvanceTypeId,
                Amount = x.Amount,
                Description = x.Description,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row.
        public WorkerAdvance GetDeleted(long id)
        {
            return _context.WorkerAdvances.IgnoreQueryFilters().FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted advances are hidden by the query filter; the "deleted" list turns it off and shows only those.
        public PagedResult<WorkerAdvanceViewModel> Search(WorkerAdvanceSearchModel searchModel)
        {
            var advances = _context.WorkerAdvances.AsQueryable();
            if (searchModel.IsDeleted)
                advances = _context.WorkerAdvances.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(advances, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new WorkerAdvanceViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    WorkerId = x.WorkerId,
                    WorkerName = x.Worker.FullName,
                    AdvanceTypeId = x.AdvanceTypeId,
                    AdvanceTypeName = x.AdvanceType.Name,
                    Amount = x.Amount,
                    Description = x.Description,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                    IsDeleted = x.IsDeleted,
                    DeletedAt = x.DeletedAt.HasValue ? PersianDate.ToPersianString(x.DeletedAt.Value) : null,
                    DeletedBy = x.DeletedBy,
                })
                .ToList();

            return new PagedResult<WorkerAdvanceViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the worker and advance type names. Both dates include their own day.
        private static IQueryable<WorkerAdvance> Filter(IQueryable<WorkerAdvance> query, WorkerAdvanceSearchModel searchModel)
        {
            if (searchModel.WorkerId.HasValue)
                query = query.Where(x => x.WorkerId == searchModel.WorkerId.Value);

            if (searchModel.AdvanceTypeId.HasValue)
                query = query.Where(x => x.AdvanceTypeId == searchModel.AdvanceTypeId.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.Worker.FullName.Contains(searchModel.Text)
                    || x.AdvanceType.Name.Contains(searchModel.Text));

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<WorkerAdvance> Sort(IQueryable<WorkerAdvance> query, WorkerAdvanceSearchModel searchModel)
        {
            if (searchModel.SortBy == WorkerAdvanceSearchModel.SortByAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Amount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Amount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == WorkerAdvanceSearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
