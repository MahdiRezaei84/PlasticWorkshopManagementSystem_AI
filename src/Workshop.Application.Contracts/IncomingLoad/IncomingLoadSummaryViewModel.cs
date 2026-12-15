namespace Workshop.Application.Contracts.IncomingLoad
{
    // The summary cards above the incoming loads list. MonthTotalAmount = the total of this Persian month's final loads.
    // UnfinalizedCount = all loads still waiting for their waste or price, whatever their date.
    public class IncomingLoadSummaryViewModel
    {
        public int TodayCount { get; set; }
        public int TodayNetWeight { get; set; }
        public decimal MonthTotalAmount { get; set; }
        public int UnfinalizedCount { get; set; }
    }
}
