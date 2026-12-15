using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.WorkerAdvance;

namespace Workshop.Domain.WorkerAdvanceAgg
{
    public interface IWorkerAdvanceRepository : IRepository<long, WorkerAdvance>
    {
        EditWorkerAdvance GetDetails(long id);
        PagedResult<WorkerAdvanceViewModel> Search(WorkerAdvanceSearchModel searchModel);
        WorkerAdvance GetDeleted(long id);
    }
}
