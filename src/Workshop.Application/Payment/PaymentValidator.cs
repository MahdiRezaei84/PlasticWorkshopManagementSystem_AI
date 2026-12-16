using _0_Framework.Application;
using Workshop.Application.Contracts.Payment;
using Workshop.Domain.PaymentAgg;
using Workshop.Domain.PersonAgg;

namespace Workshop.Application
{
    // Checks the form fields. PaymentApplication loads the chosen person from the database and passes it in (null = not found).
    // currentPayment is the payment being edited (null when recording a new one): a person who has been deactivated since then
    // may stay on it, and a discount row (added by the service) keeps its Discount method, so old rows can still be edited.
    public static class PaymentValidator
    {
        #region validate
        public static OperationResult Validate(CreatePayment command, Person person, Payment currentPayment)
        {
            var operation = new OperationResult();

            if (!command.Date.HasValue)
                operation.AddFieldError(nameof(CreatePayment.Date), PaymentMessages.DateRequired);

            ValidatePerson(operation, command, person, currentPayment);

            if (!command.Direction.HasValue || !Enum.IsDefined(command.Direction.Value))
                operation.AddFieldError(nameof(CreatePayment.Direction), PaymentMessages.DirectionRequired);

            ValidateAmount(operation, command);
            ValidateMethod(operation, command, currentPayment);

            if (command.Description != null && command.Description.Trim().Length > Payment.DescriptionMaxLength)
                operation.AddFieldError(nameof(CreatePayment.Description), PaymentMessages.DescriptionTooLong);

            return operation;
        }
        #endregion

        #region discount
        // "Record the remainder as a discount" is refused while some loads of the person are not finalized
        // (the remainder would be wrong) and when nothing would remain: the amount must be less than the balance
        // in the payment's direction. remainder is that balance minus the rounded amount.
        public static OperationResult ValidateDiscount(PersonBalanceViewModel balance, decimal remainder)
        {
            var operation = new OperationResult();

            if (!balance.IsFinal)
            {
                operation.AddFieldError(nameof(CreatePayment.RecordRemainderAsDiscount), PaymentMessages.DiscountBalanceNotFinal);
                return operation.Failed(PaymentMessages.CreateWithDiscountBalanceNotFinal);
            }

            if (remainder <= 0)
            {
                operation.AddFieldError(nameof(CreatePayment.RecordRemainderAsDiscount), PaymentMessages.DiscountNoRemainder);
                return operation.Failed(PaymentMessages.CreateWithDiscountNoRemainder);
            }

            return operation;
        }
        #endregion

        #region person
        // Any active person can be chosen, whatever their roles.
        private static void ValidatePerson(OperationResult operation, CreatePayment command, Person person, Payment currentPayment)
        {
            if (command.PersonId == 0)
                operation.AddFieldError(nameof(CreatePayment.PersonId), PaymentMessages.PersonRequired);
            else if (person == null || !(person.IsActive || person.Id == currentPayment?.PersonId))
                operation.AddFieldError(nameof(CreatePayment.PersonId), PaymentMessages.PersonNotAvailable);
        }
        #endregion

        #region amount
        // Checked after rounding, so 0.4 (which would be saved as 0) is refused too.
        private static void ValidateAmount(OperationResult operation, CreatePayment command)
        {
            if (!command.Amount.HasValue)
                operation.AddFieldError(nameof(CreatePayment.Amount), PaymentMessages.AmountRequired);
            else if (MoneyRounding.Round(command.Amount.Value) <= 0)
                operation.AddFieldError(nameof(CreatePayment.Amount), PaymentMessages.AmountMustBePositive);
        }
        #endregion

        #region method
        // A cheque is only ever a receipt (recorded once the money has reached the account).
        // Discount is never chosen in this form; only a row that already is a discount may keep it.
        private static void ValidateMethod(OperationResult operation, CreatePayment command, Payment currentPayment)
        {
            if (!command.Method.HasValue || !Enum.IsDefined(command.Method.Value))
                operation.AddFieldError(nameof(CreatePayment.Method), PaymentMessages.MethodRequired);
            else if (command.Method == PaymentMethod.Cheque && command.Direction == PaymentDirection.Paid)
                operation.AddFieldError(nameof(CreatePayment.Method), PaymentMessages.ChequeOnlyForReceipts);
            else if (command.Method == PaymentMethod.Discount && currentPayment?.Method != PaymentMethod.Discount)
                operation.AddFieldError(nameof(CreatePayment.Method), PaymentMessages.DiscountNotAllowed);
        }
        #endregion
    }
}
