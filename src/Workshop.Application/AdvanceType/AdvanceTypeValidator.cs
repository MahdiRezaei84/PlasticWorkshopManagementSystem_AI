using _0_Framework.Application;
using Workshop.Application.Contracts.AdvanceType;
using Workshop.Domain.AdvanceTypeAgg;

namespace Workshop.Application
{
    public static class AdvanceTypeValidator
    {
        #region validate
        // Checks the form fields only. The duplicate-name check needs the database, so AdvanceTypeApplication does it.
        public static OperationResult Validate(CreateAdvanceType command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.Name))
                operation.AddFieldError(nameof(CreateAdvanceType.Name), AdvanceTypeMessages.NameRequired);
            else if (command.Name.Trim().Length > AdvanceType.NameMaxLength)
                operation.AddFieldError(nameof(CreateAdvanceType.Name), AdvanceTypeMessages.NameTooLong);

            return operation;
        }
        #endregion
    }
}
