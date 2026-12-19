namespace Workshop.Application.Contracts.Expense
{
    // The summary cards above the expenses list.
    // MonthTotalAmount = the total of this Persian month's expenses, whatever the list's filters are.
    // FilteredTotalAmount / FilteredCount = the total and the number of the rows the list's filters choose.
    public class ExpenseSummaryViewModel
    {
        public decimal MonthTotalAmount { get; set; }
        public decimal FilteredTotalAmount { get; set; }
        public int FilteredCount { get; set; }
    }
}
