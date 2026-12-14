using _0_Framework.Application;
using Workshop.Application.Contracts.ExpenseType;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Application
{
    public static class ExpenseTypeValidator
    {
        #region validate
        // Checks the form fields only. The duplicate-name check needs the database, so ExpenseTypeApplication does it.
        public static OperationResult Validate(CreateExpenseType command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.Name))
                operation.AddFieldError(nameof(CreateExpenseType.Name), ExpenseTypeMessages.NameRequired);
            else if (command.Name.Trim().Length > ExpenseType.NameMaxLength)
                operation.AddFieldError(nameof(CreateExpenseType.Name), ExpenseTypeMessages.NameTooLong);

            return operation;
        }
        #endregion
    }
}
