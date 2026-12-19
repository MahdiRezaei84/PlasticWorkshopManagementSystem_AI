using _0_Framework.Application;
using Workshop.Application.Contracts.ExpenseType;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Application
{
    public class ExpenseTypeApplication : IExpenseTypeApplication
    {
        #region constructor
        private readonly IExpenseTypeRepository _expenseTypeRepository;

        public ExpenseTypeApplication(IExpenseTypeRepository expenseTypeRepository)
        {
            _expenseTypeRepository = expenseTypeRepository;
        }
        #endregion

        #region create
        public OperationResult Create(CreateExpenseType command)
        {
            var operation = ExpenseTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _expenseTypeRepository.Exists(x => x.Name == name))
                operation.AddFieldError(nameof(CreateExpenseType.Name), ExpenseTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ExpenseTypeMessages.CreateFormHasErrors);

            var expenseType = new ExpenseType(name);
            _expenseTypeRepository.Create(expenseType);
            _expenseTypeRepository.SaveChanges();

            return operation.Succeeded(ExpenseTypeMessages.CreateSucceeded);
        }
        #endregion

        #region edit
        public OperationResult Edit(EditExpenseType command)
        {
            var operation = new OperationResult();
            var expenseType = _expenseTypeRepository.GetById(command.Id);
            if (expenseType == null)
                return operation.Failed(ExpenseTypeMessages.EditNotFound);

            operation = ExpenseTypeValidator.Validate(command);
            var name = TextNormalizer.Normalize(command.Name);

            if (operation.FieldErrors.Count == 0 && _expenseTypeRepository.Exists(x => x.Name == name && x.Id != command.Id))
                operation.AddFieldError(nameof(EditExpenseType.Name), ExpenseTypeMessages.NameDuplicated);

            if (operation.FieldErrors.Count > 0)
                return operation.Failed(ExpenseTypeMessages.EditFormHasErrors);

            expenseType.Edit(name);
            _expenseTypeRepository.SaveChanges();

            return operation.Succeeded(ExpenseTypeMessages.EditSucceeded);
        }
        #endregion

        #region deactivate
        public OperationResult Deactivate(long id)
        {
            var operation = new OperationResult();
            var expenseType = _expenseTypeRepository.GetById(id);
            if (expenseType == null)
                return operation.Failed(ExpenseTypeMessages.DeactivateNotFound);

            expenseType.Deactivate();
            _expenseTypeRepository.SaveChanges();

            return operation.Succeeded(ExpenseTypeMessages.DeactivateSucceeded);
        }
        #endregion

        #region activate
        public OperationResult Activate(long id)
        {
            var operation = new OperationResult();
            var expenseType = _expenseTypeRepository.GetById(id);
            if (expenseType == null)
                return operation.Failed(ExpenseTypeMessages.ActivateNotFound);

            expenseType.Activate();
            _expenseTypeRepository.SaveChanges();

            return operation.Succeeded(ExpenseTypeMessages.ActivateSucceeded);
        }
        #endregion

        #region get details
        public EditExpenseType GetDetails(long id)
        {
            return _expenseTypeRepository.GetDetails(id);
        }
        #endregion

        #region search
        public PagedResult<ExpenseTypeViewModel> Search(ExpenseTypeSearchModel searchModel)
        {
            searchModel.Name = TextNormalizer.Normalize(searchModel.Name);
            return _expenseTypeRepository.Search(searchModel);
        }
        #endregion

        #region get expense types
        // Every expense type, also the inactive ones, for the type filter of the expenses list (old expenses keep their type).
        public List<ExpenseTypeViewModel> GetExpenseTypes()
        {
            return _expenseTypeRepository.GetExpenseTypes();
        }
        #endregion

        #region get active expense types
        // The types the expense modal offers: only the active ones.
        public List<ExpenseTypeViewModel> GetActiveExpenseTypes()
        {
            return _expenseTypeRepository.GetActiveExpenseTypes();
        }
        #endregion
    }
}
