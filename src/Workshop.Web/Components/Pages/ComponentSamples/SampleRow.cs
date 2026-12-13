namespace Workshop.Web.Components.Pages.ComponentSamples
{
    // Made-up row for the component sample page; real pages use their XxxViewModel.
    public class SampleRow
    {
        public long Id { get; private set; }
        public string PersonName { get; private set; }
        public string Date { get; private set; }
        public string NetWeight { get; private set; }
        public string Amount { get; private set; }
        public bool IsUnfinalized { get; private set; }

        public SampleRow(long id, string personName, string date, string netWeight, string amount, bool isUnfinalized)
        {
            Id = id;
            PersonName = personName;
            Date = date;
            NetWeight = netWeight;
            Amount = amount;
            IsUnfinalized = isUnfinalized;
        }
    }
}
