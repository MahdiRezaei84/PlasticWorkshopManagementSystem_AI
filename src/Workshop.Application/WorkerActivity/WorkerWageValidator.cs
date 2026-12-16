using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Application
{
    // Checks the "this load has worker wages" part of a load form (incoming load and sale), with the same rules
    // as the worker activity form. Nothing is checked when the checkbox is not ticked.
    // fieldName is the name of the WorkerWage property in the form (e.g. "WorkerWage"); the field errors are named
    // "WorkerWage.WorkerId", "WorkerWage.ActivityTypeId", ... so the form can show them under the right field.
    // currentActivity is the load's existing activity (null when it has none): items deactivated since may stay on it.
    public static class WorkerWageValidator
    {
        #region validate
        public static void Validate(OperationResult operation, string fieldName, WorkerWage workerWage, Person worker,
            ActivityType activityType, ProductType productType, WorkerActivity currentActivity)
        {
            if (workerWage == null || !workerWage.HasWorkerWage)
                return;

            ValidateWithoutProductType(operation, fieldName, workerWage, worker, activityType, currentActivity);
            WorkerActivityValidator.ValidateProductType(operation, FieldName(fieldName, nameof(WorkerWage.ProductTypeId)),
                workerWage.ProductTypeId, activityType, productType, currentActivity?.ProductTypeId);
        }
        #endregion

        #region validate without product type
        // For a sale: its activity always gets the sale's own product type (checked by OutgoingLoadValidator), so the form
        // has no product type field in the worker wage part. Only the worker, the activity type and the rate are checked.
        public static void ValidateWithoutProductType(OperationResult operation, string fieldName, WorkerWage workerWage,
            Person worker, ActivityType activityType, WorkerActivity currentActivity)
        {
            if (workerWage == null || !workerWage.HasWorkerWage)
                return;

            WorkerActivityValidator.ValidateWorker(operation, FieldName(fieldName, nameof(WorkerWage.WorkerId)),
                workerWage.WorkerId, worker, currentActivity?.WorkerId);
            WorkerActivityValidator.ValidateActivityType(operation, FieldName(fieldName, nameof(WorkerWage.ActivityTypeId)),
                workerWage.ActivityTypeId, activityType, currentActivity?.ActivityTypeId);
            WorkerActivityValidator.ValidateRate(operation, FieldName(fieldName, nameof(WorkerWage.RatePerKg)),
                workerWage.RatePerKg);
        }
        #endregion

        #region field name
        private static string FieldName(string fieldName, string propertyName)
        {
            return fieldName + "." + propertyName;
        }
        #endregion
    }
}
