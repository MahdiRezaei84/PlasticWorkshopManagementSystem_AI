namespace Workshop.Application.Contracts.ActivityType
{
    public class ActivityTypeViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public decimal? DefaultRatePerKg { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
    }
}
