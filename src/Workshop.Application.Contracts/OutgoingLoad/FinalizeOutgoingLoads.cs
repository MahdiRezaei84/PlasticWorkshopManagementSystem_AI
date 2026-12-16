using _0_Framework.Application;

namespace Workshop.Application.Contracts.OutgoingLoad
{
    // What the "finalize loads" page sends for sales: one loss and one price for the selected unfinalized sales.
    // The page lists the unfinalized sales with Search (IsFinalized = false, and PersonId when a buyer is chosen)
    // and sends one row for each of them; only the rows with IsSelected are finalized.
    // PersonId is the buyer filter of the page: empty = sales of every buyer; when set, every row must be of that buyer.
    // LossMode is required here (None = no loss). LossValue is the percent (Percent); with Manual every sale has its
    // own kilograms (FinalizeOutgoingLoadRow.LossKilograms) and LossValue is not used.
    public class FinalizeOutgoingLoads
    {
        public long? PersonId { get; set; }
        public WasteMode? LossMode { get; set; }
        public decimal? LossValue { get; set; }
        public decimal? PricePerKg { get; set; }
        public List<FinalizeOutgoingLoadRow> Loads { get; set; } = new List<FinalizeOutgoingLoadRow>();
    }
}
