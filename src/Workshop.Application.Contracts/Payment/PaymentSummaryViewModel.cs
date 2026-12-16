namespace Workshop.Application.Contracts.Payment
{
    // The summary cards above the payments list, for the rows the list's filters choose.
    // PaidAmount / ReceivedAmount = the money that really moved: discount rows are left out of them
    // and only counted in DiscountCount.
    public class PaymentSummaryViewModel
    {
        public decimal PaidAmount { get; set; }
        public int PaidCount { get; set; }
        public decimal ReceivedAmount { get; set; }
        public int ReceivedCount { get; set; }
        public int DiscountCount { get; set; }
    }
}
