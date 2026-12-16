namespace Workshop.Application.Contracts.WorkerActivity
{
    // IncomingLoadId and OutgoingLoadId are only shown (read from the database, never saved from the form): an activity of
    // a load or a sale can only have its rate completed here; everything else is edited through the load or the sale.
    public class EditWorkerActivity : CreateWorkerActivity
    {
        public long Id { get; set; }
        public long? IncomingLoadId { get; set; }
        public long? OutgoingLoadId { get; set; }
    }
}
