namespace Workshop.Application.Contracts.WorkerActivity
{
    // IncomingLoadId is only shown (read from the database, never saved from the form): an activity of a load can only
    // have its rate completed here; everything else is edited through the load.
    public class EditWorkerActivity : CreateWorkerActivity
    {
        public long Id { get; set; }
        public long? IncomingLoadId { get; set; }
    }
}
