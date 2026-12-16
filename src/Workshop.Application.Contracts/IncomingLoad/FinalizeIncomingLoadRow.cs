namespace Workshop.Application.Contracts.IncomingLoad
{
    // One load on the "finalize loads" page. WasteKilograms is used only when the waste mode is Manual.
    // The field errors of a row are named with the load's Id ("Loads.12" and "Loads.12.WasteKilograms"),
    // so the page can show them on the right row; FieldName and WasteKilogramsFieldName build these names.
    public class FinalizeIncomingLoadRow
    {
        public long LoadId { get; set; }
        public bool IsSelected { get; set; }
        public decimal? WasteKilograms { get; set; }

        public static string FieldName(long loadId)
        {
            return nameof(FinalizeIncomingLoads.Loads) + "." + loadId;
        }

        public static string WasteKilogramsFieldName(long loadId)
        {
            return FieldName(loadId) + "." + nameof(WasteKilograms);
        }
    }
}
