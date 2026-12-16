using _0_Framework.Application;

namespace Workshop.Application.Contracts.WorkerActivity
{
    public interface IWorkerActivityApplication
    {
        OperationResult Create(CreateWorkerActivity command);
        OperationResult Edit(EditWorkerActivity command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        OperationResult Finalize(FinalizeWorkerActivities command);
        EditWorkerActivity GetDetails(long id);
        PagedResult<WorkerActivityViewModel> Search(WorkerActivitySearchModel searchModel);
        decimal? Calculate(CreateWorkerActivity command);
    }
}
