namespace Workshop.Application.Contracts.ActivityType
{
    public class ActivityTypeViewModel
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public decimal? DefaultRatePerKg { get; set; }
        public bool NeedsProductType { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedAt { get; set; }
        public string UpdatedBy { get; set; }
    }
}
