using _0_Framework.Application;

namespace Workshop.Application.Contracts.WorkerAdvance
{
    public interface IWorkerAdvanceApplication
    {
        OperationResult Create(CreateWorkerAdvance command);
        OperationResult Edit(EditWorkerAdvance command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        EditWorkerAdvance GetDetails(long id);
        PagedResult<WorkerAdvanceViewModel> Search(WorkerAdvanceSearchModel searchModel);
    }
}
