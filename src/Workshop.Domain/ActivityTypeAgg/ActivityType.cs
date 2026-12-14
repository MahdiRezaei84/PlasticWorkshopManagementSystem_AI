using _0_Framework.Domain;

namespace Workshop.Domain.ActivityTypeAgg
{
    // A kind of worker job (sorting, grinding, loading, bonus, ...) with its default wage per kilogram.
    // Types are never deleted; they are deactivated, so old worker activities keep their type.
    // NeedsProductType: activities of this type (e.g. grinding) must say which product type they were done on.
    public class ActivityType : EntityBase
    {
        public const int NameMaxLength = 100;

        #region properties
        public string Name { get; private set; }
        public decimal? DefaultRatePerKg { get; private set; }
        public bool NeedsProductType { get; private set; }
        public bool IsActive { get; private set; }
        #endregion

        #region constructor
        public ActivityType(string name, decimal? defaultRatePerKg, bool needsProductType)
        {
            Name = name;
            DefaultRatePerKg = defaultRatePerKg;
            NeedsProductType = needsProductType;
            IsActive = true;
        }
        #endregion

        #region edit
        public void Edit(string name, decimal? defaultRatePerKg, bool needsProductType)
        {
            Name = name;
            DefaultRatePerKg = defaultRatePerKg;
            NeedsProductType = needsProductType;
        }
        #endregion

        #region deactivate
        public void Deactivate()
        {
            IsActive = false;
        }
        #endregion

        #region activate
        public void Activate()
        {
            IsActive = true;
        }
        #endregion

        #region is system
        // The "Sorting" row is used by the incoming load form, so it can never be deactivated.
        public bool IsSystem()
        {
            return Id == ActivityTypeIds.Sorting;
        }
        #endregion
    }
}
