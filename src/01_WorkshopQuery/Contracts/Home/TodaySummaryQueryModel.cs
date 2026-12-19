namespace _01_WorkshopQuery.Contracts.Home
{
    // The figures of one day. An unfinalized load is counted, but its net weight and amount add nothing (they are not set yet).
    // Paid and received leave discounts out, because a discount moves no money.
    public class TodaySummaryQueryModel
    {
        public int IncomingLoadCount { get; set; }
        public int IncomingLoadNetWeight { get; set; }
        public decimal IncomingLoadTotalAmount { get; set; }
        public int OutgoingLoadCount { get; set; }
        public int OutgoingLoadNetWeight { get; set; }
        public decimal OutgoingLoadTotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ReceivedAmount { get; set; }
        public decimal ExpenseAmount { get; set; }
    }
}
