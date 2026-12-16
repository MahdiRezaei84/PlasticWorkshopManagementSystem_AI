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

        #region finalize
        // Batch finalization: the activity type and a positive rate are required and at least one activity must be selected.
        // Every selected activity must be a not deleted, still unfinalized activity of that type (and of the chosen worker,
        // when one is chosen). An activity without a weight needs a positive weight on its row, unless it belongs to a load
        // or a sale: its weight is the load's net weight, which is entered on the load itself.
        // activities = the selected activities found in the database. Every row is checked, so the page can show all
        // wrong rows at once.
        public static OperationResult ValidateFinalize(FinalizeWorkerActivities command,
            List<FinalizeWorkerActivityRow> selectedRows, List<WorkerActivity> activities)
        {
            var operation = new OperationResult();

            if (command.ActivityTypeId == 0)
                operation.AddFieldError(nameof(FinalizeWorkerActivities.ActivityTypeId), WorkerActivityMessages.ActivityTypeRequired);

            if (!command.RatePerKg.HasValue)
                operation.AddFieldError(nameof(FinalizeWorkerActivities.RatePerKg), WorkerActivityMessages.RateRequired);
            else
                ValidateRate(operation, nameof(FinalizeWorkerActivities.RatePerKg), command.RatePerKg);

            if (selectedRows.Count == 0)
                operation.AddFieldError(nameof(FinalizeWorkerActivities.Activities), WorkerActivityMessages.NoActivitySelected);

            foreach (var row in selectedRows)
                ValidateFinalizeRow(operation, command, row, activities.FirstOrDefault(x => x.Id == row.ActivityId));

            return operation;
        }

        private static void ValidateFinalizeRow(OperationResult operation, FinalizeWorkerActivities command,
            FinalizeWorkerActivityRow row, WorkerActivity activity)
        {
            var fieldName = FinalizeWorkerActivityRow.FieldName(row.ActivityId);

            if (activity == null)
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityNotFound);
            else if (activity.ActivityTypeId != command.ActivityTypeId)
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityOfAnotherType);
            else if (command.WorkerId.HasValue && activity.WorkerId != command.WorkerId.Value)
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityOfAnotherWorker);
            else if (activity.IsFinalized())
                operation.AddFieldError(fieldName, WorkerActivityMessages.ActivityAlreadyFinalized);
            else if (!activity.Weight.HasValue)
                ValidateMissingWeight(operation, row, activity);
        }

        private static void ValidateMissingWeight(OperationResult operation, FinalizeWorkerActivityRow row,
            WorkerActivity activity)
        {
            var fieldName = FinalizeWorkerActivityRow.WeightFieldName(row.ActivityId);

            if (activity.IsFromIncomingLoad())
                operation.AddFieldError(fieldName, WorkerActivityMessages.WeightComesFromLoad);
            else if (activity.IsFromOutgoingLoad())
                operation.AddFieldError(fieldName, WorkerActivityMessages.WeightComesFromSale);
            else if (!row.Weight.HasValue)
                operation.AddFieldError(fieldName, WorkerActivityMessages.WeightRequired);
            else if (row.Weight.Value <= 0)
                operation.AddFieldError(fieldName, WorkerActivityMessages.FinalizeWeightMustBePositive);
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
