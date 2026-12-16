using _0_Framework.Application;

namespace Workshop.Application.Contracts.IncomingLoad
{
    // What the "finalize loads" page sends: one waste and one price for the selected unfinalized loads of one supplier.
    // The page lists the supplier's unfinalized loads with Search (PersonId and IsFinalized = false) and sends one row
    // for each of them; only the rows with IsSelected are finalized.
    // WasteMode is required here (None = no waste). WasteValue is the percent (Percent); with Manual every load has its
    // own kilograms (FinalizeIncomingLoadRow.WasteKilograms) and WasteValue is not used.
    public class FinalizeIncomingLoads
    {
        public long PersonId { get; set; }
        public WasteMode? WasteMode { get; set; }
        public decimal? WasteValue { get; set; }
        public decimal? PricePerKg { get; set; }
        public List<FinalizeIncomingLoadRow> Loads { get; set; } = new List<FinalizeIncomingLoadRow>();
    }
}
