using _0_Framework.Application;
using Workshop.Application.Contracts.Expense;
using Workshop.Domain.ExpenseAgg;
using Workshop.Domain.ExpenseTypeAgg;

namespace Workshop.Application
{
    // Checks the form fields. ExpenseApplication loads the chosen expense type from the database
    // and passes it in (null = not found).
    // currentExpense is the expense being edited (null when recording a new one): a type that has been
    // deactivated since then may stay on it, so old expenses can still be edited. A newly chosen type must be active.
    public static class ExpenseValidator
    {
        #region validate
        public static OperationResult Validate(CreateExpense command, ExpenseType expenseType, Expense currentExpense)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreateExpense.Date), ExpenseMessages.DateRequired);

            ValidateExpenseType(operation, command, expenseType, currentExpense);
            ValidateAmount(operation, command);

            if (command.Description != null && command.Description.Trim().Length > Expense.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreateExpense.Description), ExpenseMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region expense type
        // An active type can always be chosen; an inactive one only if the edited expense already has it.
        private static void ValidateExpenseType(OperationResult operation, CreateExpense command, ExpenseType expenseType,
            Expense currentExpense)
        {
            if (command.ExpenseTypeId == 0)
                operation.AddFieldError(nameof(CreateExpense.ExpenseTypeId), ExpenseMessages.ExpenseTypeRequired);
            else if (expenseType == null || !(expenseType.IsActive || expenseType.Id == currentExpense?.ExpenseTypeId))
                operation.AddFieldError(nameof(CreateExpense.ExpenseTypeId), ExpenseMessages.ExpenseTypeNotAvailable);
        }
        #endregion

        #region amount
        // Checked after rounding, so 0.4 (which would be saved as 0) is refused too.
        private static void ValidateAmount(OperationResult operation, CreateExpense command)
        {
            if (!command.Amount.HasValue)
                operation.AddFieldError(nameof(CreateExpense.Amount), ExpenseMessages.AmountRequired);
            else if (MoneyRounding.Round(command.Amount.Value) <= 0)
                operation.AddFieldError(nameof(CreateExpense.Amount), ExpenseMessages.AmountMustBePositive);
        }
        #endregion
    }
}
