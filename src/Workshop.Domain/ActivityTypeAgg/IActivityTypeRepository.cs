using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.ActivityType;

namespace Workshop.Domain.ActivityTypeAgg
{
    public interface IActivityTypeRepository : IRepository<long, ActivityType>
    {
        EditActivityType GetDetails(long id);
        PagedResult<ActivityTypeViewModel> Search(ActivityTypeSearchModel searchModel);
        List<ActivityTypeViewModel> GetActiveActivityTypes();
    }
}
