using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.ProductType;

namespace Workshop.Domain.ProductTypeAgg
{
    public interface IProductTypeRepository : IRepository<long, ProductType>
    {
        EditProductType GetDetails(long id);
        PagedResult<ProductTypeViewModel> Search(ProductTypeSearchModel searchModel);
        List<ProductTypeViewModel> GetActiveProductTypes();
        List<ProductTypeViewModel> GetProductTypes();
    }
}
