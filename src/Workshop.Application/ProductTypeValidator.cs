using _0_Framework.Application;
using Workshop.Application.Contracts.ProductType;
using Workshop.Domain.ProductTypeAgg;

namespace Workshop.Application
{
    public static class ProductTypeValidator
    {
        #region validate
        // Checks the form fields only. The duplicate-name check needs the database, so ProductTypeApplication does it.
        public static OperationResult Validate(CreateProductType command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.Name))
                operation.AddFieldError(nameof(CreateProductType.Name), ProductTypeMessages.NameRequired);
            else if (command.Name.Trim().Length > ProductType.NameMaxLength)
                operation.AddFieldError(nameof(CreateProductType.Name), ProductTypeMessages.NameTooLong);

            return operation;
        }
        #endregion
    }
}
