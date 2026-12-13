using _0_Framework.Application;
using Workshop.Application.Contracts.ActivityType;
using Workshop.Domain.ActivityTypeAgg;

namespace Workshop.Application
{
    public static class ActivityTypeValidator
    {
        #region validate
        // Checks the form fields only. The duplicate-name check needs the database, so ActivityTypeApplication does it.
        public static OperationResult Validate(CreateActivityType command)
        {
            var operation = new OperationResult();

            if (string.IsNullOrWhiteSpace(command.Name))
                operation.AddFieldError(nameof(CreateActivityType.Name), ActivityTypeMessages.NameRequired);
            else if (command.Name.Trim().Length > ActivityType.NameMaxLength)
                operation.AddFieldError(nameof(CreateActivityType.Name), ActivityTypeMessages.NameTooLong);

            // Checked after rounding, so 0.4 (which would be saved as 0) is refused too.
            if (command.DefaultRatePerKg.HasValue && MoneyRounding.Round(command.DefaultRatePerKg.Value) <= 0)
                operation.AddFieldError(nameof(CreateActivityType.DefaultRatePerKg), ActivityTypeMessages.RateMustBePositive);

            return operation;
        }
        #endregion
    }
}
