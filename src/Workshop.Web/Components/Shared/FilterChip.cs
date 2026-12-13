namespace Workshop.Web.Components.Shared
{
    // One active filter shown as a chip, e.g. Key "Status", Label "وضعیت: نهایی‌نشده".
    public class FilterChip
    {
        public string Key { get; private set; }
        public string Label { get; private set; }

        public FilterChip(string key, string label)
        {
            Key = key;
            Label = label;
        }
    }
}
