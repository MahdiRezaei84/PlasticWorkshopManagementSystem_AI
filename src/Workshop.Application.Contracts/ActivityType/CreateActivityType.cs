namespace Workshop.Application.Contracts.ActivityType
{
    // What the "add activity type" form sends. The rate is empty for jobs without a per-kilogram wage (e.g. bonus).
    // NeedsProductType makes the product type required on activities of this type (e.g. grinding).
    public class CreateActivityType
    {
        public string Name { get; set; }
        public decimal? DefaultRatePerKg { get; set; }
        public bool NeedsProductType { get; set; }
    }
}
