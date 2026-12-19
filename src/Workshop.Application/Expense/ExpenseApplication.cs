using _0_Framework.Application;
using Workshop.Application.Contracts.Expense;
using Workshop.Domain.ExpenseAgg;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Application
{
    public class ExpenseApplication : IExpenseApplication
    {
        #region constructor
        private readonly IExpenseRepository _expenseRepository;
        private readonly IExpenseTypeRepository _expenseTypeRepository;

        public ExpenseApplication(IExpenseRepository expenseRepository, IExpenseTypeRepository expenseTypeRepository)
        {
            _expenseRepository = expenseRepository;
            _expenseTypeRepository = expenseTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateExpense command)
        {
            var operation = Validate(command, null);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ExpenseMessages.CreateFormHasErrors);

            var expense = new Expense(command.Date.Value.Date, command.ExpenseTypeId, MoneyRounding.Round(command.Amount.Value),
                NormalizeDescription(command.Description));
            _expenseRepository.Create(expense);
            _expenseRepository.SaveChanges();

            return operation.Succeeded(ExpenseMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditExpense command)
        {
            var operation = new OperationResult();
            var expense = _expenseRepository.GetById(command.Id);
            if (expense == null)
                return operation.Failed(ExpenseMessages.EditNotFound);

            operation = Validate(command, expense);
            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ExpenseMessages.EditFormHasErrors);

            expense.Edit(command.Date.Value.Date, command.ExpenseTypeId, MoneyRounding.Round(command.Amount.Value),
                NormalizeDescription(command.Description));
            _expenseRepository.SaveChanges();

            return operation.Succeeded(ExpenseMessages.EditSucceeded);
        }
        #endregion

        #region validate
        // Loads the chosen expense type, then lets the validator check everything.
        private OperationResult Validate(CreateExpense command, Expense currentExpense)
        {
            var expenseType = _expenseTypeRepository.GetById(command.ExpenseTypeId);
            return ExpenseValidator.Validate(command, expenseType, currentExpense);
        }
        #endregion

        #region normalize description
        // An empty description is saved as null.
        private static string NormalizeDescription(string description)
        {
            var normalized = TextNormalizer.Normalize(description);
            return string.IsNullOrEmpty(normalized) ? null : normalized;
        }
        #endregion

        #region delete
        // Soft delete: the row stays in the database with IsDeleted = true and takes part in no total.
        public OperationResult Delete(long id)
        {
            var operation = new OperationResult();
            var expense = _expenseRepository.GetById(id);
            if (expense == null)
                return operation.Failed(ExpenseMessages.DeleteNotFound);

            expense.Delete();
            _expenseRepository.SaveChanges();

            return operation.Succeeded(ExpenseMessages.DeleteSucceeded);
        }
        #endregion

        #region restore
        public OperationResult Restore(long id)
        {
            var operation = new OperationResult();
            var expense = _expenseRepository.GetDeleted(id);
            if (expense == null)
                return operation.Failed(ExpenseMessages.RestoreNotFound);

            expense.Restore();
            _expenseRepository.SaveChanges();

            return operation.Succeeded(ExpenseMessages.RestoreSucceeded);
        }
        #endregion

        #region get details
        public EditExpense GetDetails(long id)
        {
            return _expenseRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<ExpenseViewModel> Search(ExpenseSearchModel searchModel)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _expenseRepository.Search(searchModel);
        }
        #endregion

        #region get summary
        // The summary cards of the list: this Persian month's total (up to today) and the total of the filtered list.
        public ExpenseSummaryViewModel GetSummary(ExpenseSearchModel searchModel, DateTime today)
        {
            searchModel.Text = TextNormalizer.Normalize(searchModel.Text);
            return _expenseRepository.GetSummary(searchModel, PersianDate.StartOfMonth(today), today.Date.AddDays(1));
        }
        #endregion
    }
}
