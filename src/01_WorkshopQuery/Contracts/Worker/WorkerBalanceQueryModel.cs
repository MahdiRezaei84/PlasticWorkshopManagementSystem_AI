namespace _01_WorkshopQuery.Contracts.Worker
{
    // A worker balance as the UI shows it: always a positive amount plus who owes whom (never a minus sign).
    // IsOwedToUs = false: the workshop owes the worker (or the balance is zero).
    public class WorkerBalanceQueryModel
    {
        public decimal Amount { get; set; }
        public bool IsOwedToUs { get; set; }
    }
}
