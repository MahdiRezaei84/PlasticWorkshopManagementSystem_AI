using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.ActivityType;
using Workshop.Domain.ActivityTypeAgg;

namespace Workshop.Infrastructure.Repository
{
    public class ActivityTypeRepository : RepositoryBase<long, ActivityType>, IActivityTypeRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public ActivityTypeRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditActivityType GetDetails(long id)
        {
            return _context.ActivityTypes.Select(x => new EditActivityType
            {
                Id = x.Id,
                Name = x.Name,
                DefaultRatePerKg = x.DefaultRatePerKg,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        public PagedResult<ActivityTypeViewModel> Search(ActivityTypeSearchModel searchModel)
        {
            var query = _context.ActivityTypes.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchModel.Name))
                query = query.Where(x => x.Name.Contains(searchModel.Name));

            if (searchModel.IsActive.HasValue)
                query = query.Where(x => x.IsActive == searchModel.IsActive.Value);

            var totalCount = query.Count();
            var page = Math.Max(searchModel.Page, PagingDefaults.FirstPage);
            var pageSize = Math.Clamp(searchModel.PageSize, 1, PagingDefaults.MaxPageSize);

            var items = Sort(query, searchModel)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ActivityTypeViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    DefaultRatePerKg = x.DefaultRatePerKg,
                    IsActive = x.IsActive,
                    IsSystem = x.Id == ActivityTypeIds.Sorting,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                })
                .ToList();

            return new PagedResult<ActivityTypeViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region sort
        // Without a chosen column: active types first, then by name. Id is the last key so paging is stable.
        private static IOrderedQueryable<ActivityType> Sort(IQueryable<ActivityType> query, ActivityTypeSearchModel searchModel)
        {
            if (searchModel.SortBy == ActivityTypeSearchModel.SortByName)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Name).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Name).ThenBy(x => x.Id);
            }

            if (searchModel.SortBy == ActivityTypeSearchModel.SortByDefaultRate)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.DefaultRatePerKg).ThenBy(x => x.Id);

                return query.OrderBy(x => x.DefaultRatePerKg).ThenBy(x => x.Id);
            }

            return query.OrderByDescending(x => x.IsActive).ThenBy(x => x.Name).ThenBy(x => x.Id);
        }
        #endregion
    }
}
