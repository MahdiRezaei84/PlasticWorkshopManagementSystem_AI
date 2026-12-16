using _0_Framework.Application;

namespace Workshop.Application.Contracts.ProductType
{
    public interface IProductTypeApplication
    {
        OperationResult Create(CreateProductType command);
        OperationResult Edit(EditProductType command);
        OperationResult Deactivate(long id);
        OperationResult Activate(long id);
        EditProductType GetDetails(long id);
        PagedResult<ProductTypeViewModel> Search(ProductTypeSearchModel searchModel);
        List<ProductTypeViewModel> GetActiveProductTypes();
        List<ProductTypeViewModel> GetProductTypes();
    }
}
