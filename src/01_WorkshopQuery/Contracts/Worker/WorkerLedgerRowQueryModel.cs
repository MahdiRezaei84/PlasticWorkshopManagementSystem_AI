using Workshop.Application.Contracts.WorkerActivity;

namespace _01_WorkshopQuery.Contracts.Worker
{
    // One activity or advance in the wage ledger.
    // CreditAmount = wage the worker earned (the workshop owes more); empty for advances and unfinalized activities.
    // DebitAmount = advance the worker received (the workshop owes less); empty for activities.
    // Balance = the running balance after this row, in the order the rows were recorded; empty in the deleted list.
    // Id is the activity's or the advance's own Id (the two tables count separately); CreatedAt/CreatedBy = when and by whom it was recorded.
    // Weight, RatePerKg, ProductTypeName, IsFinalized, UnfinalizedReason, IncomingLoadId and OutgoingLoadId are only used
    // by activity rows.
    // IncomingLoadId is set when the activity belongs to an incoming load: it is then edited and deleted through the load.
    // IncomingLoadSupplierName = the supplier of that load, shown on the row's "incoming load" badge.
    // OutgoingLoadId and OutgoingLoadBuyerName are the same for an activity that belongs to a sale ("sale" badge).
    public class WorkerLedgerRowQueryModel
    {
        public WorkerLedgerRowType RowType { get; set; }
        public long Id { get; set; }
        public string Date { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string TypeName { get; set; }
        public string ProductTypeName { get; set; }
        public int? Weight { get; set; }
        public decimal? RatePerKg { get; set; }
        public bool IsFinalized { get; set; }
        public UnfinalizedReason? UnfinalizedReason { get; set; }
        public string Description { get; set; }
        public long? IncomingLoadId { get; set; }
        public string IncomingLoadSupplierName { get; set; }
        public long? OutgoingLoadId { get; set; }
        public string OutgoingLoadBuyerName { get; set; }
        public decimal? CreditAmount { get; set; }
        public decimal? DebitAmount { get; set; }
        public WorkerBalanceQueryModel Balance { get; set; }
        public bool IsDeleted { get; set; }
        public string DeletedAt { get; set; }
        public string DeletedBy { get; set; }
    }
}
