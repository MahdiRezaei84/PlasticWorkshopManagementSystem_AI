using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Application
{
    // Checks the form fields. WorkerActivityApplication loads the chosen worker, activity type and product type
    // from the database and passes them in (null = not found).
    // currentActivity is the activity being edited (null when recording a new one): an item that has been deactivated
    // since then may stay on it, so old activities can still be edited. A newly chosen item must be active.
    public static class WorkerActivityValidator
    {
        #region validate
        public static OperationResult Validate(CreateWorkerActivity command, Person worker, ActivityType activityType,
            ProductType productType, WorkerActivity currentActivity)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateWorkerActivity.Date), WorkerActivityMessages.DateRequired);

            ValidateWorker(operation, command, worker, currentActivity);
            ValidateActivityType(operation, command, activityType, currentActivity);
            ValidateProductType(operation, command, activityType, productType, currentActivity);

            if (command.IsFixedAmount)
                ValidateFixedAmount(operation, command);
            else
                ValidateWeightAndRate(operation, command);

            if (command.Description != null && command.Description.Trim().Length > WorkerActivity.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateWorkerActivity.Description), WorkerActivityMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region worker
        private static void ValidateWorker(OperationResult operation, CreateWorkerActivity command, Person worker,
            WorkerActivity currentActivity)
        {
            if (command.WorkerId == 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.WorkerId), WorkerActivityMessages.WorkerRequired);
            else if (worker == null || !IsUsable(worker.IsActive && worker.IsWorker, worker.Id, currentActivity?.WorkerId))
                operation.AddFieldError(nameof(CreateWorkerActivity.WorkerId), WorkerActivityMessages.WorkerNotAvailable);
        }
        #endregion

        #region activity type
        private static void ValidateActivityType(OperationResult operation, CreateWorkerActivity command,
            ActivityType activityType, WorkerActivity currentActivity)
        {
            if (command.ActivityTypeId == 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.ActivityTypeId), WorkerActivityMessages.ActivityTypeRequired);
            else if (activityType == null || !IsUsable(activityType.IsActive, activityType.Id, currentActivity?.ActivityTypeId))
                operation.AddFieldError(nameof(CreateWorkerActivity.ActivityTypeId), WorkerActivityMessages.ActivityTypeNotAvailable);
        }
        #endregion

        #region product type
        // Checked only when the activity type needs a product type; otherwise the product type is not saved at all.
        private static void ValidateProductType(OperationResult operation, CreateWorkerActivity command,
            ActivityType activityType, ProductType productType, WorkerActivity currentActivity)
        {
            if (activityType == null || !activityType.NeedsProductType)
                return;

            if (!command.ProductTypeId.HasValue || command.ProductTypeId.Value == 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.ProductTypeId), WorkerActivityMessages.ProductTypeRequired);
            else if (productType == null || !IsUsable(productType.IsActive, productType.Id, currentActivity?.ProductTypeId))
                operation.AddFieldError(nameof(CreateWorkerActivity.ProductTypeId), WorkerActivityMessages.ProductTypeNotAvailable);
        }
        #endregion

        #region amounts
        // Fixed amount: the amount is required. Checked after rounding, so 0.4 (which would be saved as 0) is refused too.
        private static void ValidateFixedAmount(OperationResult operation, CreateWorkerActivity command)
        {
            if (!command.Amount.HasValue)
                operation.AddFieldError(nameof(CreateWorkerActivity.Amount), WorkerActivityMessages.AmountRequired);
            else if (MoneyRounding.Round(command.Amount.Value) <= 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.Amount), WorkerActivityMessages.AmountMustBePositive);
        }

        // By weight: weight and rate may each stay empty (the activity is then unfinalized), but when given they must be positive.
        private static void ValidateWeightAndRate(OperationResult operation, CreateWorkerActivity command)
        {
            if (command.Weight.HasValue && command.Weight.Value <= 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.Weight), WorkerActivityMessages.WeightMustBePositive);

            if (command.RatePerKg.HasValue && MoneyRounding.Round(command.RatePerKg.Value) <= 0)
                operation.AddFieldError(nameof(CreateWorkerActivity.RatePerKg), WorkerActivityMessages.RateMustBePositive);
        }
        #endregion

        #region is usable
        // An active item can always be chosen; an inactive one only if the edited activity already has it.
        private static bool IsUsable(bool isActive, long id, long? currentId)
        {
            return isActive || id == currentId;
        }
        #endregion
    }
}
