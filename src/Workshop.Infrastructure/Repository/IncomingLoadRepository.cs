using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.IncomingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.IncomingLoadAgg;

namespace Workshop.Infrastructure.Repository
{
    public class IncomingLoadRepository : RepositoryBase<long, IncomingLoad>, IIncomingLoadRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public IncomingLoadRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        // WorkerWage is empty (not ticked) when the load has no worker wage activity.
        public EditIncomingLoad GetDetails(long id)
        {
            var load = _context.IncomingLoads.Select(x => new EditIncomingLoad
            {
                Id = x.Id,
                Date = x.Date,
                PersonId = x.PersonId,
                GrossWeight = x.GrossWeight,
                TareWeight = x.TareWeight,
                NetWeight = x.NetWeight,
                WasteMode = x.WasteMode,
                WasteValue = x.WasteValue,
                PricePerKg = x.PricePerKg,
                IsTotalAmountManual = x.IsTotalAmountManual,
                TotalAmount = x.TotalAmount,
                Description = x.Description,
            }).FirstOrDefault(x => x.Id == id);
            if (load == null)
                return null;

            var workerWage = _context.WorkerActivities
                .Where(x => x.IncomingLoadId == id)
                .Select(x => new WorkerWage
                {
                    HasWorkerWage = true,
                    WorkerId = x.WorkerId,
                    ActivityTypeId = x.ActivityTypeId,
                    ProductTypeId = x.ProductTypeId,
                    RatePerKg = x.RatePerKg,
                }).FirstOrDefault();
            if (workerWage != null)
                load.WorkerWage = workerWage;

            return load;
        }
        #endregion

        #region get with worker activity
        // The load with its worker wage activity (the deleted ones are hidden by the query filter), for editing and deleting.
        public IncomingLoad GetWithWorkerActivity(long id)
        {
            return _context.IncomingLoads.Include(x => x.WorkerActivities).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row
        // and the worker activity that was deleted with it.
        public IncomingLoad GetDeleted(long id)
        {
            return _context.IncomingLoads.IgnoreQueryFilters()
                .Include(x => x.WorkerActivities)
                .FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region get by ids
        // The loads chosen on the finalization page; deleted ones are hidden by the query filter, so they are not found.
        public List<IncomingLoad> GetByIds(List<long> ids)
        {
            return _context.IncomingLoads.Where(x => ids.Contains(x.Id)).ToList();
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted loads are hidden by the query filter; the "deleted" list turns it off and shows only those.
        // WorkerName: the worker of the load's wage activity. An unticked (deleted) activity does not count; a deleted
        // load shows the activity deleted together with it (same DeletedAt, as in IncomingLoad.Restore).
        public PagedResult<IncomingLoadViewModel> Search(IncomingLoadSearchModel searchModel)
        {
            var loads = _context.IncomingLoads.AsQueryable();
            if (searchModel.IsDeleted)
                loads = _context.IncomingLoads.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(loads, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new IncomingLoadViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    PersonId = x.PersonId,
                    PersonName = x.Person.FullName,
                    WorkerName = x.WorkerActivities
                        .Where(a => !a.IsDeleted || (x.IsDeleted && a.DeletedAt == x.DeletedAt))
                        .Select(a => a.Worker.FullName)
                        .FirstOrDefault(),
                    GrossWeight = x.GrossWeight,
                    TareWeight = x.TareWeight,
                    NetWeight = x.NetWeight,
                    WasteMode = x.WasteMode,
                    WasteValue = x.WasteValue,
                    WasteWeight = x.WasteWeight,
                    PayableWeight = x.PayableWeight,
                    PricePerKg = x.PricePerKg,
                    TotalAmount = x.TotalAmount,
                    IsTotalAmountManual = x.IsTotalAmountManual,
                    IsFinalized = x.NetWeight.HasValue && x.WasteMode.HasValue && x.PricePerKg.HasValue,
                    // Each missing value adds its flag (see IncomingLoadUnfinalizedReason); nothing missing = final.
                    UnfinalizedReason = x.NetWeight.HasValue && x.WasteMode.HasValue && x.PricePerKg.HasValue ? null
                        : (IncomingLoadUnfinalizedReason?)(
                            (x.NetWeight.HasValue ? 0 : (int)IncomingLoadUnfinalizedReason.WeightMissing)
                            | (x.WasteMode.HasValue ? 0 : (int)IncomingLoadUnfinalizedReason.WasteMissing)
                            | (x.PricePerKg.HasValue ? 0 : (int)IncomingLoadUnfinalizedReason.PriceMissing)),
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

            return new PagedResult<IncomingLoadViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get summary
        // Deleted loads are left out by the query filter. Unfinalized loads have no total amount, so they add nothing
        // to the month total (as in the balance) and are counted separately.
        // The month's amounts are added up after ToList because SQLite (used by the tests)
        // cannot add decimals in the database. One month of loads is a short list.
        public IncomingLoadSummaryViewModel GetSummary(DateTime today, DateTime monthStart)
        {
            var tomorrow = today.AddDays(1);
            var todayLoads = _context.IncomingLoads.Where(x => x.Date >= today && x.Date < tomorrow);

            return new IncomingLoadSummaryViewModel
            {
                TodayCount = todayLoads.Count(),
                TodayNetWeight = todayLoads.Sum(x => x.NetWeight) ?? 0,
                MonthTotalAmount = _context.IncomingLoads
                    .Where(x => x.Date >= monthStart && x.Date < tomorrow && x.TotalAmount.HasValue)
                    .Select(x => x.TotalAmount.Value)
                    .ToList()
                    .Sum(),
                UnfinalizedCount = _context.IncomingLoads.Count(x => !x.NetWeight.HasValue || !x.WasteMode.HasValue || !x.PricePerKg.HasValue),
            };
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the supplier's name. Both dates include their own day.
        private static IQueryable<IncomingLoad> Filter(IQueryable<IncomingLoad> query, IncomingLoadSearchModel searchModel)
        {
            if (searchModel.PersonId.HasValue)
                query = query.Where(x => x.PersonId == searchModel.PersonId.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.Person.FullName.Contains(searchModel.Text));

            if (searchModel.IsFinalized.HasValue)
                query = query.Where(x => (x.NetWeight.HasValue && x.WasteMode.HasValue && x.PricePerKg.HasValue) == searchModel.IsFinalized.Value);

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<IncomingLoad> Sort(IQueryable<IncomingLoad> query, IncomingLoadSearchModel searchModel)
        {
            if (searchModel.SortBy == IncomingLoadSearchModel.SortByNetWeight)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.NetWeight).ThenBy(x => x.Id);

                return query.OrderBy(x => x.NetWeight).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == IncomingLoadSearchModel.SortByPricePerKg)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.PricePerKg).ThenBy(x => x.Id);

                return query.OrderBy(x => x.PricePerKg).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == IncomingLoadSearchModel.SortByTotalAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.TotalAmount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.TotalAmount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == IncomingLoadSearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
