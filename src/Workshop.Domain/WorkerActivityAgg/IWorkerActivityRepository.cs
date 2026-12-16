using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.WorkerActivity;

namespace Workshop.Domain.WorkerActivityAgg
{
    public interface IWorkerActivityRepository : IRepository<long, WorkerActivity>
    {
        EditWorkerActivity GetDetails(long id);
        PagedResult<WorkerActivityViewModel> Search(WorkerActivitySearchModel searchModel);
        WorkerActivity GetDeleted(long id);
        List<WorkerActivity> GetByIds(List<long> ids);
    }
}
