using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.ExpenseType;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Infrastructure.Repository
{
    public class ExpenseTypeRepository : RepositoryBase<long, ExpenseType>, IExpenseTypeRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public ExpenseTypeRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditExpenseType GetDetails(long id)
        {
            return _context.ExpenseTypes.Select(x => new EditExpenseType
            {
                Id = x.Id,
                Name = x.Name,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        public PagedResult<ExpenseTypeViewModel> Search(ExpenseTypeSearchModel searchModel)
        {
            var query = _context.ExpenseTypes.AsQueryable();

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
                .Select(x => new ExpenseTypeViewModel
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

            return new PagedResult<ExpenseTypeViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get expense types
        // Every type, also the inactive ones, by name.
        public List<ExpenseTypeViewModel> GetExpenseTypes()
        {
            return _context.ExpenseTypes
                .OrderBy(x => x.Name)
                .Select(x => new ExpenseTypeViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region get active expense types
        public List<ExpenseTypeViewModel> GetActiveExpenseTypes()
        {
            return _context.ExpenseTypes
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new ExpenseTypeViewModel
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
        private static IOrderedQueryable<ExpenseType> Sort(IQueryable<ExpenseType> query, ExpenseTypeSearchModel searchModel)
        {
            if (searchModel.SortBy == ExpenseTypeSearchModel.SortByName)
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
