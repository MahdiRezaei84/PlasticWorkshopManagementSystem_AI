using _0_Framework.Application;

namespace _01_WorkshopQuery.Contracts.Worker
{
    // Read-only queries about workers that need several tables at once (person, activities, advances).
    // Balances are never stored; they are calculated here every time.
    public interface IWorkerQuery
    {
        PagedResult<WorkerQueryModel> Search(WorkerSearchModel searchModel);
        WorkerLedgerQueryModel GetLedger(WorkerLedgerSearchModel searchModel);
    }
}
