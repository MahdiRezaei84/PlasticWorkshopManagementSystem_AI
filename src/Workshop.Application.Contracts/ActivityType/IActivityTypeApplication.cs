using _0_Framework.Application;

namespace Workshop.Application.Contracts.ActivityType
{
    public interface IActivityTypeApplication
    {
        OperationResult Create(CreateActivityType command);
        OperationResult Edit(EditActivityType command);
        OperationResult Deactivate(long id);
        OperationResult Activate(long id);
        EditActivityType GetDetails(long id);
        PagedResult<ActivityTypeViewModel> Search(ActivityTypeSearchModel searchModel);
        List<ActivityTypeViewModel> GetActiveActivityTypes();
    }
}
