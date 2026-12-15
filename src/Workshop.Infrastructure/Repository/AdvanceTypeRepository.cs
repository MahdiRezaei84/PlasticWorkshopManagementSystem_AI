using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.AdvanceType;
using Workshop.Domain.AdvanceTypeAgg;

namespace Workshop.Infrastructure.Repository
{
    public class AdvanceTypeRepository : RepositoryBase<long, AdvanceType>, IAdvanceTypeRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public AdvanceTypeRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditAdvanceType GetDetails(long id)
        {
            return _context.AdvanceTypes.Select(x => new EditAdvanceType
            {
                Id = x.Id,
                Name = x.Name,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        public PagedResult<AdvanceTypeViewModel> Search(AdvanceTypeSearchModel searchModel)
        {
            var query = _context.AdvanceTypes.AsQueryable();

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
                .Select(x => new AdvanceTypeViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    IsActive = x.IsActive,
                    CreatedAt = PersianDate.ToPersianString(x.CreatedAt),
                    CreatedBy = x.CreatedBy,
                    UpdatedAt = x.UpdatedAt.HasValue ? PersianDate.ToPersianString(x.UpdatedAt.Value) : null,
                    UpdatedBy = x.UpdatedBy,
                })
                .ToList();

            return new PagedResult<AdvanceTypeViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get active advance types
        // For the dropdown of the worker advance form: active types only, by name.
        public List<AdvanceTypeViewModel> GetActiveAdvanceTypes()
        {
            return _context.AdvanceTypes
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new AdvanceTypeViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region sort
        // Without a chosen column: active types first, then by name. Id is the last key so paging is stable.
        private static IOrderedQueryable<AdvanceType> Sort(IQueryable<AdvanceType> query, AdvanceTypeSearchModel searchModel)
        {
            if (searchModel.SortBy == AdvanceTypeSearchModel.SortByName)
            {
                if (searchModel.IsSortDescending)
                    return query.OrderByDescending(x => x.Name).ThenBy(x => x.Id);

                return query.OrderBy(x => x.Name).ThenBy(x => x.Id);
            }

            return query.OrderByDescending(x => x.IsActive).ThenBy(x => x.Name).ThenBy(x => x.Id);
        }
        #endregion
    }
}
