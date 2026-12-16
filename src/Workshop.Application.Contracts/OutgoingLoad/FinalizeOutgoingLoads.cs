using _0_Framework.Application;

namespace Workshop.Application.Contracts.OutgoingLoad
{
    // What the "finalize loads" page sends for sales: one loss and one price for the selected unfinalized sales of one buyer.
    // The page lists the buyer's unfinalized sales with Search (PersonId and IsFinalized = false) and sends one row
    // for each of them; only the rows with IsSelected are finalized.
    // LossMode is required here (None = no loss). LossValue is the percent (Percent); with Manual every sale has its
    // own kilograms (FinalizeOutgoingLoadRow.LossKilograms) and LossValue is not used.
    public class FinalizeOutgoingLoads
    {
        public long PersonId { get; set; }
        public WasteMode? LossMode { get; set; }
        public decimal? LossValue { get; set; }
        public decimal? PricePerKg { get; set; }
        public List<FinalizeOutgoingLoadRow> Loads { get; set; } = new List<FinalizeOutgoingLoadRow>();
    }
}
