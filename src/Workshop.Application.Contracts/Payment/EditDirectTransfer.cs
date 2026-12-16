namespace Workshop.Application.Contracts.Payment
{
    // Id is the Id of either row of the transfer: both rows are edited together.
    public class EditDirectTransfer : CreateDirectTransfer
    {
        public long Id { get; set; }
    }
}
