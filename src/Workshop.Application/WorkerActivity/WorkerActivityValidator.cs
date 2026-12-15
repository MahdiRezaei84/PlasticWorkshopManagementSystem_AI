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

            ValidateWorker(operation, nameof(CreateWorkerActivity.WorkerId), command.WorkerId, worker, currentActivity?.WorkerId);
            ValidateActivityType(operation, nameof(CreateWorkerActivity.ActivityTypeId), command.ActivityTypeId, activityType,
                currentActivity?.ActivityTypeId);
            ValidateProductType(operation, nameof(CreateWorkerActivity.ProductTypeId), command.ProductTypeId, activityType,
                productType, currentActivity?.ProductTypeId);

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
        // Also used by WorkerWageValidator (the worker wage of a load), so it takes the field name and the plain values.
        // currentWorkerId = the worker already on the edited activity (null when recording a new one).
        public static void ValidateWorker(OperationResult operation, string fieldName, long workerId, Person worker,
            long? currentWorkerId)
        {
            if (workerId == 0)
                operation.AddFieldError(fieldName, WorkerActivityMessages.WorkerRequired);
            else if (worker == null || !IsUsable(worker.IsActive && worker.IsWorker, worker.Id, currentWorkerId))
                operation.AddFieldError(fieldName, WorkerActivityMessages.WorkerNotAvailable);
        }
        #endregion

        #region activity type
        public static void ValidateActivityType(OperationResult operation, string fieldName, long activityTypeId,
            ActivityType activityType, long? currentActivityTypeId)
        {
            if (activityTypeId == 0)
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityTypeRequired);
            else if (activityType == null || !IsUsable(activityType.IsActive, activityType.Id, currentActivityTypeId))
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityTypeNotAvailable);
        }
        #endregion

        #region product type
        // Checked only when the activity type needs a product type; otherwise the product type is not saved at all.
        public static void ValidateProductType(OperationResult operation, string fieldName, long? productTypeId,
            ActivityType activityType, ProductType productType, long? currentProductTypeId)
        {
            if (activityType == null || !activityType.NeedsProductType)
                return;

            if (!productTypeId.HasValue || productTypeId.Value == 0)
                operation.AddFieldError(fieldName, WorkerActivityMessages.ProductTypeRequired);
            else if (productType == null || !IsUsable(productType.IsActive, productType.Id, currentProductTypeId))
                operation.AddFieldError(fieldName, WorkerActivityMessages.ProductTypeNotAvailable);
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

            ValidateRate(operation, nameof(CreateWorkerActivity.RatePerKg), command.RatePerKg);
        }

        // The rate may stay empty, but when given it must be positive (checked after rounding).
        public static void ValidateRate(OperationResult operation, string fieldName, decimal? ratePerKg)
        {
            if (ratePerKg.HasValue && MoneyRounding.Round(ratePerKg.Value) <= 0)
                operation.AddFieldError(fieldName, WorkerActivityMessages.RateMustBePositive);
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
