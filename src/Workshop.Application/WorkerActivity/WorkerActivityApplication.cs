using _0_Framework.Application;
using Workshop.Application.Contracts.WorkerActivity;
using Workshop.Domain.ActivityTypeAgg;
using Workshop.Domain.PersonAgg;
using Workshop.Domain.ProductTypeAgg;
using Workshop.Domain.WorkerActivityAgg;

namespace Workshop.Application
{
    public class WorkerActivityApplication : IWorkerActivityApplication
    {
        #region constructor
        private readonly IWorkerActivityRepository _workerActivityRepository;
        private readonly IPersonRepository _personRepository;
        private readonly IActivityTypeRepository _activityTypeRepository;
        private readonly IProductTypeRepository _productTypeRepository;

        public WorkerActivityApplication(IWorkerActivityRepository workerActivityRepository, IPersonRepository personRepository,
            IActivityTypeRepository activityTypeRepository, IProductTypeRepository productTypeRepository)
        {
            _workerActivityRepository = workerActivityRepository;
            _personRepository = personRepository;
            _activityTypeRepository = activityTypeRepository;
            _productTypeRepository = productTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateWorkerActivity command)
        {
            var activityType = _activityTypeRepository.GetById(command.ActivityTypeId);
            var operation = Validate(command, activityType, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerActivityMessages.CreateFormHasErrors);

            var activity = new WorkerActivity(command.Date.Value.Date, command.WorkerId, command.ActivityTypeId,
                ProductTypeIdToSave(command, activityType), WeightToSave(command), RateToSave(command), Calculate(command),
                NormalizeDescription(command.Description));
            _workerActivityRepository.Create(activity);
            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        // Completing an unfinalized activity is an ordinary edit: the amount is calculated again from the new values.
        // An activity of an incoming load or a sale only gets its rate here; everything else follows the load or the sale.
        public OperationResult Edit(EditWorkerActivity command)
        {
            var operation = new OperationResult();
            var activity = _workerActivityRepository.GetById(command.Id);
            if (activity == null)
                return operation.Failed(WorkerActivityMessages.EditNotFound);

            if (activity.IsFromIncomingLoad() || activity.IsFromOutgoingLoad())
                return CompleteRate(activity, command);

            var activityType = _activityTypeRepository.GetById(command.ActivityTypeId);
            operation = Validate(command, activityType, activity);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerActivityMessages.EditFormHasErrors);

            activity.Edit(command.Date.Value.Date, command.WorkerId, command.ActivityTypeId,
                ProductTypeIdToSave(command, activityType), WeightToSave(command), RateToSave(command), Calculate(command),
                NormalizeDescription(command.Description));
            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.EditSucceeded);
        }
        #endregion

        #region complete rate
        // The weight of a load's (or a sale's) activity is its net weight; only the rate (and so the amount) changes.
        // While the load's net weight is not known, the amount stays empty; it is calculated when the load gets its weight.
        private OperationResult CompleteRate(WorkerActivity activity, EditWorkerActivity command)
        {
            var operation = new OperationResult();
            WorkerActivityValidator.ValidateRate(operation, nameof(EditWorkerActivity.RatePerKg), command.RatePerKg);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerActivityMessages.EditFormHasErrors);

            var ratePerKg = MoneyRounding.Round(command.RatePerKg);
            activity.CompleteRate(ratePerKg, MoneyRounding.AmountOf(activity.Weight, ratePerKg));
            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.EditSucceeded);
        }
        #endregion

        #region finalize
        // Batch finalization: one rate is applied to the selected unfinalized activities (the page may filter them by
        // activity type and worker).
        // An activity without a weight takes the weight typed on its row. Amount = weight x rate, calculated here.
        // All rows are checked first; when any row is wrong nothing is saved. The activities are then saved together
        // with one SaveChanges. Activities of loads and sales are finalized the same way (their weight is the load's).
        public OperationResult Finalize(FinalizeWorkerActivities command)
        {
            var selectedRows = command.Activities.Where(x => x.IsSelected).ToList();
            var activities = _workerActivityRepository.GetByIds(selectedRows.Select(x => x.ActivityId).ToList());
            var operation = WorkerActivityValidator.ValidateFinalize(command, selectedRows, activities);
            if (selectedRows.Count == 0)
                return operation.Failed(WorkerActivityMessages.FinalizeNoActivitySelected);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(WorkerActivityMessages.FinalizeFormHasErrors);

            var ratePerKg = MoneyRounding.Round(command.RatePerKg.Value);
            foreach (var row in selectedRows)
            {
                var activity = activities.First(x => x.Id == row.ActivityId);
                var weight = activity.Weight ?? row.Weight.Value;
                activity.Complete(weight, ratePerKg, MoneyRounding.AmountOf(weight, ratePerKg));
            }

            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.FinalizeSucceeded(selectedRows.Count));
        }
        #endregion

        #region validate
        // Loads the chosen worker and product type, then lets the validator check everything.
        private OperationResult Validate(CreateWorkerActivity command, ActivityType activityType, WorkerActivity currentActivity)
        {
            var worker = _personRepository.GetById(command.WorkerId);
            ProductType productType = null;
            if (command.ProductTypeId.HasValue)
                productType = _productTypeRepository.GetById(command.ProductTypeId.Value);

            return WorkerActivityValidator.Validate(command, worker, activityType, productType, currentActivity);
        }
        #endregion

        #region values to save
        // The product type is kept only for activity types that need one.
        private static long? ProductTypeIdToSave(CreateWorkerActivity command, ActivityType activityType)
        {
            if (!activityType.NeedsProductType)
                return null;

            return command.ProductTypeId;
        }

        // A fixed-amount activity has no weight and no rate; that is how it is recognized later.
        private static int? WeightToSave(CreateWorkerActivity command)
        {
            if (command.IsFixedAmount)
                return null;

            return command.Weight;
        }

        // Rates are whole Toman amounts (decimal(18,0)); a typed fraction is rounded, never cut off.
        private static decimal? RateToSave(CreateWorkerActivity command)
        {
            if (command.IsFixedAmount || !command.RatePerKg.HasValue)
                return null;

            return MoneyRounding.Round(command.RatePerKg.Value);
        }

        // An empty description is saved as null.
        private static string NormalizeDescription(string description)
        {
            var normalized = TextNormalizer.Normalize(description);
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }
        #endregion

        #region calculate
        // The wage amount, used both for saving and for the live total in the form (never taken from the form as is).
        // By weight: weight x rounded rate, rounded; empty while the weight or the rate is missing (unfinalized).
        // Fixed amount: the typed amount, rounded.
        public decimal? Calculate(CreateWorkerActivity command)
        {
            if (command.IsFixedAmount)
            {
                if (!command.Amount.HasValue)
                    return null;

                return MoneyRounding.Round(command.Amount.Value);
            }

            if (!command.Weight.HasValue || !command.RatePerKg.HasValue)
                return null;

            return MoneyRounding.AmountOf(command.Weight.Value, command.RatePerKg.Value);
        }
        #endregion

        #region delete
        // Soft delete: the row stays in the database with IsDeleted = true and takes part in no calculation.
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var activity = _workerActivityRepository.GetById(id);
            if (activity == null)
                return operation.Failed(WorkerActivityMessages.DeleteNotFound);

            if (activity.IsFromIncomingLoad())
                return operation.Failed(WorkerActivityMessages.DeleteBelongsToLoad);

            if (activity.IsFromOutgoingLoad())
                return operation.Failed(WorkerActivityMessages.DeleteBelongsToSale);

            activity.Delete();
            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var activity = _workerActivityRepository.GetDeleted(id);
            if (activity == null)
                return operation.Failed(WorkerActivityMessages.RestoreNotFound);

            if (activity.IsFromIncomingLoad())
                return operation.Failed(WorkerActivityMessages.RestoreBelongsToLoad);

            if (activity.IsFromOutgoingLoad())
                return operation.Failed(WorkerActivityMessages.RestoreBelongsToSale);

            activity.Restore();
            _workerActivityRepository.SaveChanges();

            return operation.Succeeded(WorkerActivityMessages.RestoreSucceeded);
        }
        #endregion

        #region get details
        public EditWorkerActivity GetDetails(long id)
        {
            return _workerActivityRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<WorkerActivityViewModel> Search(WorkerActivitySearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _workerActivityRepository.Search(searchModel);
        }
        #endregion
    }
}
