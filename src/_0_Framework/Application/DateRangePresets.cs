namespace _0_Framework.Application
{
    public static class DateRangePresets
    {
        public const DateRangePreset Default = DateRangePreset.ThreeMonths;

        #region get from date
        // The first day a preset includes, counted back from today. "All" has no start date (null).
        public static DateTime? GetFromDate(DateRangePreset preset, DateTime today)
        {
            switch (preset)
            {
                case DateRangePreset.OneMonth:
                    return today.Date.AddMonths(-1);
                case DateRangePreset.ThreeMonths:
                    return today.Date.AddMonths(-3);
                case DateRangePreset.ThisYear:
                    return PersianDate.StartOfYear(today);
                default:
                    return null;
            }
        }
        #endregion
    }
}
