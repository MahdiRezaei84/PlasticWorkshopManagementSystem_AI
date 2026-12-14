using _0_Framework.Application;
using Workshop.Application.Contracts.ActivityType;
using Workshop.Domain.ActivityTypeAgg;

namespace Workshop.Application
{
    public class ActivityTypeApplication : IActivityTypeApplication
    {
        #region constructor
        private readonly IActivityTypeRepository _activityTypeRepository;

        public ActivityTypeApplication(IActivityTypeRepository activityTypeRepository)
        {
            _activityTypeRepository = activityTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateActivityType command)
        {
            var operation = ActivityTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _activityTypeRepository.Exists(x => x.Name == name))
                operation.AddFieldError(nameof(CreateActivityType.Name), ActivityTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ActivityTypeMessages.CreateFormHasErrors);

            var activityType = new ActivityType(name, RoundRate(command.DefaultRatePerKg), command.NeedsProductType);
            _activityTypeRepository.Create(activityType);
            _activityTypeRepository.SaveChanges();

            return operation.Succeeded(ActivityTypeMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditActivityType command)
        {
            var operation = new OperationResult();
            var activityType = _activityTypeRepository.GetById(command.Id);
            if (activityType == null)
                return operation.Failed(ActivityTypeMessages.EditNotFound);

            operation = ActivityTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _activityTypeRepository.Exists(x => x.Name == name && x.Id != command.Id))
                operation.AddFieldError(nameof(EditActivityType.Name), ActivityTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ActivityTypeMessages.EditFormHasErrors);

            activityType.Edit(name, RoundRate(command.DefaultRatePerKg), command.NeedsProductType);
            _activityTypeRepository.SaveChanges();

            return operation.Succeeded(ActivityTypeMessages.EditSucceeded);
        }
        #endregion

        #region deactivate
        public OperationResult Deactivate(long id)
        {
            var operation = new OperationResult();
            var activityType = _activityTypeRepository.GetById(id);
            if (activityType == null)
                return operation.Failed(ActivityTypeMessages.DeactivateNotFound);

            if (activityType.IsSystem())
                return operation.Failed(ActivityTypeMessages.DeactivateSystemItem);

            activityType.Deactivate();
            _activityTypeRepository.SaveChanges();

            return operation.Succeeded(ActivityTypeMessages.DeactivateSucceeded);
        }
        #endregion

        #region activate
        public OperationResult Activate(long id)
        {
            var operation = new OperationResult();
            var activityType = _activityTypeRepository.GetById(id);
            if (activityType == null)
                return operation.Failed(ActivityTypeMessages.ActivateNotFound);

            activityType.Activate();
            _activityTypeRepository.SaveChanges();

            return operation.Succeeded(ActivityTypeMessages.ActivateSucceeded);
        }
        #endregion

        #region get details
        public EditActivityType GetDetails(long id)
        {
            return _activityTypeRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<ActivityTypeViewModel> Search(ActivityTypeSearchModel searchModel)
        {
            searchModel.Name = TextNormalizer.Normalize(searchModel.Name);
            return _activityTypeRepository.Search(searchModel);
        }
        #endregion

        #region get active activity types
        public List<ActivityTypeViewModel> GetActiveActivityTypes()
        {
            return _activityTypeRepository.GetActiveActivityTypes();
        }
        #endregion

        #region round rate
        // Rates are whole Toman amounts (decimal(18,0)); a typed fraction is rounded, never cut off.
        private static decimal? RoundRate(decimal? rate)
        {
            if (!rate.HasValue)
                return null;

            return MoneyRounding.Round(rate.Value);
        }
        #endregion
    }
}
