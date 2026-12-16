namespace Workshop.Application.Contracts.Payment
{
    // What the "direct transfer" form sends: the payer pays the payee directly, on the workshop's behalf.
    // The service saves it as two payment rows (Received from the payer, Paid to the payee) with one TransferGroupId.
    // An empty description is replaced by an automatic one ("direct transfer from payer to payee").
    public class CreateDirectTransfer
    {
        public DateTime? Date { get; set; }
        public long PayerId { get; set; }
        public long PayeeId { get; set; }
        public decimal? Amount { get; set; }
        public string Description { get; set; }
    }
}
