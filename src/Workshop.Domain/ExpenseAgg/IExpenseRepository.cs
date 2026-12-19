using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.Expense;

namespace Workshop.Domain.ExpenseAgg
{
    public interface IExpenseRepository : IRepository<long, Expense>
    {
        EditExpense GetDetails(long id);
        PagedResult<ExpenseViewModel> Search(ExpenseSearchModel searchModel);
        ExpenseSummaryViewModel GetSummary(ExpenseSearchModel searchModel, DateTime monthStart, DateTime tomorrow);
        Expense GetDeleted(long id);
    }
}
