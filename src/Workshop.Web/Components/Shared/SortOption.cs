namespace Workshop.Web.Components.Shared
{
    // One choice of the mobile "Sort" dropdown, e.g. Value "Date-desc", Label "جدیدترین".
    public class SortOption
    {
        public string Value { get; private set; }
        public string Label { get; private set; }

        public SortOption(string value, string label)
        {
            Value = value;
            Label = label;
        }
    }
}
