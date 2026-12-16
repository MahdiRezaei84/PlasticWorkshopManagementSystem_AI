using _0_Framework.Application;
using _0_Framework.Infrastructure;
using Workshop.Application.Contracts.ProductType;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Infrastructure.Repository
{
    public class ProductTypeRepository : RepositoryBase<long, ProductType>, IProductTypeRepository
    {
        #region constructor
        private readonly WorkshopContext _context;

        public ProductTypeRepository(WorkshopContext context) : base(context)
        {
            _context = context;
        }
        #endregion

        #region get details
        public EditProductType GetDetails(long id)
        {
            return _context.ProductTypes.Select(x => new EditProductType
            {
                Id = x.Id,
                Name = x.Name,
            }).FirstOrDefault(x => x.Id == id);
        }
        #endregion

        #region search
        // Filtering, sorting and paging are all done in the database, so the whole list is sorted, not only one page.
        public PagedResult<ProductTypeViewModel> Search(ProductTypeSearchModel searchModel)
        {
            var query = _context.ProductTypes.AsQueryable();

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
                .Select(x => new ProductTypeViewModel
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

            return new PagedResult<ProductTypeViewModel>(items, totalCount, page, pageSize);
        }
        #endregion

        #region get active product types
        // For the dropdowns of other forms (e.g. the worker activity form): active types only, by name.
        public List<ProductTypeViewModel> GetActiveProductTypes()
        {
            return _context.ProductTypes
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => new ProductTypeViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    IsActive = x.IsActive,
                })
                .ToList();
        }
        #endregion

        #region get product types
        // For product type filters of lists: every type, also the inactive ones, by name.
        public List<ProductTypeViewModel> GetProductTypes()
        {
            return _context.ProductTypes
                .OrderBy(x => x.Name)
                .Select(x => new ProductTypeViewModel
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
        private static IOrderedQueryable<ProductType> Sort(IQueryable<ProductType> query, ProductTypeSearchModel searchModel)
        {
            if (searchModel.SortBy == ProductTypeSearchModel.SortByName)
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
