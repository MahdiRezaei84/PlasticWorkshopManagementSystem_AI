namespace Workshop.Application.Contracts.Expense
{
    // What the "record expense" form sends.
    public class CreateExpense
    {
        public DateTime? Date { get; set; }
        public long ExpenseTypeId { get; set; }
        public decimal? Amount { get; set; }
        public string Description { get; set; }
    }
}
