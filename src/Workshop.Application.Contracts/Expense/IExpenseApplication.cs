using _0_Framework.Application;

namespace Workshop.Application.Contracts.Expense
{
    public interface IExpenseApplication
    {
        OperationResult Create(CreateExpense command);
        OperationResult Edit(EditExpense command);
        OperationResult Delete(long id);
        OperationResult Restore(long id);
        EditExpense GetDetails(long id);
        PagedResult<ExpenseViewModel> Search(ExpenseSearchModel searchModel);
        ExpenseSummaryViewModel GetSummary(ExpenseSearchModel searchModel, DateTime today);
    }
}
