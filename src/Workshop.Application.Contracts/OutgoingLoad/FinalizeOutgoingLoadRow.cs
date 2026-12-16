namespace Workshop.Application.Contracts.OutgoingLoad
{
    // One sale on the "finalize loads" page. LossKilograms is used only when the loss mode is Manual.
    // The field errors of a row are named with the sale's Id ("Loads.12" and "Loads.12.LossKilograms"),
    // so the page can show them on the right row; FieldName and LossKilogramsFieldName build these names.
    public class FinalizeOutgoingLoadRow
    {
        public long LoadId { get; set; }
        public bool IsSelected { get; set; }
        public decimal? LossKilograms { get; set; }

        public static string FieldName(long loadId)
        {
            return nameof(FinalizeOutgoingLoads.Loads) + "." + loadId;
        }

        public static string LossKilogramsFieldName(long loadId)
        {
            return FieldName(loadId) + "." + nameof(LossKilograms);
        }
    }
}
