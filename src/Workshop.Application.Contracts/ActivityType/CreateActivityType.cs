namespace Workshop.Application.Contracts.ActivityType
{
    // What the "add activity type" form sends. The rate is empty for jobs without a per-kilogram wage (e.g. bonus).
    public class CreateActivityType
    {
        public string Name { get; set; }
        public decimal? DefaultRatePerKg { get; set; }
    }
}
