using _0_Framework.Application;
using _0_Framework.Domain;
using Workshop.Application.Contracts.ExpenseType;

namespace Workshop.Domain.ExpenseTypeAgg
{
    public interface IExpenseTypeRepository : IRepository<long, ExpenseType>
    {
        EditExpenseType GetDetails(long id);
        PagedResult<ExpenseTypeViewModel> Search(ExpenseTypeSearchModel searchModel);
        List<ExpenseTypeViewModel> GetExpenseTypes();
        List<ExpenseTypeViewModel> GetActiveExpenseTypes();
    }
}
