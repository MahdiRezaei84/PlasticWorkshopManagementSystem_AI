using _0_Framework.Application;
using Workshop.Application.Contracts.ProductType;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Application
{
    public class ProductTypeApplication : IProductTypeApplication
    {
        #region constructor
        private readonly IProductTypeRepository _productTypeRepository;

        public ProductTypeApplication(IProductTypeRepository productTypeRepository)
        {
            _productTypeRepository = productTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateProductType command)
        {
            var operation = ProductTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _productTypeRepository.Exists(x => x.Name == name))
                operation.AddFieldError(nameof(CreateProductType.Name), ProductTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ProductTypeMessages.CreateFormHasErrors);

            var productType = new ProductType(name);
            _productTypeRepository.Create(productType);
            _productTypeRepository.SaveChanges();

            return operation.Succeeded(ProductTypeMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditProductType command)
        {
            var operation = new OperationResult();
            var productType = _productTypeRepository.GetById(command.Id);
            if (productType == null)
                return operation.Failed(ProductTypeMessages.EditNotFound);

            operation = ProductTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _productTypeRepository.Exists(x => x.Name == name && x.Id != command.Id))
                operation.AddFieldError(nameof(EditProductType.Name), ProductTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ProductTypeMessages.EditFormHasErrors);

            productType.Edit(name);
            _productTypeRepository.SaveChanges();

            return operation.Succeeded(ProductTypeMessages.EditSucceeded);
        }
        #endregion

        #region deactivate
        public OperationResult Deactivate(long id)
        {
            var operation = new OperationResult();
            var productType = _productTypeRepository.GetById(id);
            if (productType == null)
                return operation.Failed(ProductTypeMessages.DeactivateNotFound);

            productType.Deactivate();
            _productTypeRepository.SaveChanges();

            return operation.Succeeded(ProductTypeMessages.DeactivateSucceeded);
        }
        #endregion

        #region activate
        public OperationResult Activate(long id)
        {
            var operation = new OperationResult();
            var productType = _productTypeRepository.GetById(id);
            if (productType == null)
                return operation.Failed(ProductTypeMessages.ActivateNotFound);

            productType.Activate();
            _productTypeRepository.SaveChanges();

            return operation.Succeeded(ProductTypeMessages.ActivateSucceeded);
        }
        #endregion

        #region get details
        public EditProductType GetDetails(long id)
        {
            return _productTypeRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<ProductTypeViewModel> Search(ProductTypeSearchModel searchModel)
        {
            searchModel.Name = TextNormalizer.Normalize(searchModel.Name);
            return _productTypeRepository.Search(searchModel);
        }
        #endregion

        #region get active product types
        public List<ProductTypeViewModel> GetActiveProductTypes()
        {
            return _productTypeRepository.GetActiveProductTypes();
        }
        #endregion

        #region get product types
        // Every product type, also the inactive ones, for filters on lists that hold their old sales.
        public List<ProductTypeViewModel> GetProductTypes()
        {
            return _productTypeRepository.GetProductTypes();
        }
        #endregion
    }
}
