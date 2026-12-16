using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Workshop.Application.Contracts.OutgoingLoad;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.OutgoingLoadAgg;

namespace Workshop.Infrastructure.Repository
{
    public class OutgoingLoadRepository : RepositoryBase<long, OutgoingLoad>, IOutgoingLoadRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public OutgoingLoadRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        // WorkerWage is empty (not ticked) when the sale has no worker wage activity.
        public EditOutgoingLoad GetDetails(long id)
        {
            var sale = _context.OutgoingLoads.Select(x => new EditOutgoingLoad
            {
                Id = x.Id,
                Date = x.Date,
                PersonId = x.PersonId,
                ProductTypeId = x.ProductTypeId,
                GrossWeight = x.GrossWeight,
                TareWeight = x.TareWeight,
                NetWeight = x.NetWeight,
                LossMode = x.LossMode,
                LossValue = x.LossValue,
                PricePerKg = x.PricePerKg,
                IsTotalAmountManual = x.IsTotalAmountManual,
                TotalAmount = x.TotalAmount,
                Description = x.Description,
            }).FirstOrDefault(x => x.Id == id);
            if (sale == null)
                return null;

            var workerWage = _context.WorkerActivities
                .Where(x => x.OutgoingLoadId == id)
                .Select(x => new WorkerWage
                {
                    HasWorkerWage = true,
                    WorkerId = x.WorkerId,
                    ActivityTypeId = x.ActivityTypeId,
                    RatePerKg = x.RatePerKg,
                }).FirstOrDefault();
            if (workerWage != null)
                sale.WorkerWage = workerWage;

            return sale;
        }
        #endregion

        #region get with worker activity
        // The sale with its worker wage activity (the deleted ones are hidden by the query filter), for editing and deleting.
        public OutgoingLoad GetWithWorkerActivity(long id)
        {
            return _context.OutgoingLoads.Include(x => x.WorkerActivities).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region get deleted
        // The query filter hides deleted rows, so restoring needs IgnoreQueryFilters to find the row
        // and the worker activity that was deleted with it.
        public OutgoingLoad GetDeleted(long id)
        {
            return _context.OutgoingLoads.IgnoreQueryFilters()
                .Include(x => x.WorkerActivities)
                .FirstOrDefault(x => x.Id == id && x.IsDeleted);
        }
        #endregion

        #region get by ids
        // The sales chosen on the finalization page; deleted ones are hidden by the query filter, so they are not found.
        public List<OutgoingLoad> GetByIds(List<long> ids)
        {
            return _context.OutgoingLoads.Where(x => ids.Contains(x.Id)).ToList();
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        // Deleted sales are hidden by the query filter; the "deleted" list turns it off and shows only those.
        public PagedResult<OutgoingLoadViewModel> Search(OutgoingLoadSearchModel searchModel)
        {
            var sales = _context.OutgoingLoads.AsQueryable();
            if (searchModel.IsDeleted)
                sales = _context.OutgoingLoads.IgnoreQueryFilters().Where(x => x.IsDeleted);

            var query = Filter(sales, searchModel);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new OutgoingLoadViewModel
                {
                    Id = x.Id,
                    Date = PersianDate.ToPersianString(x.Date),
                    PersonId = x.PersonId,
                    PersonName = x.Person.FullName,
                    ProductTypeId = x.ProductTypeId,
                    ProductTypeName = x.ProductType.Name,
                    GrossWeight = x.GrossWeight,
                    TareWeight = x.TareWeight,
                    NetWeight = x.NetWeight,
                    LossMode = x.LossMode,
                    LossValue = x.LossValue,
                    LossWeight = x.LossWeight,
                    PayableWeight = x.PayableWeight,
                    PricePerKg = x.PricePerKg,
                    TotalAmount = x.TotalAmount,
                    IsTotalAmountManual = x.IsTotalAmountManual,
                    IsFinalized = x.NetWeight.HasValue && x.LossMode.HasValue && x.PricePerKg.HasValue,
                    // Each missing value adds its flag (see OutgoingLoadUnfinalizedReason); nothing missing = final.
                    UnfinalizedReason = x.NetWeight.HasValue && x.LossMode.HasValue && x.PricePerKg.HasValue ? null
                        : (OutgoingLoadUnfinalizedReason?)(
                            (x.NetWeight.HasValue ? 0 : (int)OutgoingLoadUnfinalizedReason.WeightMissing)
                            | (x.LossMode.HasValue ? 0 : (int)OutgoingLoadUnfinalizedReason.LossMissing)
                            | (x.PricePerKg.HasValue ? 0 : (int)OutgoingLoadUnfinalizedReason.PriceMissing)),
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

            return new PagedResult<OutgoingLoadViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get summary
        // Deleted sales are left out by the query filter. Unfinalized sales have no total amount, so they add nothing
        // to the month total (as in the balance) and are counted separately.
        // The month's amounts are added up after ToList because SQLite (used by the tests)
        // cannot add decimals in the database. One month of sales is a short list.
        public OutgoingLoadSummaryViewModel GetSummary(DateTime today, DateTime monthStart)
        {
            var tomorrow = today.AddDays(1);
            var todaySales = _context.OutgoingLoads.Where(x => x.Date >= today && x.Date < tomorrow);

            return new OutgoingLoadSummaryViewModel
            {
                TodayCount = todaySales.Count(),
                TodayNetWeight = todaySales.Sum(x => x.NetWeight) ?? 0,
                MonthTotalAmount = _context.OutgoingLoads
                    .Where(x => x.Date >= monthStart && x.Date < tomorrow && x.TotalAmount.HasValue)
                    .Select(x => x.TotalAmount.Value)
                    .ToList()
                    .Sum(),
                UnfinalizedCount = _context.OutgoingLoads.Count(x => !x.NetWeight.HasValue || !x.LossMode.HasValue || !x.PricePerKg.HasValue),
            };
        }
        #endregion

        #region filter
        // Text is looked for in the notes and in the buyer's name. Both dates include their own day.
        private static IQueryable<OutgoingLoad> Filter(IQueryable<OutgoingLoad> query, OutgoingLoadSearchModel searchModel)
        {
            if (searchModel.PersonId.HasValue)
                query = query.Where(x => x.PersonId == searchModel.PersonId.Value);

            if (searchModel.ProductTypeId.HasValue)
                query = query.Where(x => x.ProductTypeId == searchModel.ProductTypeId.Value);

            if (searchModel.FromDate.HasValue)
                query = query.Where(x => x.Date >= searchModel.FromDate.Value.Date);

            if (searchModel.ToDate.HasValue)
                query = query.Where(x => x.Date < searchModel.ToDate.Value.Date.AddDays(1));

            if (!string.IsNullOrWhiteSpace(searchModel.Text))
                query = query.Where(x => x.Description.Contains(searchModel.Text) || x.Person.FullName.Contains(searchModel.Text));

            if (searchModel.IsFinalized.HasValue)
                query = query.Where(x => (x.NetWeight.HasValue && x.LossMode.HasValue && x.PricePerKg.HasValue) == searchModel.IsFinalized.Value);

            return query;
        }
        #endregion

        #region sort
        // Without a chosen column: newest first. Id is the last key so paging is stable.
        private static IOrderedQueryable<OutgoingLoad> Sort(IQueryable<OutgoingLoad> query, OutgoingLoadSearchModel searchModel)
        {
            if (searchModel.SortBy == OutgoingLoadSearchModel.SortByNetWeight)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.NetWeight).ThenBy(x => x.Id);

                return query.OrderBy(x => x.NetWeight).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == OutgoingLoadSearchModel.SortByPricePerKg)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.PricePerKg).ThenBy(x => x.Id);

                return query.OrderBy(x => x.PricePerKg).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == OutgoingLoadSearchModel.SortByTotalAmount)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.TotalAmount).ThenBy(x => x.Id);

                return query.OrderBy(x => x.TotalAmount).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == OutgoingLoadSearchModel.SortByDate && !searchModel.IsSortDescending)
                return query.OrderBy(x => x.Date).ThenBy(x => x.Id);

            return query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id);
        }
        #endregion
    }
}
