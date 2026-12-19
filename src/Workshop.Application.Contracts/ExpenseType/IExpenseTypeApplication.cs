using _0_Framework.Application;

namespace Workshop.Application.Contracts.ExpenseType
{
    public interface IExpenseTypeApplication
    {
        OperationResult Create(CreateExpenseType command);
        OperationResult Edit(EditExpenseType command);
        OperationResult Deactivate(long id);
        OperationResult Activate(long id);
        EditExpenseType GetDetails(long id);
        PagedResult<ExpenseTypeViewModel> Search(ExpenseTypeSearchModel searchModel);
        List<ExpenseTypeViewModel> GetExpenseTypes();
        List<ExpenseTypeViewModel> GetActiveExpenseTypes();
    }
}
