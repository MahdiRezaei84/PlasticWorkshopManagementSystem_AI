namespace Workshop.Application.Contracts.OutgoingLoad
{
    // The summary cards above the sales list. MonthTotalAmount = the total of this Persian month's final sales.
    // UnfinalizedCount = all sales still waiting for their loss or price, whatever their date.
    public class OutgoingLoadSummaryViewModel
    {
        public int TodayCount { get; set; }
        public int TodayNetWeight { get; set; }
        public decimal MonthTotalAmount { get; set; }
        public int UnfinalizedCount { get; set; }
    }
}
